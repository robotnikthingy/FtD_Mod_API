using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using Assets.Scripts.Persistence;
using BrilliantSkies.Blocks;
using BrilliantSkies.Common.Controls.ConstructModules;
using BrilliantSkies.Core.FilesAndFolders;
using BrilliantSkies.Core.Id;
using BrilliantSkies.Core.Timing;
using BrilliantSkies.Core.Types;
using BrilliantSkies.Ftd.Avatar.Build;
using BrilliantSkies.Ftd.Avatar.Build.UndoRedo;
using FtdModApi;
using UnityEngine;

namespace FtdModApiTest
{
    /// <summary>
    /// The in-game scenarios (Ctrl+Shift+R in the designer). Each spawns its own test craft far from the player's, does
    /// what a player would (build tools and undo, a walker walking, a missile fight against a jammer), checks the API saw
    /// it, and removes its craft. Nothing is saved.
    /// </summary>
    internal static class Scenarios
    {
        private static string _key = "Ctrl+Shift+R";

        internal static void Register()
        {
            Report.Run("Setup", "Scenario keybind registered", () =>
            {
                var key = KeyBinds.Register(Plugin.ModId, "scenarios", "Run the API test scenarios (designer)",
                    new KeyCombo(KeyCode.R, KeyModifiers.Ctrl | KeyModifiers.Shift),
                    "In the designer: spawns test craft, runs the build tools with undo, a walker and a missile fight, checks the API saw it all, then removes them. Press again to stop.");
                key.OnPressed(e => Start());
                _key = key.Current.ToString();
                return _key;
            });
            Events.Ticks.Frame.Subscribe(Plugin.ModId, e => ScenarioRunner.Tick(), EventPriority.Monitor, name: "scenario runner");
            foreach (var s in All())
                Report.Expect(ScenarioRunner.Group, s.Name, $"save your design, then press {_key} in the designer ({s.Covers})");
        }

        private static void Start()
        {
            if (!ScenarioRunner.IsRunning)
            {
                var why = ScenarioGame.WhyNot();
                if (why != null)
                {
                    Plugin.Log.Hud($"FtdModApi test scenarios: not started, {why}.");
                    return;
                }
                try
                {
                    // Before any test craft exists: the AI must not pick targets across test craft and the player's craft.
                    ScenarioGame.GuardAiTargets();
                }
                catch (Exception e)
                {
                    Plugin.Log.Hud("FtdModApi test scenarios: not started, " + e.Message + ".");
                    return;
                }
            }
            ScenarioRunner.Toggle(All());
        }

        private static List<Scenario> All() => new List<Scenario>
        {
            new Scenario { Name = "Build tools with undo on a test craft", Covers = "about 1 minute", Steps = BuildTools },
            new Scenario { Name = "A walker walks, then falls over", Covers = "about 2 minutes", Steps = Walker },
            new Scenario { Name = "Missiles against a Directional ECM Jammer", Covers = "up to 3 minutes", Steps = Jammer }
        };

        // ---- 1. build tools ---------------------------------------------------------------------------------------

        private const string Build = "Scenario: build tools";

