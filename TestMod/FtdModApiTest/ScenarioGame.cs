using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Assets.Scripts;
using Assets.Scripts.Persistence;
using BrilliantSkies.Core;
using BrilliantSkies.Core.FilesAndFolders;
using BrilliantSkies.Core.Id;
using BrilliantSkies.Core.Types;
using BrilliantSkies.Core.UniverseRepresentation;
using BrilliantSkies.Ftd.Avatar.Build;
using BrilliantSkies.Ftd.Persistence.Inits;
using BrilliantSkies.Ftd.Planets.Instances;
using BrilliantSkies.Ftd.Terrain;
using BrilliantSkies.Modding;
using BrilliantSkies.Modding.Containers;
using BrilliantSkies.Modding.Types;
using BrilliantSkies.PlayerProfiles;
using HarmonyLib;
using UnityEngine;

namespace FtdModApiTest
{
    /// <summary>
    /// The game calls the scenarios use, in the same order the game's own designer tools and its WalkerTrial harness use them.
    /// Main thread only. Nothing here writes to disk: spawned craft opt out of autosave, and Lua boxes don't save their
    /// script while a scenario runs.
    /// </summary>
    internal static class ScenarioGame
    {
        internal static readonly Guid MetalBlock = new Guid("ab699540-efc8-4592-bc97-204f6a874b3a");
        internal static readonly Guid WoodBlock = new Guid("9a0ae372-beb4-4009-b14e-36ed0715af73");
        internal static readonly Guid LuaBoxBlock = new Guid("d3924bae-be5a-43a0-be19-64fc7c8d6059");
        internal static readonly Guid BreadBoardBlock = new Guid("7fcfdaf0-2d2a-43be-842a-423e736ccdd0");
        internal static readonly Guid MaterialStore = new Guid("949d3fba-3b60-49ed-a83b-7180822d6bc0"); // Misc Material Storage Small

        /// <summary>Null when the scenarios can run, otherwise why not.</summary>
        internal static string WhyNot()
        {
            if (!Net.IsDisconnected) return "they only run in single player";
            var spec = InstanceSpecification.i;
            if (spec == null || !spec.Header.IsSinglePlayerDesigner || GAME_STATE.GetGameType() != enumGameType.instance) return "they only run in the designer";
            if (cBuild.GetSingleton() == null) return "the player is not in the world yet";
            if (GameSpeedManager.Instance.IsPaused) return "the game is paused";
            return null;
        }

        /// <summary>False as soon as the game is no longer the single-player designer: a run stops at once then.</summary>
        internal static bool StillInDesigner()
        {
            var spec = InstanceSpecification.i;
            return Net.IsDisconnected && spec != null && spec.Header.IsSinglePlayerDesigner && GAME_STATE.GetGameType() == enumGameType.instance;
        }

        /// <summary>A file the game ships, under StreamingAssets.</summary>
        internal static string Shipped(params string[] parts)
        {
            var path = Path.Combine(new[] { Application.streamingAssetsPath }.Concat(parts).ToArray());
            CheckFailed.If(!File.Exists(path), "the game's file " + string.Join("/", parts) + " is missing");
            return path;
        }

        // ---- spawning and removing ---------------------------------------------------------------------------

        /// <summary>Spawns a design as the designer's Load menu does, and records it for removal.</summary>
        internal static MainConstruct Spawn(ScenarioRun run, string file, Vector3 position, Quaternion rotation, ObjectId team)
        {
            var bp = new BlueprintFile(new FilesystemFileSource(file)).Load();
            CheckFailed.If(bp == null, Path.GetFileName(file) + " did not load");
            Vector3d at = PlanetList.MainFrame.FramePositionToUniversalPosition(position);
            at = StaticTerrainAltitude.MoveUniversalPositionAtLeastXUnitsAboveTerrain(at, 0f);
            // Without KeepAiMode every AI mainframe starts in Automatic with firing on.
            var maker = new Blueprint2Construct(bp, SpawnInstructions.IgnoreDamage | SpawnInstructions.Creative) { AssignNameToForce = true };
            var mc = new BlueprintInitialisation().Run(new BlueprintPositioning(at, rotation), maker, team);
            CheckFailed.If(mc == null, "nothing was built from " + Path.GetFileName(file));
            Keep(run, mc);
            foreach (var drone in mc.Drones.MyJustLoadedDrones) Keep(run, drone);
            if (team != GAME_STATE.MyTeam) CsiAmmender.SetResourceFull(mc.GetForce().CSI);
            run.Note($"spawned '{mc.GetName()}' ({Count(mc)} blocks)");
            return mc;
        }

