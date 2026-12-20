using System;
using System.Collections.Generic;
using BrilliantSkies.Core;
using BrilliantSkies.Core.Id;
using BrilliantSkies.Core.Types;
using BrilliantSkies.Ftd.Avatar.Build;
using BrilliantSkies.Ftd.Avatar.Build.UndoRedo;
using BrilliantSkies.Ftd.DamageLogging;
using BrilliantSkies.Ftd.DamageModels;
using BrilliantSkies.Ftd.Multiplayer.Requests;
using BrilliantSkies.Modding.Types;
using FtdModApi.Patching;
using HarmonyLib;
using UnityEngine;

namespace FtdModApi
{
    public static partial class Events
    {
        /// <summary>Blocks placed, removed, destroyed and repaired.</summary>
        public static class Blocks
        {
            // ---- hooks -------------------------------------------------------------------------------------

            private static readonly EventHook PlacingHook = new EventHook(Features.EventBlockBuild, () => new[]
            {
                new PatchSpec
                {
                    Id = "mBuild.Server_PlaceBlockOnConstructable: Blocks.Placing",
                    FeatureId = Features.EventBlockBuild,
                    Target = () => EventHelpers.Declared(typeof(mBuild), "Server_PlaceBlockOnConstructable"),
                    Prefix = PatchSpec.Hook(typeof(Blocks), nameof(ServerPlace_Prefix))
                },
                new PatchSpec
                {
                    // Replace = remove the old blocks, then place the new ones. Placing has to be raised before the removal:
                    // cancelling halfway would leave a hole. (mBuild.Server_ReplaceBlock exists too, but nothing calls it.)
                    Id = "ReplaceBlockCommand.Execute: Blocks.Placing (replace)",
                    FeatureId = Features.EventBlockBuild,
                    Target = ReplaceTarget,
                    Prefix = PatchSpec.Hook(typeof(Blocks), nameof(Replace_Prefix)),
                    Finalizer = PatchSpec.Hook(typeof(Blocks), nameof(Replace_Finalizer))
                },
                new PatchSpec
                {
                    // Armour refit also removes everything first, and puts an old block back through the normal placing code when
                    // the new one fails. Cancelling in there would lose the player's block, so decide up front.
                    Id = "ArmorRefitGroup.Apply: Blocks.Placing (armour refit)",
                    FeatureId = Features.EventBlockBuild,
                    Target = () => EventHelpers.Declared(typeof(ArmorRefitGroup), nameof(ArmorRefitGroup.Apply)),
                    Prefix = PatchSpec.Hook(typeof(Blocks), nameof(Refit_Prefix)),
                    Finalizer = PatchSpec.Hook(typeof(Blocks), nameof(Refit_Finalizer))
                },
                new PatchSpec
                {
                    Id = "bBuild.LoadSubConstructable: Blocks.Placing (saved sub-objects, gait driver legs)",
                    FeatureId = Features.EventBlockBuild,
                    Required = false,
                    Target = () => EventHelpers.Declared(typeof(bBuild), "LoadSubConstructable"),
                    Prefix = PatchSpec.Hook(typeof(Blocks), nameof(LoadSubobject_Prefix))
                },
                // Undo puts blocks back through the same placing code. It must never be refused: the player's blocks would be lost.
                UndoSpec(typeof(RemoveBlockCommand)),
                UndoSpec(typeof(RemoveSCCommand)),
                UndoSpec(typeof(EraseCommand)),          // erase area, group and non-structural
                UndoSpec(typeof(DisconnectionCommand)),
                UndoSpec(typeof(ArmorRefitCommand)),
                new PatchSpec
                {
                    // In multiplayer, undoing an erase sends the blocks as a prefab and places them here a little later.
                    Id = "SpawnRequestManager.ServerCode_BeginRequest: restored blocks in multiplayer",
                    FeatureId = Features.EventBlockBuild,
                    Target = () => EventHelpers.Declared(typeof(SpawnRequestManager), "ServerCode_BeginRequest"),
                    Prefix = PatchSpec.Hook(typeof(Blocks), nameof(BeginRequest_Prefix)),
                    Finalizer = PatchSpec.Hook(typeof(Blocks), nameof(BeginRequest_Finalizer))
                },
                new PatchSpec
                {
                    Id = "mBuild.Server_PlaceSubConstructableOnConstructable: Blocks.Placing (turrets)",
                    FeatureId = Features.EventBlockBuild,
                    Required = false,
                    Target = () => EventHelpers.Declared(typeof(mBuild), "Server_PlaceSubConstructableOnConstructable"),
                    Prefix = PatchSpec.Hook(typeof(Blocks), nameof(ServerPlaceSub_Prefix))
                }
            });

