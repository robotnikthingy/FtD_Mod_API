using System;
using System.Collections.Generic;
using BrilliantSkies.Blocks.MissileComponents;
using BrilliantSkies.Core;
using BrilliantSkies.Core.Id;
using BrilliantSkies.Ftd.Constructs.Hacking;
using FtdModApi.Patching;
using HarmonyLib;

namespace FtdModApi
{
    public static partial class Events
    {
        /// <summary>
        /// Hacking cables (game 4.4.4): a medium missile with a Hacking cable head latches onto an enemy craft and captures it if
        /// the cable holds long enough. To change how strong or fast hacking is, see <see cref="HackingApi"/>.
        /// </summary>
        public static class Hacking
        {
            private static AccessTools.FieldRef<HackingCaptureManager, List<HackLink>> _links;

            private static readonly EventHook LatchHook = new EventHook(Features.EventHacking, () => new[]
            {
                new PatchSpec
                {
                    Id = "HackingCaptureManager.NewLink: Hacking.Latching/Latched",
                    FeatureId = Features.EventHacking,
                    Target = () => EventHelpers.Declared(typeof(HackingCaptureManager), nameof(HackingCaptureManager.NewLink)),
                    Prefix = PatchSpec.Hook(typeof(Hacking), nameof(NewLink_Prefix)),
                    Postfix = PatchSpec.Hook(typeof(Hacking), nameof(NewLink_Postfix))
                }
            });

            private static readonly EventHook ProgressHook = new EventHook(Features.EventHacking, () => new[]
            {
                new PatchSpec
                {
                    // Once a second, just before the game drops broken cables and works out the next second of every hack.
                    Id = "HackingCaptureManager.DropBrokenLinks: Hacking.Progressed/Broken",
                    FeatureId = Features.EventHacking,
                    Target = () =>
                    {
                        _links = FieldRefs.Get<HackingCaptureManager, List<HackLink>>("_links");
                        return EventHelpers.Declared(typeof(HackingCaptureManager), "DropBrokenLinks");
                    },
                    Prefix = PatchSpec.Hook(typeof(Hacking), nameof(DropBrokenLinks_Prefix))
                }
            });

            // Also used by Constructs.TeamChanging, so a hack cancelled there costs the craft nothing.
            internal static readonly EventHook CaptureHook = new EventHook(Features.EventHacking, () => new[]
            {
                new PatchSpec
                {
                    Id = "HackingCaptureManager.Capture: Hacking.Capturing/Captured",
                    FeatureId = Features.EventHacking,
                    Target = () => EventHelpers.Declared(typeof(HackingCaptureManager), "Capture"),
                    Prefix = PatchSpec.Hook(typeof(Hacking), nameof(Capture_Prefix)),
                    Postfix = PatchSpec.Hook(typeof(Hacking), nameof(Capture_Postfix)),
                    Finalizer = PatchSpec.Hook(typeof(Hacking), nameof(Capture_Finalizer))
                }
            });

            /// <summary>
            /// A hacking cable hit an enemy craft and is about to latch on. Cancel to make the craft immune. In multiplayer the other
            /// players can still see the refused cable attached for a while; it does nothing. Host.
            /// </summary>
            public static EventChannel<HackLatchingEvent> Latching { get; } = new EventChannel<HackLatchingEvent>(
                "Hacking.Latching", EventSide.Host, "A hacking cable is about to latch onto a craft.", LatchHook);

            /// <summary>A hacking cable latched onto a craft; the hack starts. Host.</summary>
            public static EventChannel<HackLatchedEvent> Latched { get; } = new EventChannel<HackLatchedEvent>(
                "Hacking.Latched", EventSide.Host, "A hacking cable latched onto a craft.", LatchHook);

            /// <summary>
            /// A hack in progress, once a second for each: how far it is, how strong both sides are, whether it is held up. Host.
            /// </summary>
            public static EventChannel<HackProgressEvent> Progressed { get; } = new EventChannel<HackProgressEvent>(
                "Hacking.Progressed", EventSide.Host, "A hack in progress (once a second).", ProgressHook);

