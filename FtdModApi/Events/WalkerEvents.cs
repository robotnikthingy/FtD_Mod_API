using System;
using System.Runtime.CompilerServices;
using BrilliantSkies.Blocks.Feet;
using FtdModApi.Patching;
using UnityEngine;

namespace FtdModApi
{
    public static partial class Events
    {
        /// <summary>Walkers (game 4.4.4): legs with clampy feet, driven by a gait driver.</summary>
        public static class Walkers
        {
            private static readonly EventHook FootHook = new EventHook(Features.EventWalkers, () => new[]
            {
                new PatchSpec
                {
                    Id = "ClampyFoot.Clamp: Walkers.FootPlanted",
                    FeatureId = Features.EventWalkers,
                    Target = () => EventHelpers.Declared(typeof(ClampyFoot), nameof(ClampyFoot.Clamp)),
                    Postfix = PatchSpec.Hook(typeof(Walkers), nameof(Clamp_Postfix))
                }
            });

            /// <summary>
            /// A clampy foot took hold of the ground (or of another craft): a walker's step, or any other clampy foot closing. At most
            /// once per foot every 0.2 s. Don't change block settings in a handler: they are saved with the design. All machines.
            /// </summary>
            public static EventChannel<FootPlantedEvent> FootPlanted { get; } = new EventChannel<FootPlantedEvent>(
                "Walkers.FootPlanted", EventSide.All, "A clampy foot took hold of the ground.", FootHook);

            private sealed class LastStep
            {
                public double Time = double.MinValue;
            }

            private const double MinInterval = 0.2;
            private static readonly System.Diagnostics.Stopwatch _clock = System.Diagnostics.Stopwatch.StartNew();
            private static readonly ConditionalWeakTable<ClampyFoot, LastStep> _lastStep = new ConditionalWeakTable<ClampyFoot, LastStep>();

            // Physics worker thread: copy what is needed here and hand it to the main thread.
            private static void Clamp_Postfix(ClampyFoot __instance, bool __result)
            {
                if (!__result || __instance is null || !FootPlanted.HasSubscribers) return;
                var last = _lastStep.GetOrCreateValue(__instance);
                double now = _clock.Elapsed.TotalSeconds;
                lock (last)
                {
                    if (now - last.Time < MinInterval) return; // a foot on rough ground lets go and grabs again
                    last.Time = now;
                }
                Vector3 position;
                try
                {
                    position = __instance.ContactPoint;
                }
                catch
                {
                    return;
                }
                FootPlanted.RaiseOnMainThread(new FootPlantedEvent(__instance, position));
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
        public int Size
        {
            get
            {
                var s = Foot?.item?.SizeInfo;
                return s == null ? 1 : Math.Max(1, s.SizePos.x + s.SizeNeg.x + 1);
            }
        }
    }
}