        private static IEnumerable<Wait> BuildTools(ScenarioRun run)
        {
            run.SubGroup = Build;
            var spot = ScenarioGame.OpenSea(run, 1500f);
            var craft = ScenarioGame.Spawn(run, ScenarioGame.Shipped("Blueprints", "Guides", "Examples", "ABlock.blueprint"),
                spot + new Vector3(0f, 2f, 0f), Quaternion.identity, GAME_STATE.MyTeam);
            yield return Wait.For(1f);

            // The design is one wood block; find where it ended up.
            var origin = FindOnlyBlock(craft);
            var metal = ScenarioGame.Item(ScenarioGame.MetalBlock);
            var wood = ScenarioGame.Item(ScenarioGame.WoodBlock);
            int placedEvents = 0, prefabEvents = 0, teamEvents = 0;
            var subs = new List<Registration>();
            try
            {
                subs.Add(Events.Blocks.Placed.Subscribe(Plugin.ModId, e => { if (ReferenceEquals(e.MainConstruct, craft)) placedEvents++; }, EventPriority.Monitor, name: "scenario"));
                subs.Add(Events.Players.PrefabPlaced.Subscribe(Plugin.ModId, e => { if (ReferenceEquals(MainOf(e.Construct), craft)) prefabEvents++; }, EventPriority.Monitor, name: "scenario"));
                subs.Add(Events.Constructs.TeamChanged.Subscribe(Plugin.ModId, e => { if (ReferenceEquals(e.Construct, craft)) teamEvents++; }, EventPriority.Monitor, name: "scenario"));

                // Material storage behind the wood block, half full: refits pay from material on the craft, and removed blocks
                // give their material back into it (with nowhere to put it, the game would leave a resource dump).
                var store = new PlaceBlockCommand(craft, origin + new Vector3i(0, 0, -1), Quaternion.identity, ScenarioGame.Item(ScenarioGame.MaterialStore), 0, MirrorSet.none);
                store.Apply();
                yield return Wait.For(1f);
                var csi = craft.GetForce().CSI;
                csi.Material = csi.MaterialCapacity * 0.5f;
                run.Note($"material {csi.Material:0} of {csi.MaterialCapacity:0}");

                // A 5 x 8 slab of metal blocks in front of the wood block, each placed next to one already there.
                var slab = new List<Vector3i>();
                for (int dz = 1; dz <= 8; dz++)
                    foreach (int dx in new[] { 0, 1, -1, 2, -2 })
                        slab.Add(origin + new Vector3i(dx, 0, dz));
                int refused = store.Success ? 0 : 1;
                foreach (var p in slab)
                {
                    var place = new PlaceBlockCommand(craft, p, Quaternion.identity, metal, 0, MirrorSet.none);
                    place.Apply();
                    if (!place.Success) refused++;
                }
                yield return Wait.For(0.5f);
                Sub(run, "place 41 blocks", ScenarioGame.Count(craft) == 42 && refused == 0,
                    $"42 blocks, Blocks.Placed {placedEvents} times", $"{ScenarioGame.Count(craft)} blocks (expected 42), {refused} placement(s) refused");

                // Each tool below: apply it, count, undo only what the tool itself registered, count again.
                // Remove one block, then undo.
                var edge = origin + new Vector3i(2, 0, 8);
                int before = ScenarioGame.Count(craft);
                var top = Top(craft);
                new RemoveBlockCommand(craft, edge, MirrorSet.none).Apply();
                yield return Wait.For(0.3f);
                int removed = ScenarioGame.Count(craft);
                bool undone = UndoIfNew(craft, top);
                yield return Wait.For(0.3f);
                Sub(run, "remove a block, then undo", undone && removed == before - 1 && ScenarioGame.Count(craft) == before && ScenarioGame.ItemAt(craft, edge) == ScenarioGame.MetalBlock,
                    $"{before} > {removed} > {ScenarioGame.Count(craft)}", $"{before} > {removed} > {ScenarioGame.Count(craft)} blocks, block back: {ScenarioGame.ItemAt(craft, edge) == ScenarioGame.MetalBlock}{NotUndone(undone)}");

                // Erase two rows, then undo. Undoing an erase pastes the blocks back: that must not count as a prefab paste.
                before = ScenarioGame.Count(craft);
                top = Top(craft);
                new EraseAreaCommand(craft, origin + new Vector3i(-2, 0, 7), origin + new Vector3i(2, 0, 8), MirrorSet.none).Apply();
                yield return Wait.For(0.3f);
                int erased = ScenarioGame.Count(craft);
                int prefabBefore = prefabEvents;
                undone = UndoIfNew(craft, top);
                yield return Wait.For(0.5f);
                Sub(run, "erase 10 blocks, then undo", undone && erased == before - 10 && ScenarioGame.Count(craft) == before && prefabEvents == prefabBefore,
                    $"{before} > {erased} > {ScenarioGame.Count(craft)}; no PrefabPlaced for the undo",
                    $"{before} > {erased} > {ScenarioGame.Count(craft)} blocks (expected -10 then all back); PrefabPlaced during the undo: {prefabEvents - prefabBefore}{NotUndone(undone)}");

                // Replace one block with wood, then undo.
                var middle = origin + new Vector3i(0, 0, 4);
                before = ScenarioGame.Count(craft);
                top = Top(craft);
                new ReplaceBlockCommand(craft, middle, Quaternion.identity, wood, 0, MirrorSet.none).Apply();
                yield return Wait.For(0.3f);
                bool becameWood = ScenarioGame.ItemAt(craft, middle) == ScenarioGame.WoodBlock;
                undone = UndoIfNew(craft, top);
                yield return Wait.For(0.3f);
                Sub(run, "replace a block, then undo", undone && becameWood && ScenarioGame.ItemAt(craft, middle) == ScenarioGame.MetalBlock && ScenarioGame.Count(craft) == before,
                    "metal > wood > metal", $"became wood: {becameWood}; back to metal: {ScenarioGame.ItemAt(craft, middle) == ScenarioGame.MetalBlock}; {ScenarioGame.Count(craft)} blocks (expected {before}){NotUndone(undone)}");

                // Armour refit metal to wood, then undo.
                before = ScenarioGame.Count(craft);
                int metalBefore = ScenarioGame.CountItem(craft, slab, ScenarioGame.MetalBlock);
                float material = ArmorRefitter.MaterialNear(craft);
                top = Top(craft);
                var refit = new ArmorRefitCommand(new ArmorRefitRequest(craft, BlockMaterial.Metal, BlockMaterial.Wood, -1, -1));
                refit.Apply();
                yield return Wait.For(0.5f);
                int woodAfter = ScenarioGame.CountItem(craft, slab, ScenarioGame.WoodBlock);
                bool outOfMaterial = refit.Plan != null && refit.Plan.OutOfMaterial;
                undone = UndoIfNew(craft, top);
                yield return Wait.For(0.5f);
                int metalAfterUndo = ScenarioGame.CountItem(craft, slab, ScenarioGame.MetalBlock);
                Sub(run, "armour refit metal to wood, then undo", undone && metalBefore == 40 && woodAfter == 40 && metalAfterUndo == 40 && ScenarioGame.Count(craft) == before,
                    "40 metal > 40 wood > 40 metal",
                    $"{metalBefore} metal > {woodAfter} wood > {metalAfterUndo} metal; {ScenarioGame.Count(craft)} blocks (expected {before}); {material:0} material on hand{(outOfMaterial ? ", the refit ran out of material" : "")}{NotUndone(undone)}");

                // Paste a prefab the game ships on top of the slab, then undo.
                var prefab = new BlueprintFile(new FilesystemFileSource(ScenarioGame.Shipped("DefaultPrefabs", "IR missiles.blueprint"))).Load(false);
                CheckFailed.If(prefab == null, "the IR missiles prefab did not load");
                before = ScenarioGame.Count(craft);
                int prefabCount = prefabEvents;
                top = Top(craft);
                var paste = new PrefabCommand(prefab, craft, origin + new Vector3i(0, 1, 2), Quaternion.identity, MirrorSet.none);
                paste.Apply();
                yield return Wait.For(0.5f);
                int pasted = ScenarioGame.Count(craft);
                int pastedEvents = prefabEvents - prefabCount;
                undone = UndoIfNew(craft, top);
                yield return Wait.For(0.5f);
                Sub(run, "paste a prefab, then undo", undone && paste.BlockCount > 0 && pasted == before + paste.BlockCount && pastedEvents == 1 && ScenarioGame.Count(craft) == before,
                    $"{paste.BlockCount} blocks pasted and removed; PrefabPlaced once",
                    $"{before} > {pasted} > {ScenarioGame.Count(craft)} blocks, the paste says {paste.BlockCount}; PrefabPlaced {pastedEvents} time(s){NotUndone(undone)}");

                // A Lua box calling the test mod's Lua function, then a script with an error.
                ScenarioGame.GuardLuaSaves();
                var luaAt = origin + new Vector3i(2, 1, 1);
                var luaPlace = new PlaceBlockCommand(craft, luaAt, Quaternion.identity, ScenarioGame.Item(ScenarioGame.LuaBoxBlock), 0, MirrorSet.none);
                luaPlace.Apply();
                yield return Wait.For(0.5f);
                var box = ScenarioGame.BlockAt(craft, luaAt) as LuaBox;
                CheckFailed.If(box == null, "the Lua box was not placed");
                int errors = 0;
                subs.Add(Events.Lua.ScriptError.Subscribe(Plugin.ModId, e => { if (ReferenceEquals(e.Box, box)) errors++; }, EventPriority.Monitor, name: "scenario"));
                box.SetText("function Update(I)\n  I:Log(Mods.FtdModApiTest.Ping(\"scenario\"))\nend");
                yield return Wait.UpTo(() => box.binding != null && box.binding.LogMessages.Any(m => m.Contains("pong scenario")), 10f);
                bool pinged = box.binding != null && box.binding.LogMessages.Any(m => m.Contains("pong scenario"));
                box.SetText("function Update(I)\n  error(\"expected test error\")\nend");
                yield return Wait.UpTo(() => errors > 0, 10f);
                Sub(run, "a Lua box calls the mod's Lua function and reports an error", pinged && errors > 0,
                    "\"pong scenario\" logged, then the error reported", $"Ping logged: {pinged}; script errors reported: {errors}");

                // A breadboard with the test mod's component.
                var boardAt = origin + new Vector3i(-2, 1, 1);
                new PlaceBlockCommand(craft, boardAt, Quaternion.identity, ScenarioGame.Item(ScenarioGame.BreadBoardBlock), 0, MirrorSet.none).Apply();
                yield return Wait.For(0.5f);
                var board = ScenarioGame.BlockAt(craft, boardAt) as BreadBoard;
                CheckFailed.If(board == null, "the breadboard was not placed");
                int computed = TestEcho.Computed;
                board.Board.NewPackage(new TestEcho());
                yield return Wait.UpTo(() => TestEcho.Computed > computed, 10f);
                Sub(run, "a breadboard runs the mod's component", TestEcho.Computed > computed,
                    "'[API test] Echo' ran", "'[API test] Echo' did not run within 10 s");

                // Change the craft's team (as a hack would), with the cancellable event before it.
                ObjectId enemy;
                if (DiplomacyInterface.GetLeastFavouriteTeam(GAME_STATE.MyTeam, out enemy))
                {
                    FleetForceChangeSync.Instance.ChangeForceTeam(craft.GetForce(), enemy, false);
                    yield return Wait.UpTo(() => teamEvents > 0, 5f);
                    Sub(run, "change the craft's team", teamEvents > 0, "Constructs.TeamChanged raised", "Constructs.TeamChanged was not raised within 5 s");
                }
                run.Detail = "every build tool and its undo left the craft as it was";
            }
            finally
            {
                foreach (var s in subs) s.Dispose();
            }
            CheckFailed.If(run.Failures.Count > 0, "failed: " + string.Join(", ", run.Failures));
        }