            private static PatchSpec UndoSpec(Type command) => new PatchSpec
            {
                Id = command.Name + ".Undo: restored blocks are not asked about",
                FeatureId = Features.EventBlockBuild,
                Target = () => EventHelpers.Declared(command, "Undo"),
                Prefix = PatchSpec.Hook(typeof(Blocks), nameof(Restore_Prefix)),
                Finalizer = PatchSpec.Hook(typeof(Blocks), nameof(Restore_Finalizer))
            };

            /// <summary>
            /// Whether to ask handlers about a block. Not while undo restores blocks, and not at all unless every patch that keeps a
            /// cancel from losing blocks is in place.
            /// </summary>
            private static bool AsksBeforePlacing => Placing.HasSubscribers && _restoreDepth == 0 && PlacingHook.IsInstalled;

            private static readonly EventHook PlacedHook = new EventHook(Features.EventBlockBuild, () => new[]
            {
                new PatchSpec
                {
                    Id = "ConstructBasics.AddBlock: Blocks.Placed",
                    FeatureId = Features.EventBlockBuild,
                    Target = () => EventHelpers.Declared(typeof(ConstructBasics), "AddBlock"),
                    Postfix = PatchSpec.Hook(typeof(Blocks), nameof(AddBlock_Postfix))
                }
            });

            private static readonly EventHook RemovingHook = new EventHook(Features.EventBlockBuild, () => new[]
            {
                new PatchSpec
                {
                    Id = "mBuild.Server_RemoveBlock: Blocks.Removing",
                    FeatureId = Features.EventBlockBuild,
                    Target = () => EventHelpers.Declared(typeof(mBuild), "Server_RemoveBlock"),
                    Prefix = PatchSpec.Hook(typeof(Blocks), nameof(ServerRemove_Prefix))
                },
                new PatchSpec
                {
                    // Erase area, erase group, erase non-structural and armour refit (4.4.4).
                    Id = "mBuild.Server_RemoveBlocks: Blocks.Removing (many at once)",
                    FeatureId = Features.EventBlockBuild,
                    Target = () => EventHelpers.Declared(typeof(mBuild), "Server_RemoveBlocks"),
                    Prefix = PatchSpec.Hook(typeof(Blocks), nameof(ServerRemoveMany_Prefix))
                }
            });

            private static readonly EventHook RemovedHook = new EventHook(Features.EventBlockBuild, () => new[]
            {
                new PatchSpec
                {
                    Id = "ConstructBasics.PermanentlyRemoveBlock: Blocks.Removed",
                    FeatureId = Features.EventBlockBuild,
                    Target = () => EventHelpers.Declared(typeof(ConstructBasics), "PermanentlyRemoveBlock"),
                    Prefix = PatchSpec.Hook(typeof(Blocks), nameof(PermanentlyRemove_Prefix))
                },
                new PatchSpec
                {
                    Id = "ConstructBasics.PermanentlyRemoveBlocks: Blocks.Removed (many at once)",
                    FeatureId = Features.EventBlockBuild,
                    Target = () => EventHelpers.Declared(typeof(ConstructBasics), "PermanentlyRemoveBlocks"),
                    Prefix = PatchSpec.Hook(typeof(Blocks), nameof(PermanentlyRemoveMany_Prefix))
                }
            });

            private static readonly EventHook DestroyedHook = new EventHook(Features.EventBlockDestroyed, () => new[]
            {
                new PatchSpec
                {
                    Id = "Block.MainThreadHealthIsZeroSoKill: Blocks.Destroyed",
                    FeatureId = Features.EventBlockDestroyed,
                    Target = () => EventHelpers.Declared(typeof(Block), "MainThreadHealthIsZeroSoKill"),
                    Prefix = PatchSpec.Hook(typeof(Blocks), nameof(Kill_Prefix)),
                    Postfix = PatchSpec.Hook(typeof(Blocks), nameof(Kill_Postfix))
                }
            });