            /// <summary>
            /// A hack ended without a capture: the cable snapped, the launcher or a craft was destroyed, or a side changed. Not
            /// raised when the game changes mode (hacks are dropped; they aren't saved either). Host.
            /// </summary>
            public static EventChannel<HackBrokenEvent> Broken { get; } = new EventChannel<HackBrokenEvent>(
                "Hacking.Broken", EventSide.Host, "A hack ended without a capture.", ProgressHook);

            /// <summary>
            /// A hack reached 100% and the craft is about to be captured. Change <see cref="HackCapturingEvent.MaterialKept"/>, or
            /// cancel to end the hack with the craft staying as it is. <see cref="Constructs.TeamChanging"/> follows. Host.
            /// </summary>
            public static EventChannel<HackCapturingEvent> Capturing { get; } = new EventChannel<HackCapturingEvent>(
                "Hacking.Capturing", EventSide.Host, "A hacked craft is about to be captured.", CaptureHook);

            /// <summary>A craft was captured by hacking. Host.</summary>
            public static EventChannel<HackCapturedEvent> Captured { get; } = new EventChannel<HackCapturedEvent>(
                "Hacking.Captured", EventSide.Host, "A craft was captured by hacking.", CaptureHook);

            /// <summary>True while the game runs a capture that handlers have already agreed to.</summary>
            internal static bool IsCapturing { get; private set; }

            private static bool NewLink_Prefix(Block launchPad, MissileNode missileNode, IMainConstructBlock victim, ref bool __result)
            {
                if (Net.IsClient || victim == null || missileNode?.MainConstruct == null || !Latching.HasSubscribers) return true;
                var e = new HackLatchingEvent(missileNode.MainConstruct as MainConstruct, victim as MainConstruct, launchPad);
                Latching.Raise(e);
                if (!e.IsCancelled) return true;
                __result = false; // the game then lets go of the cable itself
                return false;
            }

            private static void NewLink_Postfix(Block launchPad, MissileNode missileNode, IMainConstructBlock victim, bool __result)
            {
                if (!__result || Net.IsClient || !Latched.HasSubscribers) return;
                Latched.Raise(new HackLatchedEvent(missileNode.MainConstruct as MainConstruct, victim as MainConstruct, launchPad));
            }

            private static void DropBrokenLinks_Prefix(HackingCaptureManager __instance)
            {
                if (Net.IsClient || (!Progressed.HasSubscribers && !Broken.HasSubscribers)) return;
                var links = _links(__instance);
                if (links == null || links.Count == 0) return;
                foreach (var link in links.ToArray()) // handlers may start or end hacks
                {
                    if (link == null) continue;
                    var reason = WhyBroken(link); // before StillValid, which lets go of the cable
                    if (link.StillValid())
                    {
                        if (Progressed.HasSubscribers) Progressed.Raise(new HackProgressEvent(link));
                    }
                    else if (Broken.HasSubscribers)
                    {
                        Broken.Raise(new HackBrokenEvent(link, reason));
                    }
                }
            }

            // The same tests as HackLink.StillValid, in its order.
            private static HackBreakReason WhyBroken(HackLink link)
            {
                if (link.LaunchPad == null || !link.LaunchPad.IsAlive || link.MissileNode == null || !link.MissileNode.IsAlive || link.MissileNode.IsDeleted)
                    return HackBreakReason.LauncherLost;
                if (Gone(link.Attacker)) return HackBreakReason.AttackerGone;
                if (Gone(link.Victim)) return HackBreakReason.TargetGone;
                if (link.Attacker.GetTeam() == link.Victim.GetTeam() || link.AttackerTeam != link.Attacker.GetTeam()) return HackBreakReason.SideChanged;
                return HackBreakReason.CableBroken;
            }

            private static bool Gone(IMainConstructBlock c)
                => c == null || c.Destroyed || c.State == enumConstructableState.scrapping || (c.GetForce()?.Deleted ?? true);

            private struct CaptureState
            {
                public bool Active;
                public bool SetMaterial;
                public Force Force;
                public ObjectId OldTeam;
                public double Material;
            }