        private static Vector3i FindOnlyBlock(MainConstruct craft)
        {
            for (int x = -12; x <= 12; x++)
            for (int y = -12; y <= 12; y++)
            for (int z = -12; z <= 12; z++)
            {
                var p = new Vector3i(x, y, z);
                if (ScenarioGame.BlockAt(craft, p) != null) return p;
            }
            throw new CheckFailed("the test craft's block was not found");
        }

        private static MainConstruct MainOf(AllConstruct c) => c?.Main as MainConstruct;

        // The craft's newest undo entry. A tool that did nothing registers none, and then nothing must be undone: undoing would
        // take back the step before it instead.
        private static object Top(MainConstruct craft) => craft.undoRedo.Container.GetCurrentCommand();

        private static bool UndoIfNew(MainConstruct craft, object top)
        {
            if (ReferenceEquals(Top(craft), top)) return false;
            craft.undoRedo.Undo();
            return true;
        }

        private static string NotUndone(bool undone) => undone ? string.Empty : "; the tool registered nothing to undo";

        // A part of a scenario: its own report line. A failed part fails the scenario at the end, not at once.
        private static void Sub(ScenarioRun run, string name, bool ok, string passDetail, string failDetail)
        {
            var group = run.SubGroup;
            if (ok) Report.Pass(group, name, passDetail);
            else
            {
                Report.Fail(group, name, failDetail);
                run.Failures.Add(name);
            }
        }