            private static readonly EventHook RepairedHook = new EventHook(Features.EventBlockRepaired, () => new[]
            {
                new PatchSpec
                {
                    // Virtual; MainConstruct's override calls this base method, so one patch covers every construct.
                    Id = "AllConstruct.BlockRepairedSoPerformAllActions: Blocks.Repaired",
                    FeatureId = Features.EventBlockRepaired,
                    Target = () => EventHelpers.Declared(typeof(AllConstruct), "BlockRepairedSoPerformAllActions"),
                    Postfix = PatchSpec.Hook(typeof(Blocks), nameof(Repaired_Postfix))
                }
            });

            // ---- channels ----------------------------------------------------------------------------------

            /// <summary>
            /// A player (or a game action on their behalf: mirror, fill, replace, armour refit, the gait driver's "Add legs") is
            /// about to place a block, turret, spin block or saved sub-object. Raised before the game's own checks, so the game can
            /// still refuse it (doesn't fit, can't afford). With the build mirror on, each mirrored copy is an event of its own;
            /// <see cref="BlockPlacingEvent.Construct"/> can then be the turret on the other side. For a replacement or refit
            /// it is raised before anything is removed, so cancelling keeps the old block. Not raised for blocks that undo puts back.
            /// In multiplayer the host can't tell a prefab another player pastes from an undo, so its blocks aren't asked about
            /// either; use <see cref="Content.PreventPaste"/> to keep blocks out of prefabs.
            /// Cancellable. Host.
            /// </summary>
            public static EventChannel<BlockPlacingEvent> Placing { get; } = new EventChannel<BlockPlacingEvent>(
                "Blocks.Placing", EventSide.Host, "A player is about to place a block.", PlacingHook);

            /// <summary>
            /// A new block was placed on a craft (player building, prefab, tutorial). Not raised for blocks created while a craft
            /// spawns from its blueprint: use <see cref="Constructs.Spawned"/> for those. All machines.
            /// </summary>
            public static EventChannel<BlockPlacedEvent> Placed { get; } = new EventChannel<BlockPlacedEvent>(
                "Blocks.Placed", EventSide.All, "A new block was placed.", PlacedHook);

            /// <summary>
            /// A player is about to remove a block (or a whole turret). Erasing an area or refitting armour raises it once per block;
            /// cancelling keeps that block. Cancellable. Host.
            /// </summary>
            public static EventChannel<BlockRemovingEvent> Removing { get; } = new EventChannel<BlockRemovingEvent>(
                "Blocks.Removing", EventSide.Host, "A player is about to remove a block.", RemovingHook);

            /// <summary>
            /// A block is being removed from a craft's design: by a player, by separation into debris, or by other game code.
            /// Raised just before, while the block can still be read. All machines.
            /// </summary>
            public static EventChannel<BlockRemovedEvent> Removed { get; } = new EventChannel<BlockRemovedEvent>(
                "Blocks.Removed", EventSide.All, "A block is about to be removed from the design.", RemovedHook);

            /// <summary>A block's health reached zero from damage and it was destroyed (it stays in the design for repair). Host.</summary>
            public static EventChannel<BlockDestroyedEvent> Destroyed { get; } = new EventChannel<BlockDestroyedEvent>(
                "Blocks.Destroyed", EventSide.Host, "A block was destroyed by damage.", DestroyedHook);

            /// <summary>A destroyed block was repaired back to life (repair bots, tentacles, the repair tool, instant repair). All machines.</summary>
            public static EventChannel<BlockRepairedEvent> Repaired { get; } = new EventChannel<BlockRepairedEvent>(
                "Blocks.Repaired", EventSide.All, "A destroyed block was repaired.", RepairedHook);

            // ---- patch bodies ------------------------------------------------------------------------------

            [ThreadStatic] private static int _replaceDepth;

            private static AccessTools.FieldRef<ReplaceBlockCommand, List<Command>> _removeCommands;
            private static AccessTools.FieldRef<ReplaceBlockCommand, List<PlaceBlockCommand>> _placeCommands;
            private static AccessTools.FieldRef<Command, SafeConstruct> _commandConstruct;
            private static AccessTools.FieldRef<Command, Vector3i> _commandPosition;
            private static AccessTools.FieldRef<Command, Quaternion> _commandRotation;
            private static AccessTools.FieldRef<PlaceBlockCommand, ItemDefinition> _commandItem;

