using System;
using System.Runtime.CompilerServices;
using BrilliantSkies.Blocks.Feet;
using BrilliantSkies.Core.Timing;
using FtdModApi.Patching;
using UnityEngine;

namespace FtdModApi
{
    public static partial class Events
    {
        /// <summary>
        /// Walkers (game 4.4.4): legs with clampy feet, usually driven by a gait driver. To change how much power legs need, see
        /// <see cref="WalkerApi"/>.
        /// </summary>
        public static class Walkers
        {
            // Planted and Lifted share one hook: each needs the other's patch to keep the two in step.
            private static readonly EventHook FootHook = new EventHook(Features.EventWalkers, () => new[]
            {
                new PatchSpec
                {
                    Id = "ClampyFoot.Clamp: Walkers.FootPlanted",
                    FeatureId = Features.EventWalkers,
                    Target = () => EventHelpers.Declared(typeof(ClampyFoot), nameof(ClampyFoot.Clamp)),
                    Postfix = PatchSpec.Hook(typeof(Walkers), nameof(Clamp_Postfix))
                },
                new PatchSpec
                {
                    Id = "ClampyFoot.Unclamp: Walkers.FootLifted",
                    FeatureId = Features.EventWalkers,
                    Target = () => EventHelpers.Declared(typeof(ClampyFoot), nameof(ClampyFoot.Unclamp)),
                    Prefix = PatchSpec.Hook(typeof(Walkers), nameof(Unclamp_Prefix))
                }
            });

            private static readonly EventHook BalanceHook = new EventHook(Features.EventWalkers, () => new[]
            {
                new PatchSpec
                {
                    // Every physics step, for every craft, right after the game has worked out whether it can stand.
                    Id = "ClampyFeetProcessing.Perform: Walkers.LostBalance/RegainedBalance",
                    FeatureId = Features.EventWalkers,
                    Target = () => EventHelpers.Declared(typeof(ClampyFeetProcessing), nameof(ClampyFeetProcessing.Perform)),
                    Postfix = PatchSpec.Hook(typeof(Walkers), nameof(Perform_Postfix))
                }
            });

            /// <summary>
            /// A clampy foot took hold of the ground (or of another craft): a walker's step, or any other clampy foot closing.
            /// <see cref="FootPlanted"/> and <see cref="FootLifted"/> always take turns for a foot. A foot that lets go and takes hold
            /// again within the same moment counts as staying down, and a new step within 0.2 s of the last is left out (read
            /// <c>Foot.IsClamped</c> for the state right now). Main thread. Don't change block settings in a handler: they are saved
            /// with the design. All machines.
            /// </summary>
            public static EventChannel<FootPlantedEvent> FootPlanted { get; } = new EventChannel<FootPlantedEvent>(
                "Walkers.FootPlanted", EventSide.All, "A clampy foot took hold of the ground.", FootHook);

            /// <summary>
            /// A clampy foot that was holding on let go: a walker lifting its foot, the ground falling away, or the clamp switched off.
            /// Not raised when the foot is destroyed or removed, or its craft goes away. Main thread. All machines.
            /// </summary>
            public static EventChannel<FootLiftedEvent> FootLifted { get; } = new EventChannel<FootLiftedEvent>(
                "Walkers.FootLifted", EventSide.All, "A clampy foot let go of the ground.", FootHook);

            /// <summary>
            /// A craft standing on clampy feet can no longer hold itself up: its weight is further outside its feet than a 15 degree
            /// lean can correct, so it is falling over. Raised once it has lasted 0.3 s. It ends with <see cref="RegainedBalance"/>
            /// when its weight is over its feet again. Main thread. All machines.
            /// </summary>
            public static EventChannel<WalkerBalanceEvent> LostBalance { get; } = new EventChannel<WalkerBalanceEvent>(
                "Walkers.LostBalance", EventSide.All, "A walker lost its balance and is falling over.", BalanceHook);

            /// <summary>A craft that had lost its balance stands over its feet again (for 0.3 s). Main thread. All machines.</summary>
            public static EventChannel<WalkerBalanceEvent> RegainedBalance { get; } = new EventChannel<WalkerBalanceEvent>(
                "Walkers.RegainedBalance", EventSide.All, "A walker that had fallen over stands over its feet again.", BalanceHook);

            // ---- feet -------------------------------------------------------------------------------------

            // The rules for each foot are in FootTracker (offline-tested); this part only feeds it from the game.
            private static readonly System.Diagnostics.Stopwatch _clock = System.Diagnostics.Stopwatch.StartNew();
            private static readonly ConditionalWeakTable<ClampyFoot, FootTracker> _feet = new ConditionalWeakTable<ClampyFoot, FootTracker>();

            // Once the hook is in, every foot is followed, with or without handlers, so a handler added later starts from the truth.
            private static bool WatchesFeet => FootHook.IsInstalled;