        private static void Keep(ScenarioRun run, MainConstruct mc)
        {
            if (mc == null || run.Spawned.Contains(mc)) return;
            run.Spawned.Add(mc);
            var force = mc.GetForce();
            if (force != null) run.Forces.Add(force);
            // A designer craft on the player's team that changed is autosaved after 60 s: never for test craft.
            mc.Settings.AutosaveOptIn = AutosaveOptIn.Out;
            ScenarioRunner.TestCraftChanged(run.Spawned);
        }

        /// <summary>Pieces that split off a test craft keep its force: they are test craft too (no autosave, removed at the end).</summary>
        internal static void AdoptPieces(ScenarioRun run)
        {
            if (run.Forces.Count == 0) return;
            foreach (var mc in StaticConstructablesManager.Constructables.ToArray())
            {
                if (mc == null || mc.Destroyed || run.Spawned.Contains(mc)) continue;
                var force = mc.GetForce();
                if (force != null && run.Forces.Contains(force)) Keep(run, mc);
            }
        }

        /// <summary>
        /// Removes what the scenario spawned, with their drones and the pieces that split off them, and the missiles they
        /// fired. Nothing else: a craft is only removed when it is one of the scenario's own or in one of their forces.
        /// </summary>
        internal static void RemoveAll(ScenarioRun run)
        {
            if (run == null) return;
            try
            {
                AdoptPieces(run);
                ClearMissilesOf(run);
            }
            catch (Exception e)
            {
                Plugin.Log.Warning("Scenario clean-up: " + e.Message);
            }
            int removed = 0;
            foreach (var mc in run.Spawned.ToList())
            {
                try
                {
                    var force = mc.GetForce();
                    if (!mc.Destroyed)
                    {
                        mc.DestroyCompletely(DestroyReason.Wiped);
                        removed++;
                    }
                    if (force != null && !force.Deleted) ForceManager.Instance.DeleteForce(force);
                }
                catch (Exception e)
                {
                    Plugin.Log.Warning("Scenario clean-up: a test craft could not be removed: " + e.Message);
                }
            }
            if (removed > 0) Plugin.Log.Info($"Scenario clean-up: removed {removed} test craft.");
            run.Spawned.Clear();
            run.Forces.Clear();
            ScenarioRunner.TestCraftChanged(run.Spawned);
        }

        // Missiles still flying would look for a new target once their craft is gone (the game's own "destroy enemies" clears them too).
        private static void ClearMissilesOf(ScenarioRun run)
        {
            int cleared = 0;
            foreach (var missile in Objects.Instance.Missiles.Objects.ToList())
            {
                if (missile == null) continue;
                var from = missile.LaunchPad?.MainConstruct as MainConstruct;
                if (from == null || !run.Spawned.Contains(from)) continue;
                UnityEngine.Object.Destroy(missile.gameObject);
                cleared++;
            }
            if (cleared > 0) Plugin.Log.Info($"Scenario clean-up: removed {cleared} missile(s) the test craft had fired.");
        }

        // ---- the AI: test craft and other craft leave each other alone while a scenario runs --------------------

        private static bool _aiGuarded;

        /// <summary>
        /// While a scenario runs, no AI picks a target across the line between test craft and the craft that were already
        /// there (the player's own included). Nothing is saved; the game's own rule decides everything else.
        /// </summary>
        internal static void GuardAiTargets()
        {
            if (_aiGuarded) return;
            var target = AccessTools.Method(typeof(AITargetManager), "Engages", new[] { typeof(I_Targetable) });
            if (target == null) throw new ScenarioSkipped("AITargetManager.Engages was not found, so a test fight could reach other craft");
            new Harmony(Plugin.ModId + ".scenarios").Patch(target, prefix: new HarmonyMethod(typeof(ScenarioGame), nameof(Engages_Prefix)));
            _aiGuarded = true;
        }

        // Detection thread.
        private static bool Engages_Prefix(AiNode ____node, I_Targetable C, ref bool __result)
        {
            if (!ScenarioRunner.IsRunning) return true;
            bool selfTest = ScenarioRunner.IsTestCraft(____node?.GoverningBlock?.MainConstruct);
            bool targetTest = ScenarioRunner.IsTestCraft((C as AllConstruct)?.Main);
            if (selfTest == targetTest) return true;
            __result = false;
            return false;
        }

        // ---- places -----------------------------------------------------------------------------------------

        private static IEnumerable<Vector3> OtherCraft(ScenarioRun run) => StaticConstructablesManager.Constructables.ToArray()
            .Where(c => c != null && !c.Destroyed && !run.Spawned.Contains(c))
            .Select(c => c.CentreOfMass);

        private static float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