            private static System.Reflection.MethodBase ReplaceTarget()
            {
                _removeCommands = FieldRefs.Get<ReplaceBlockCommand, List<Command>>("removeCommands");
                _placeCommands = FieldRefs.Get<ReplaceBlockCommand, List<PlaceBlockCommand>>("placeCommands");
                _commandConstruct = FieldRefs.Get<Command, SafeConstruct>("construct");
                _commandPosition = FieldRefs.Get<Command, Vector3i>("pos");
                _commandRotation = FieldRefs.Get<Command, Quaternion>("rot");
                _commandItem = FieldRefs.Get<PlaceBlockCommand, ItemDefinition>("item");
                return EventHelpers.Declared(typeof(ReplaceBlockCommand), "Execute");
            }

            private static bool RaisePlacing(AllConstruct construct, ItemDefinition item, Vector3i position, Quaternion rotation, PlacingKind kind)
            {
                if (construct == null || item == null) return true;
                var e = new BlockPlacingEvent(construct, item.ComponentId.Guid, position, rotation, construct.GetTeam(), PlaceOptions.None, kind);
                Placing.Raise(e);
                return !e.IsCancelled;
            }

            // The command holds one list of removals and one of placements: first the block itself, then its mirror images.
            private static void Replace_Prefix(ReplaceBlockCommand __instance)
            {
                _replaceDepth++; // the single-block hooks stay quiet inside
                if (Net.IsClient || !AsksBeforePlacing) return;
                var removes = _removeCommands(__instance);
                var places = _placeCommands(__instance);
                if (removes == null || places == null) return;
                for (int i = 0; i < places.Count; i++)
                {
                    var place = places[i];
                    if (_commandConstruct(place) == null || !_commandConstruct(place).TryGet(out AllConstruct c)) continue;
                    if (RaisePlacing(c, _commandItem(place), _commandPosition(place), _commandRotation(place), PlacingKind.Replace)) continue;
                    if (i == 0 || !TryKeepOldBlock(removes, c, _commandPosition(place)))
                    {
                        // The block itself, or an image whose old block can't be told apart: leave everything as it is. With both
                        // lists empty the command does nothing, and neither does undoing it.
                        removes.Clear();
                        places.Clear();
                        return;
                    }
                    places.RemoveAt(i--);
                }
            }

            // Takes the removal of the block at a mirror image's cell out of the list. True when there is nothing to keep there.
            private static bool TryKeepOldBlock(List<Command> removes, AllConstruct c, Vector3i cell)
            {
                var block = c.AllBasicsRestricted.GetBlockViaLocalPosition(cell);
                var sub = c.AllBasicsRestricted.GetSubConstructableViaLocalPosition(cell);
                if (block == null && sub == null) return true;
                int found = removes.FindIndex(r =>
                {
                    var on = _commandConstruct(r);
                    if (on == null || !on.TryGet(out AllConstruct rc) || rc != c) return false;
                    var at = _commandPosition(r); // the block's own position, which for a beam can be another cell
                    return at == cell || (block != null && at == block.LocalPosition) || (sub != null && at == sub.SpawnedLocalPosition);
                });
                if (found < 0) return false;
                // The first removal belongs to the block itself: a block on the mirror plane is replaced only once.
                if (found > 0) removes.RemoveAt(found);
                return true;
            }

            // Runs whether or not the original ran or threw.
            private static void Replace_Finalizer()
            {
                if (_replaceDepth > 0) _replaceDepth--;
            }

            // Takes the cancelled blocks out of the refit for this run and puts them back afterwards (undo and redo use the same list).
            private static void Refit_Prefix(ArmorRefitGroup __instance, bool refitted, out List<RefittedBlock> __state)
            {
                __state = null;
                _replaceDepth++;
                if (Net.IsClient || !AsksBeforePlacing || !__instance.Construct.TryGet(out AllConstruct c)) return;
                HashSet<RefittedBlock> cancelled = null;
                foreach (var b in __instance.Blocks)
                {
                    if (b.Refitted == refitted || b.IsRepaint) continue;
                    var now = c.AllBasicsRestricted.GetBlockViaLocalPosition(b.Position);
                    if (now == null || now.LocalPosition != b.Position || now.item != b.Version(!refitted).Item) continue; // the game skips it too
                    if (RaisePlacing(c, b.Version(refitted).Item, b.Position, b.Rotation, PlacingKind.Replace)) continue;
                    if (cancelled == null) cancelled = new HashSet<RefittedBlock>();
                    cancelled.Add(b);
                }
                if (cancelled == null) return;
                __state = new List<RefittedBlock>(__instance.Blocks);
                __instance.Blocks.RemoveAll(cancelled.Contains);
            }