            private static bool Capture_Prefix(HackLink link, out CaptureState __state)
            {
                __state = default;
                var victim = link?.Victim;
                if (Net.IsClient || victim == null || victim.Destroyed) return true;
                var force = victim.GetForce();
                if (force == null || force.Deleted) return true;

                const float gameKept = 1f - HackingCaptureCalcs.SpoilsFraction;
                float kept = gameKept;
                bool go = true;
                if (Capturing.HasSubscribers)
                {
                    var e = new HackCapturingEvent(link, force, kept);
                    Capturing.Raise(e);
                    go = !e.IsCancelled;
                    if (!float.IsNaN(e.MaterialKept)) kept = Math.Max(0f, Math.Min(1f, e.MaterialKept));
                }
                // Asked here, not from ChangeForceTeam: the game takes the materials even when the team change is refused.
                if (go && link.AttackerTeam != force.FactionId) go = Constructs.RaiseTeamChanging(force, link.AttackerTeam, false, true);
                if (!go)
                {
                    if (link.Cable != null) link.Cable.Valid = false;
                    // Must be cleared: while a craft counts as hacked, the game's clean-up rules ignore it.
                    victim.OwnerRestricted?.SetHackedState(HackSummary.None);
                    return false;
                }
                IsCapturing = true;
                __state = new CaptureState
                {
                    Active = true,
                    SetMaterial = kept != gameKept,
                    Force = force,
                    OldTeam = force.FactionId,
                    Material = (force.Data?.Material?.Quantity ?? 0d) * kept
                };
                return true;
            }

            private static void Capture_Postfix(HackLink link, CaptureState __state)
            {
                if (!__state.Active) return;
                var force = __state.Force;
                if (__state.SetMaterial && force.Data?.Material != null) force.Data.Material.Quantity = __state.Material;
                if (Captured.HasSubscribers && force.FactionId == link.AttackerTeam) Captured.Raise(new HackCapturedEvent(link, force, __state.OldTeam));
            }

            private static void Capture_Finalizer() => IsCapturing = false;
        }
    }

    /// <summary>Why a hack ended without a capture.</summary>
    public enum HackBreakReason
    {
        /// <summary>The cable snapped (too long) or lost its grip.</summary>
        CableBroken,
        /// <summary>The launch pad or its missile controller was destroyed.</summary>
        LauncherLost,
        /// <summary>The hacking craft was destroyed, scrapped or left play.</summary>
        AttackerGone,
        /// <summary>The target was destroyed, scrapped or left play.</summary>
        TargetGone,
        /// <summary>One of the two changed sides.</summary>
        SideChanged
    }

    /// <summary>Common properties of the hacking events.</summary>
    public abstract class HackEventBase : GameEvent
    {
        internal HackEventBase(MainConstruct attacker, MainConstruct target, Block launchPad)
        {
            Attacker = attacker;
            Target = target;
            LaunchPad = launchPad;
        }

        /// <summary>The craft whose missile carries the cable. Game object.</summary>
        public MainConstruct Attacker { get; }

        /// <summary>The craft being hacked. Game object.</summary>
        public MainConstruct Target { get; }

        /// <summary>The launch pad that fired the cable. Game object.</summary>
        public Block LaunchPad { get; }

        public string AttackerName => EventHelpers.SafeName(Attacker);

        public string TargetName => EventHelpers.SafeName(Target);
    }

    /// <summary>A hacking cable is about to latch on. Cancellable.</summary>
    public sealed class HackLatchingEvent : CancellableEvent
    {
        internal HackLatchingEvent(MainConstruct attacker, MainConstruct target, Block launchPad)
        {
            Attacker = attacker;
            Target = target;
            LaunchPad = launchPad;
        }

        /// <summary>The craft whose missile carries the cable. Game object.</summary>
        public MainConstruct Attacker { get; }

        /// <summary>The craft it hit. Game object.</summary>
        public MainConstruct Target { get; }

        /// <summary>The launch pad that fired the cable. Game object.</summary>
        public Block LaunchPad { get; }

        public string AttackerName => EventHelpers.SafeName(Attacker);

        public string TargetName => EventHelpers.SafeName(Target);
    }