            // Usually a physics worker thread: copy what is needed here and hand it to the main thread.
            private static void Clamp_Postfix(ClampyFoot __instance, bool __result)
            {
                if (!__result || __instance is null || !WatchesFeet) return;
                if (!_feet.GetOrCreateValue(__instance).Clamped(_clock.Elapsed.TotalSeconds)) return;
                if (!FootPlanted.HasSubscribers) return;
                if (!TryContact(__instance, out var position)) return;
                FootPlanted.RaiseOnMainThread(new FootPlantedEvent(__instance, position));
            }

            private static void Unclamp_Prefix(ClampyFoot __instance)
            {
                if (__instance is null || !__instance.IsClamped || !WatchesFeet) return;
                var tracker = _feet.GetOrCreateValue(__instance);
                if (!tracker.Unclamping()) return;
                TryContact(__instance, out var position);
                // Decided on the main thread, after the game's step: a foot that took hold again by then never lifted.
                MainThread.PostLater(() =>
                {
                    if (!tracker.DecideLift()) return;
                    if (!FootLifted.HasSubscribers || !__instance.IsAlive) return;
                    var craft = EventHelpers.MainOf(EventHelpers.ConstructOf(__instance));
                    if (craft == null || craft.Destroyed) return;
                    FootLifted.Raise(new FootLiftedEvent(__instance, position));
                });
            }

            private static bool TryContact(ClampyFoot foot, out Vector3 position)
            {
                try
                {
                    position = foot.ContactPoint;
                    return true;
                }
                catch
                {
                    position = Vector3.zero;
                    return false;
                }
            }

            // ---- balance ----------------------------------------------------------------------------------

            private static readonly ConditionalWeakTable<ClampyFeetProcessing, BalanceTracker> _balance =
                new ConditionalWeakTable<ClampyFeetProcessing, BalanceTracker>();

            // Physics worker thread, once per craft per step. One craft's steps never run at the same time, so its state needs no lock.
            // Followed whenever the hook is in (not only while someone listens), so a handler added later starts from the truth.
            // The rules are in BalanceTracker (offline-tested).
            private static void Perform_Postfix(ClampyFeetProcessing __instance, ITimeStep dt)
            {
                if (__instance is null || !BalanceHook.IsInstalled) return;
                bool lost = __instance.Leaning.CannotStand;
                if (!_balance.TryGetValue(__instance, out var s))
                {
                    if (!lost) return; // craft that never fell (most of them, and every craft without feet) cost one lookup
                    s = _balance.GetValue(__instance, _ => new BalanceTracker());
                }
                if (s.Step(lost, dt?.DeltaTime ?? 0f) == BalanceTracker.Change.None) return;
                var craft = __instance._construct;
                if (craft == null || craft.Destroyed) return;
                var channel = lost ? LostBalance : RegainedBalance;
                if (channel.HasSubscribers) channel.RaiseOnMainThread(new WalkerBalanceEvent(craft, lost, __instance.LegsDown));
            }
        }
    }

    /// <summary>A clampy foot took hold.</summary>
    public sealed class FootPlantedEvent : GameEvent
    {
        internal FootPlantedEvent(ClampyFoot foot, Vector3 position)
        {
            Foot = foot;
            Position = position;
        }

        /// <summary>The foot. Game object.</summary>
        public ClampyFoot Foot { get; }

        /// <summary>The craft it belongs to. Game object.</summary>
        public MainConstruct Construct => EventHelpers.MainOf(EventHelpers.ConstructOf(Foot));

        public string Name => EventHelpers.SafeName(Construct);

        /// <summary>Where it stands (world).</summary>
        public Vector3 Position { get; }

        /// <summary>Metres across (1 to 7).</summary>
        public int Size => EventHelpers.FootSize(Foot);
    }

    /// <summary>A clampy foot let go.</summary>
    public sealed class FootLiftedEvent : GameEvent
    {
        internal FootLiftedEvent(ClampyFoot foot, Vector3 position)
        {
            Foot = foot;
            Position = position;
        }

        /// <summary>The foot. Game object.</summary>
        public ClampyFoot Foot { get; }

        /// <summary>The craft it belongs to. Game object.</summary>
        public MainConstruct Construct => EventHelpers.MainOf(EventHelpers.ConstructOf(Foot));

        public string Name => EventHelpers.SafeName(Construct);

        /// <summary>Where it stood when it let go (world).</summary>
        public Vector3 Position { get; }

        /// <summary>Metres across (1 to 7).</summary>
        public int Size => EventHelpers.FootSize(Foot);
    }

    /// <summary>A walker lost or regained its balance.</summary>
    public sealed class WalkerBalanceEvent : GameEvent
    {
        internal WalkerBalanceEvent(MainConstruct construct, bool lost, int legsDown)
        {
            Construct = construct;
            IsFalling = lost;
            LegsDown = legsDown;
        }

        /// <summary>The craft. Game object.</summary>
        public MainConstruct Construct { get; }

        public string Name => EventHelpers.SafeName(Construct);

        /// <summary>True for <see cref="Events.Walkers.LostBalance"/>, false for <see cref="Events.Walkers.RegainedBalance"/>.</summary>
        public bool IsFalling { get; }

        /// <summary>How many of its legs had a foot on the ground at that moment.</summary>
        public int LegsDown { get; }
    }
}