            private static void Refit_Finalizer(ArmorRefitGroup __instance, List<RefittedBlock> __state)
            {
                if (_replaceDepth > 0) _replaceDepth--;
                if (__state == null) return;
                __instance.Blocks.Clear();
                __instance.Blocks.AddRange(__state);
            }

            [ThreadStatic] private static int _restoreDepth;

            private static void Restore_Prefix() => _restoreDepth++;

            private static void Restore_Finalizer()
            {
                if (_restoreDepth > 0) _restoreDepth--;
            }

            private static void BeginRequest_Prefix(SpawnRequest R, out bool __state)
            {
                // Pasted prefabs name the command they belong to; restored blocks don't.
                __state = R != null && R.Source == SpawnSource.TransferDatabasePrefab && R.PrefabCommand == null;
                if (__state) _restoreDepth++;
            }

            private static void BeginRequest_Finalizer(bool __state)
            {
                if (__state && _restoreDepth > 0) _restoreDepth--;
            }

            private static bool LoadSubobject_Prefix(Vector3i matrixElement, Quaternion rotation, Blueprint sc, AllConstruct construct)
            {
                if (Net.IsClient || sc == null || construct == null || !AsksBeforePlacing) return true;
                var item = EventHelpers.FindItem(sc.ItemNumber);
                var e = new BlockPlacingEvent(construct, item?.ComponentId.Guid ?? Guid.Empty, matrixElement, rotation, construct.GetTeam(),
                    PlaceOptions.None, PlacingKind.SavedSubobject) { Subobject = sc };
                Placing.Raise(e);
                return !e.IsCancelled;
            }

            private static bool ServerPlaceSub_Prefix(AllConstruct C, Guid itemGuid, Vector3i localPos, Quaternion localRotation, ObjectId team, ref SubConstruct __result)
            {
                if (C == null || _replaceDepth > 0 || !AsksBeforePlacing) return true;
                var e = new BlockPlacingEvent(C, itemGuid, localPos, localRotation, team, PlaceOptions.None, PlacingKind.Subconstruct);
                Placing.Raise(e);
                if (!e.IsCancelled) return true;
                __result = null;
                return false;
            }

            private static bool ServerPlace_Prefix(AllConstruct C, Guid itemGuid, Vector3i localPos, Quaternion localRotation, ObjectId team, PlaceOptions placeOptions, ref bool __result)
            {
                // Inside a replace or a refit, Placing was already raised before anything was removed.
                if (C == null || _replaceDepth > 0 || !AsksBeforePlacing) return true;
                var e = new BlockPlacingEvent(C, itemGuid, localPos, localRotation, team, placeOptions, PlacingKind.Block);
                Placing.Raise(e);
                if (!e.IsCancelled) return true;
                __result = false;
                return false;
            }

            private static void AddBlock_Postfix(Block B, bool isPlacedAsAPrefab, bool __result)
            {
                if (!__result || B == null || !Placed.HasSubscribers) return;
                Placed.Raise(new BlockPlacedEvent(B, EventHelpers.ConstructOf(B), isPlacedAsAPrefab));
            }

            private static bool ServerRemove_Prefix(AllConstruct C, Vector3 localPosition, ObjectId team, IDamageLogger gunner, ref bool __result)
            {
                if (C == null || !Removing.HasSubscribers) return true;
                var position = (Vector3i)localPosition;
                Block block = null;
                SubConstruct sub = null;
                try
                {
                    block = C.AllBasicsRestricted.GetBlockViaLocalPosition(position);
                    sub = C.AllBasicsRestricted.GetSubConstructableViaLocalPosition(position);
                    if (block != null && block.item != null && block.item.ItemType == enumItemType.subconstructableActiveBlock && block.SubConstruct != null)
                        sub = block.SubConstruct as SubConstruct;
                }
                catch (Exception ex)
                {
                    FtdApi.Log.VerboseOnce("blocks-removing-lookup", () => "Blocks.Removing could not look up the block: " + ex.Message);
                }
                if (block == null && sub == null) return true; // nothing there; the game does nothing either

                var e = new BlockRemovingEvent(C, block, sub, position, team);
                Removing.Raise(e);
                if (!e.IsCancelled) return true;
                __result = false;
                return false;
            }