    /// <summary>A hacking cable latched on.</summary>
    public sealed class HackLatchedEvent : HackEventBase
    {
        internal HackLatchedEvent(MainConstruct attacker, MainConstruct target, Block launchPad) : base(attacker, target, launchPad)
        {
        }
    }

    /// <summary>A hack in progress.</summary>
    public sealed class HackProgressEvent : HackEventBase
    {
        internal HackProgressEvent(HackLink link) : base(link.Attacker as MainConstruct, link.Victim as MainConstruct, link.LaunchPad)
        {
            Progress = link.Progress;
            AttackStrength = link.LastAttack;
            DefenceStrength = link.LastDefence;
            TargetHealth = link.LastHealth;
            TargetTooHealthy = link.Held == HackHold.TargetTooHealthy;
            TooClose = link.Held == HackHold.TooClose;
            IsHeld = link.Held != HackHold.None;
            SecondsLeft = HackingCaptureCalcs.SecondsToCapture(link.Progress, link.LastAttack, link.LastDefence, link.LastHealth);
        }

        /// <summary>0 to 1; the craft is captured at 1.</summary>
        public float Progress { get; }

        /// <summary>Seconds until capture at the current strengths, if nothing holds the hack up.</summary>
        public float SecondsLeft { get; }

        /// <summary>The attacker's hacking processing power.</summary>
        public float AttackStrength { get; }

        /// <summary>The target's hacking defence processing power.</summary>
        public float DefenceStrength { get; }

        /// <summary>Fraction of the target's blocks alive (0 to 1).</summary>
        public float TargetHealth { get; }

        /// <summary>True while the hack makes no progress.</summary>
        public bool IsHeld { get; }

        /// <summary>Held because the target is in too good a shape (above 80% in the game).</summary>
        public bool TargetTooHealthy { get; }

        /// <summary>Held because the two craft are too close together (under 50 m in the game).</summary>
        public bool TooClose { get; }
    }

    /// <summary>A hack ended without a capture.</summary>
    public sealed class HackBrokenEvent : HackEventBase
    {
        internal HackBrokenEvent(HackLink link, HackBreakReason reason) : base(link.Attacker as MainConstruct, link.Victim as MainConstruct, link.LaunchPad)
        {
            Reason = reason;
            Progress = link.Progress;
        }

        public HackBreakReason Reason { get; }

        /// <summary>How far it got, 0 to 1.</summary>
        public float Progress { get; }
    }

    /// <summary>A hack reached 100%. Cancellable.</summary>
    public sealed class HackCapturingEvent : CancellableEvent
    {
        internal HackCapturingEvent(HackLink link, Force force, float kept)
        {
            Attacker = link.Attacker as MainConstruct;
            Target = link.Victim as MainConstruct;
            Force = force;
            NewTeam = link.AttackerTeam;
            OldTeam = force.FactionId;
            MaterialKept = kept;
        }

        /// <summary>The craft whose missile carries the cable. Game object.</summary>
        public MainConstruct Attacker { get; }

        /// <summary>The craft about to be captured. Game object.</summary>
        public MainConstruct Target { get; }

        public string AttackerName => EventHelpers.SafeName(Attacker);

        public string TargetName => EventHelpers.SafeName(Target);

        /// <summary>The target's force. Game object.</summary>
        public Force Force { get; }

        public ObjectId OldTeam { get; }

        public ObjectId NewTeam { get; }

        /// <summary>The share of its materials the craft still has after the capture, 0 to 1 (0.5 in the game). You can change it.</summary>
        public float MaterialKept { get; set; }
    }

    /// <summary>A craft was captured by hacking.</summary>
    public sealed class HackCapturedEvent : HackEventBase
    {
        internal HackCapturedEvent(HackLink link, Force force, ObjectId oldTeam) : base(link.Attacker as MainConstruct, link.Victim as MainConstruct, link.LaunchPad)
        {
            Force = force;
            OldTeam = oldTeam;
            NewTeam = force.FactionId;
        }

        /// <summary>The captured force. Game object.</summary>
        public Force Force { get; }

        public ObjectId OldTeam { get; }

        public ObjectId NewTeam { get; }
    }
}