        // A part that depends on how the AI plays: not seen is not a failure.
        private static void Maybe(ScenarioRun run, string name, bool seen, string passDetail, string notSeen)
        {
            if (seen) Report.Pass(run.SubGroup, name, passDetail);
            else Report.Info(run.SubGroup, name, "not seen: " + notSeen);
        }

        // ---- 2. walker ------------------------------------------------------------------------------------------

        private static IEnumerable<Wait> Walker(ScenarioRun run)
        {
            run.SubGroup = "Scenario: walker";
            var ground = ScenarioGame.LevelGround(run, 400f);
            var walker = ScenarioGame.Spawn(run, ScenarioGame.Shipped("Blueprints", "Neter", "TG", "Nosey.blueprint"), ground, Quaternion.identity, GAME_STATE.MyTeam);
            foreach (var node in walker.NodeSets.AiNodes.Nodes) node.Master.SetOff(); // driven by the scenario, like the game's WalkerTrial
            walker.ControlsRestricted.SetDrivesToZero();

            int planted = 0, lifted = 0, lost = 0, regained = 0, power = 0;
            ControlType? drive = null;
            Action<ITimeStep> step = t =>
            {
                if (drive.HasValue && walker != null && !walker.Destroyed) walker.ControlsRestricted.SetRequest(drive.Value);
            };
            var subs = new List<Registration>();
            bool stepping = false;
            try
            {
                subs.Add(Events.Walkers.FootPlanted.Subscribe(Plugin.ModId, e => { if (ReferenceEquals(e.Construct, walker)) planted++; }, EventPriority.Monitor, name: "scenario"));
                subs.Add(Events.Walkers.FootLifted.Subscribe(Plugin.ModId, e => { if (ReferenceEquals(e.Construct, walker)) lifted++; }, EventPriority.Monitor, name: "scenario"));
                subs.Add(Events.Walkers.LostBalance.Subscribe(Plugin.ModId, e => { if (ReferenceEquals(e.Construct, walker)) lost++; }, EventPriority.Monitor, name: "scenario"));
                subs.Add(Events.Walkers.RegainedBalance.Subscribe(Plugin.ModId, e => { if (ReferenceEquals(e.Construct, walker)) regained++; }, EventPriority.Monitor, name: "scenario"));
                subs.Add(WalkerApi.SupportPower.Add(Plugin.ModId, c => { if (ReferenceEquals(c.Craft, walker)) Interlocked.Increment(ref power); }, Priority.Observe, "scenario"));
                GameEvents.PreFixedUpdateEvent.RegWithEvent(step);
                stepping = true;
                yield return Wait.Until(() => planted > 0, 45f, "a foot to take hold after spawning");
                yield return Wait.For(3f);
                drive = ControlType.ThrustForward;
                yield return Wait.UpTo(() => planted >= 6 && lifted >= 6, 20f);
                drive = ControlType.YawRight;
                yield return Wait.For(5f);
                drive = null;
                Sub(run, "feet planted and lifted while walking", planted > 1 && lifted > 0, $"{planted} planted, {lifted} lifted", $"{planted} planted, {lifted} lifted in 25 s of walking");
                Sub(run, "WalkerApi.SupportPower ran for its legs", Volatile.Read(ref power) > 0, $"{Volatile.Read(ref power)} times", "never");

                // Take away the feet on one side: it can't stand any more.
                var feet = walker.iBlockTypeStorage.ClampyFeet.Blocks.Where(f => f != null && f.IsAlive).ToList();
                var oneSide = feet.Where(f => f.LocalPositionInMainConstruct.x > 0).ToList();
                if (oneSide.Count == 0 || oneSide.Count == feet.Count) oneSide = feet.Take(Math.Max(1, feet.Count / 2)).ToList();
                foreach (var foot in oneSide)
                    new RemoveBlockCommand(foot.ParentConstruct as AllConstruct, foot.LocalPosition, MirrorSet.none).Apply();
                run.Note($"removed {oneSide.Count} of its {feet.Count} feet");
                yield return Wait.UpTo(() => lost > 0, 20f);
                Maybe(run, "it lost its balance", lost > 0, "Walkers.LostBalance raised", $"in 20 s after removing {oneSide.Count} of {feet.Count} feet");
                run.Detail = $"walked ({planted} steps), {(lost > 0 ? "then fell over" : "but did not fall over")}";
                if (regained > 0) run.Note("it also stood up again");
            }
            finally
            {
                if (stepping) GameEvents.PreFixedUpdateEvent.UnregWithEvent(step);
                foreach (var s in subs) s.Dispose();
            }
            CheckFailed.If(run.Failures.Count > 0, "failed: " + string.Join(", ", run.Failures));
        }