            private static void ServerRemoveMany_Prefix(AllConstruct C, ref IList<Vector3i> localPositions, ObjectId team)
            {
                if (C == null || localPositions == null || !Removing.HasSubscribers) return;
                var decided = new Dictionary<Block, bool>();
                var kept = new List<Vector3i>(localPositions.Count);
                foreach (var position in localPositions)
                {
                    var block = C.AllBasicsRestricted.GetBlockViaLocalPosition(position);
                    // The same test as the game's: these are not removed here.
                    if (block == null || block.item == null || block.item.ItemType == enumItemType.subconstructableActiveBlock || !block.CanIRemoveBlock()) continue;
                    if (!decided.TryGetValue(block, out bool remove))
                    {
                        var e = new BlockRemovingEvent(C, block, null, block.LocalPosition, team);
                        Removing.Raise(e);
                        decided[block] = remove = !e.IsCancelled;
                    }
                    if (remove) kept.Add(position);
                }
                localPositions = kept; // a new list: the caller keeps its own
            }

            // A prefix: the method takes the blocks out of the craft as it goes.
            private static void PermanentlyRemoveMany_Prefix(IList<Block> blocks)
            {
                if (blocks == null || !Removed.HasSubscribers) return;
                var seen = new HashSet<Block>();
                foreach (var b in blocks)
                    if (b != null && seen.Add(b)) Removed.Raise(new BlockRemovedEvent(b, EventHelpers.ConstructOf(b), b.IsAlive));
            }

            private static void PermanentlyRemove_Prefix(Block B)
            {
                if (B == null || !Removed.HasSubscribers) return;
                Removed.Raise(new BlockRemovedEvent(B, EventHelpers.ConstructOf(B), B.IsAlive));
            }

            // __state: the block's construct before it dies (dying can split the block off into debris).
            private static void Kill_Prefix(Block __instance, out AllConstruct __state)
            {
                __state = Destroyed.HasSubscribers ? EventHelpers.ConstructOf(__instance) : null;
            }

            private static void Kill_Postfix(Block __instance, IDamageDescription DD, AllConstruct __state)
            {
                if (__instance == null || !Destroyed.HasSubscribers) return;
                Destroyed.Raise(new BlockDestroyedEvent(__instance, __state ?? EventHelpers.ConstructOf(__instance), DD));
            }

            private static void Repaired_Postfix(AllConstruct __instance, Block B)
            {
                if (B == null || !Repaired.HasSubscribers) return;
                Repaired.Raise(new BlockRepairedEvent(B, __instance));
            }
        }
    }

    /// <summary>Common properties of events about one block.</summary>
    public abstract class BlockEventBase : GameEvent
    {
        protected BlockEventBase(Block block, AllConstruct construct)
        {
            Block = block;
            Construct = construct;
        }

        /// <summary>The block. Game object: its members can change between game versions.</summary>
        public Block Block { get; }

        /// <summary>The construct the block is on: the craft, or a turret/spin block subconstruct.</summary>
        public AllConstruct Construct { get; }

        /// <summary>The craft (the main construct), even when the block is on a turret.</summary>
        public MainConstruct MainConstruct => EventHelpers.MainOf(Construct);

        public ItemDefinition Item => Block?.item;

        /// <summary>The block type's name, e.g. "Metal Block".</summary>
        public string ItemName => EventHelpers.ItemName(Item);

        public Guid ItemGuid => Item?.ComponentId.Guid ?? Guid.Empty;

        /// <summary>Position on <see cref="Construct"/>, in blocks.</summary>
        public Vector3i LocalPosition => Block != null ? Block.LocalPosition : default;
    }

    public sealed class BlockPlacingEvent : CancellableEvent
    {
        private ItemDefinition _item;
        private bool _itemLooked;

        internal BlockPlacingEvent(AllConstruct construct, Guid itemGuid, Vector3i localPosition, Quaternion localRotation, ObjectId team, PlaceOptions options, PlacingKind kind)
        {
            Kind = kind;
            Construct = construct;
            ItemGuid = itemGuid;
            LocalPosition = localPosition;
            LocalRotation = localRotation;
            Team = team;
            Options = options;
        }

        /// <summary>The construct being built on: the craft, or a turret/spin block subconstruct.</summary>
        public AllConstruct Construct { get; }