        /// <summary>
        /// Open sea at least <paramref name="clear"/> metres from every craft that was already there (the player's own
        /// included), so a test fight never reaches them.
        /// </summary>
        internal static Vector3 OpenSea(ScenarioRun run, float clear)
        {
            var others = OtherCraft(run).ToList();
            Vector3? best = null;
            float bestGap = -1f;
            foreach (float r in new[] { 6000f, 8000f, 10000f, 4000f })
            {
                for (int k = 0; k < 16; k++)
                {
                    float a = k * Mathf.PI / 8f;
                    var p = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                    if (!IsSea(p, 1500f)) continue;
                    float gap = others.Count == 0 ? float.MaxValue : others.Min(o => Flat(o, p));
                    if (gap >= clear) return p;
                    if (gap > bestGap)
                    {
                        bestGap = gap;
                        best = p;
                    }
                }
            }
            if (best == null) throw new ScenarioSkipped("no open sea found within 10 km of the map centre");
            throw new ScenarioSkipped($"no open sea {clear:0} m from every craft (best {bestGap:0} m): move or remove your craft, or start an empty designer");
        }

        // Water all the way along a line through the point (where the two test craft will be).
        private static bool IsSea(Vector3 p, float halfLength)
        {
            for (float d = -halfLength; d <= halfLength; d += 100f)
                if (StaticTerrainAltitude.AltitudeForGameWorldPositionInMainFrame(p + new Vector3(d, 0f, 0f)) > -10f) return false;
            return true;
        }

        /// <summary>
        /// The most level piece of land within 2.5 km, at least <paramref name="clear"/> metres from every other craft (the
        /// game's WalkerTrial looks for walking ground the same way).
        /// </summary>
        internal static Vector3 LevelGround(ScenarioRun run, float clear)
        {
            var others = OtherCraft(run).ToList();
            Vector3? best = null;
            float bestSlope = float.MaxValue;
            var heights = new List<float>();
            for (float x = -2500f; x <= 2500f; x += 250f)
            {
                for (float z = -2500f; z <= 2500f; z += 250f)
                {
                    var at = new Vector3(x, 0f, z);
                    if (others.Any(o => Flat(o, at) < clear)) continue;
                    float steepest = 0f;
                    bool land = true;
                    for (int row = -1; row <= 1 && land; row++)
                    {
                        heights.Clear();
                        for (float along = -20f; along <= 250f; along += 5f)
                            heights.Add(StaticTerrainAltitude.AltitudeForGameWorldPositionInMainFrame(new Vector3(x + row * 15f, 0f, z + along)));
                        if (heights.Min() < 3f)
                        {
                            land = false;
                            break;
                        }
                        for (int i = 1; i < heights.Count; i++) steepest = Mathf.Max(steepest, Mathf.Abs(heights[i] - heights[i - 1]) / 5f);
                    }
                    if (land && steepest < bestSlope)
                    {
                        bestSlope = steepest;
                        best = at;
                    }
                }
            }
            if (best == null) throw new ScenarioSkipped($"no land within 2.5 km of the map centre that is {clear:0} m from every craft");
            return best.Value;
        }

        // ---- blocks -----------------------------------------------------------------------------------------

        internal static int Count(MainConstruct mc) => mc.AllBasicsRestricted.GetNumberAliveBlocksIncludingSubConstructables();

        internal static ItemDefinition Item(Guid guid)
        {
            var item = Configured.i.Get<ModificationComponentContainerItem>().Find(guid, out bool found);
            CheckFailed.If(!found || item == null, $"the game has no item {guid}");
            return item;
        }

        internal static Block BlockAt(AllConstruct c, Vector3i p) => c.AllBasicsRestricted.GetBlockViaLocalPosition(p);

        internal static Guid ItemAt(AllConstruct c, Vector3i p) => BlockAt(c, p)?.item?.ComponentId.Guid ?? Guid.Empty;

        /// <summary>How many alive blocks of one item the main hull has, from its cells.</summary>
        internal static int CountItem(MainConstruct mc, IEnumerable<Vector3i> cells, Guid item) => cells.Count(p => ItemAt(mc, p) == item);

        // ---- Lua boxes save their script to the player's Lua folder whenever their code is set: not during scenarios ----

        private static bool _luaGuarded;

        internal static void GuardLuaSaves()
        {
            if (_luaGuarded) return;
            var target = AccessTools.Method(typeof(LuaBox), nameof(LuaBox.SaveScript));
            CheckFailed.If(target == null, "LuaBox.SaveScript was not found, so a Lua test would write a file; Lua is left out");
            new Harmony(Plugin.ModId + ".scenarios").Patch(target, prefix: new HarmonyMethod(typeof(ScenarioGame), nameof(SaveScript_Prefix)));
            _luaGuarded = true; // only once it is in place: a failed patch is tried again, and Lua stays out meanwhile
        }

        // Only Lua boxes on test craft; the player's own boxes save their script as usual.
        private static bool SaveScript_Prefix(LuaBox __instance, ref string __result)
        {
            if (!ScenarioRunner.IsRunning || !ScenarioRunner.IsTestCraft(__instance?.MainConstruct)) return true;
            __result = string.Empty;
            return false;
        }
    }
}