        // ---- 3. jammer ------------------------------------------------------------------------------------------

        private static IEnumerable<Wait> Jammer(ScenarioRun run)
        {
            run.SubGroup = "Scenario: missiles and jammer";
            if (!DiplomacyInterface.GetLeastFavouriteTeam(GAME_STATE.MyTeam, out ObjectId enemy)) throw new ScenarioSkipped("no enemy team in this designer");
            // Far from every craft already here, the player's own included: the fight must not reach them.
            var sea = ScenarioGame.OpenSea(run, 5000f);
            var zircon = ScenarioGame.Spawn(run, ScenarioGame.Shipped("Blueprints", "Glao", "OFD", "Zircon.blueprint"), sea, Quaternion.Euler(0f, 90f, 0f), enemy);
            var shuriken = ScenarioGame.Spawn(run, ScenarioGame.Shipped("Blueprints", "Neter", "DWG", "Shuriken.blueprint"), sea + new Vector3(1200f, 0f, 0f), Quaternion.Euler(0f, 270f, 0f), GAME_STATE.MyTeam);

            int launched = 0, jammed = 0, aiChanges = 0;
            var subs = new List<Registration>();
            try
            {
                // These may be raised on worker threads.
                subs.Add(Events.Missiles.Launched.Subscribe(Plugin.ModId, e => { if (ReferenceEquals(e.MainConstruct, shuriken)) Interlocked.Increment(ref launched); }, EventPriority.Monitor, name: "scenario"));
                subs.Add(Events.Ai.MovementChanged.Subscribe(Plugin.ModId, e => { if (ScenarioRunner.IsTestCraft(e.Construct)) Interlocked.Increment(ref aiChanges); }, EventPriority.Monitor, name: "scenario"));
                subs.Add(MissileApi.Jamming.Add(Plugin.ModId, c => { if (ReferenceEquals(c.JammerCraft, zircon)) Interlocked.Increment(ref jammed); }, Priority.Observe, "scenario"));
                foreach (var craft in new[] { zircon, shuriken })
                {
                    if (craft.Settings.IgnoredByEnemiesInDesigner) craft.Settings.IgnoredByEnemiesInDesigner = false; // this copy only
                    foreach (var node in craft.NodeSets.AiNodes.Nodes)
                    {
                        node.Master.SetOff();
                        node.Master.SetAutomatic();
                    }
                }
                yield return Wait.UpTo(() => Volatile.Read(ref jammed) > 0, 180f);
                Maybe(run, "the AI changed movement modes", aiChanges > 0, $"Ai.MovementChanged {aiChanges} times", "no Ai.MovementChanged");
                Maybe(run, "Shuriken launched missiles", launched > 0, $"{launched} missiles", "in 3 minutes");
                Maybe(run, "Zircon's jammer worked on them (MissileApi.Jamming)", Volatile.Read(ref jammed) > 0, $"{Volatile.Read(ref jammed)} times", "in 3 minutes");
                run.Detail = $"{launched} missiles launched, jammed {Volatile.Read(ref jammed)} times";
            }
            finally
            {
                foreach (var s in subs) s.Dispose();
            }
        }
    }
}