        public MainConstruct MainConstruct => EventHelpers.MainOf(Construct);

        public Guid ItemGuid { get; }

        /// <summary>The block type being placed (looked up on first use).</summary>
        public ItemDefinition Item
        {
            get
            {
                if (!_itemLooked)
                {
                    _item = EventHelpers.FindItem(ItemGuid);
                    _itemLooked = true;
                }
                return _item;
            }
        }

        public string ItemName => EventHelpers.ItemName(Item);

        public Vector3i LocalPosition { get; }

        public Quaternion LocalRotation { get; }

        /// <summary>The team of the player placing it.</summary>
        public ObjectId Team { get; }

        /// <summary>The game's placement flags.</summary>
        public PlaceOptions Options { get; }

        /// <summary>True when the block is part of a prefab being placed.</summary>
        public bool IsPrefab => (Options & PlaceOptions.UsePrefabForBlockInitialise) != 0;

        /// <summary>A normal block, a replacement of an existing block, a turret/spin block or a saved sub-object.</summary>
        public PlacingKind Kind { get; }

        /// <summary>The whole sub-object being placed, for <see cref="PlacingKind.SavedSubobject"/>; otherwise null. Don't change it.</summary>
        public Blueprint Subobject { get; internal set; }
    }

    /// <summary>What a <see cref="BlockPlacingEvent"/> is placing.</summary>
    public enum PlacingKind
    {
        /// <summary>A normal block.</summary>
        Block,

        /// <summary>Replacing the block already at the position, or refitting armour. Cancelling keeps the old block.</summary>
        Replace,

        /// <summary>A turret, spin block or other block that creates a subconstruct.</summary>
        Subconstruct,

        /// <summary>
        /// A saved sub-object with everything on it, or a leg from the gait driver's "Add legs". One event for the whole thing
        /// (<see cref="BlockPlacingEvent.Subobject"/>); its blocks don't raise events of their own.
        /// </summary>
        SavedSubobject
    }

    public sealed class BlockPlacedEvent : BlockEventBase
    {
        internal BlockPlacedEvent(Block block, AllConstruct construct, bool isPrefab) : base(block, construct)
        {
            IsPrefab = isPrefab;
        }

        /// <summary>True when the block came from a prefab.</summary>
        public bool IsPrefab { get; }
    }

    public sealed class BlockRemovingEvent : CancellableEvent
    {
        internal BlockRemovingEvent(AllConstruct construct, Block block, SubConstruct subconstruct, Vector3i localPosition, ObjectId team)
        {
            Construct = construct;
            Block = block;
            Subconstruct = subconstruct;
            LocalPosition = localPosition;
            Team = team;
        }

        public AllConstruct Construct { get; }

        public MainConstruct MainConstruct => EventHelpers.MainOf(Construct);

        /// <summary>The block at the position (null when only a subconstruct is there).</summary>
        public Block Block { get; }

        /// <summary>Set when the removal takes away a whole turret or spin block with everything on it.</summary>
        public SubConstruct Subconstruct { get; }

        public bool RemovesSubconstruct => Subconstruct != null;

        public ItemDefinition Item => Block?.item;

        public string ItemName => EventHelpers.ItemName(Item);

        public Vector3i LocalPosition { get; }

        public ObjectId Team { get; }
    }

    public sealed class BlockRemovedEvent : BlockEventBase
    {
        internal BlockRemovedEvent(Block block, AllConstruct construct, bool wasAlive) : base(block, construct)
        {
            WasAlive = wasAlive;
        }

        /// <summary>False when the block was already destroyed (a dead block being cleared from the design).</summary>
        public bool WasAlive { get; }
    }

    public sealed class BlockDestroyedEvent : BlockEventBase
    {
        internal BlockDestroyedEvent(Block block, AllConstruct construct, IDamageDescription damage) : base(block, construct)
        {
            Damage = damage;
        }

        /// <summary>The damage that destroyed it.</summary>
        public IDamageDescription Damage { get; }

        /// <summary>Who did it (for kill credit). May be null.</summary>
        public IDamageLogger Gunner => Damage?.DamageLogger;
    }

    public sealed class BlockRepairedEvent : BlockEventBase
    {
        internal BlockRepairedEvent(Block block, AllConstruct construct) : base(block, construct)
        {
        }
    }
}
