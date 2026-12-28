using System;
using System.Collections.Generic;
using BrilliantSkies.Ftd.Constructs.Hacking;
using FtdModApi.Patching;

namespace FtdModApi
{
    /// <summary>
    /// The rules of hacking cables. The game's own numbers are fixed in its code, so tunables can't reach them. For what happens
    /// during a hack, see <see cref="Events.Hacking"/>. Feature id: <see cref="Features.HackingRules"/>.
    /// </summary>
    public static class HackingApi
    {
        /// <summary>
        /// How strong a craft is at hacking, or at defending against it: the processing power its AI mainframes commit to it.
        /// Asked once a second for both craft of every hack. Main thread. Host.
        /// </summary>
        /// <example>
        /// <code>
        /// HackingApi.Strength.Add("MyMod", ctx => { if (!ctx.IsAttack) ctx.Strength += 20f; }); // everyone is harder to hack
        /// </code>
        /// </example>
        public static ModifierPipeline<HackStrengthContext> Strength { get; } =
            new ModifierPipeline<HackStrengthContext>(Features.HackingRules + ".Strength");

        /// <summary>
        /// How long a whole capture takes, in seconds. The game also asks this for tooltips, on every machine, so a modifier must
        /// give the same answer for the same input: change the number, keep no state. Use <see cref="Strength"/> for rules about
        /// one craft.
        /// </summary>
        public static ModifierPipeline<HackTimeContext> CaptureTime { get; } =
            new ModifierPipeline<HackTimeContext>(Features.HackingRules + ".CaptureTime");

        /// <summary>
        /// When a hack is held up and makes no progress. The game holds it while the target is above 80% health
        /// (<see cref="HackLimitsContext.MaxHealth"/> 0.8) or the two craft are closer than 50 m (<see cref="HackLimitsContext.MinRange"/>).
        /// Asked twice a second for each hack. Main thread. Host. The game's texts (cable tooltip, launcher info) still say 80% and
        /// 50 m; <see cref="Events.Hacking.Progressed"/> reports what was decided.
        /// </summary>
        /// <example>
        /// <code>
        /// HackingApi.Limits.Add("MyMod", ctx => { if (IsBoss(ctx.Target)) ctx.MaxHealth = 0.25f; }); // a boss must be beaten down first
        /// </code>
        /// </example>
        public static ModifierPipeline<HackLimitsContext> Limits { get; } =
            new ModifierPipeline<HackLimitsContext>(Features.HackingRules + ".Limits");

        /// <summary>True while the craft is being hacked. Works on every machine.</summary>
        public static bool IsBeingHacked(MainConstruct craft)
        {
            try
            {
                return craft != null && !craft.Destroyed && craft.OwnerRestricted.HackedState.BeingHacked;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>How far the hack on a craft is, 0 to 1 (0 when it isn't being hacked). Works on every machine.</summary>
        public static float ProgressOf(MainConstruct craft)
            => IsBeingHacked(craft) ? craft.OwnerRestricted.HackedState.Progress01 : 0f;

        internal static IEnumerable<PatchSpec> Specs()
        {
            yield return new PatchSpec
            {
                Id = "HackingCaptureManager.SumOverMainframes: hacking strength",
                FeatureId = Features.HackingRules,
                Target = () => EventHelpers.Declared(typeof(HackingCaptureManager), "SumOverMainframes"),
                Postfix = PatchSpec.Hook(typeof(HackingApi), nameof(SumOverMainframes_Postfix))
            };
            yield return new PatchSpec
            {
                // Once a second on the host: sums both sides, then asks WhyHeld (directly and through AdvanceProgress).
                Id = "HackingCaptureManager.AdvanceLinks: which hack the limits are for",
                FeatureId = Features.HackingRules,
                Required = false, // without it the limits still work, with no craft to look at
                Target = () => EventHelpers.Declared(typeof(HackingCaptureManager), "AdvanceLinks"),
                Prefix = PatchSpec.Hook(typeof(HackingApi), nameof(AdvanceLinks_Prefix)),
                Finalizer = PatchSpec.Hook(typeof(HackingApi), nameof(AdvanceLinks_Finalizer))
            };
            yield return new PatchSpec
            {
                Id = "HackingCaptureCalcs.WhyHeld: hacking limits",
                FeatureId = Features.HackingRules,
                Required = false,
                Target = () => EventHelpers.Declared(typeof(HackingCaptureCalcs), nameof(HackingCaptureCalcs.WhyHeld)),
                Postfix = PatchSpec.Hook(typeof(HackingApi), nameof(WhyHeld_Postfix))
            };
            yield return new PatchSpec
            {
                Id = "HackingCaptureCalcs.CaptureTimeSeconds: capture time",
                FeatureId = Features.HackingRules,
                Target = () => EventHelpers.Declared(typeof(HackingCaptureCalcs), nameof(HackingCaptureCalcs.CaptureTimeSeconds)),
                Postfix = PatchSpec.Hook(typeof(HackingApi), nameof(CaptureTimeSeconds_Postfix))
            };
        }

        // The hack being worked out right now (main thread only). The game sums the attacker, then the target, then asks WhyHeld.
        private static bool _advancing;
        private static IMainConstructBlock _attacker, _target;

        private static void AdvanceLinks_Prefix()
        {
            _advancing = true;
            _attacker = _target = null;
        }

        private static void AdvanceLinks_Finalizer()
        {
            _advancing = false;
            _attacker = _target = null;
        }

        private static void SumOverMainframes_Postfix(IMainConstructBlock construct, bool control, ref float __result)
        {
            if (_advancing)
            {
                if (control)
                {
                    _attacker = construct;
                    _target = null;
                }
                else
                {
                    _target = construct;
                }
            }
            if (Strength.IsEmpty || construct == null) return;
            var ctx = new HackStrengthContext(construct as MainConstruct, control, __result);
            Strength.Run(ctx);
            if (!float.IsNaN(ctx.Strength) && !float.IsInfinity(ctx.Strength)) __result = Math.Max(0f, ctx.Strength);
        }

        private static void WhyHeld_Postfix(float healthFraction, float rangeMetres, ref HackHold __result)
        {
            if (Limits.IsEmpty) return;
            // The same clean-up of bad numbers as the game.
            float health = float.IsNaN(healthFraction) || float.IsInfinity(healthFraction) ? 1f : healthFraction;
            float range = float.IsNaN(rangeMetres) || float.IsInfinity(rangeMetres) ? 0f : rangeMetres;
            bool known = _advancing && _attacker != null && _target != null;
            var ctx = new HackLimitsContext(known ? _attacker as MainConstruct : null, known ? _target as MainConstruct : null, health, range);
            Limits.Run(ctx);
            if (ctx.MaxHealth == HackLimitsContext.GameMaxHealth && ctx.MinRange == HackLimitsContext.GameMinRange) return;
            float maxHealth = float.IsNaN(ctx.MaxHealth) ? HackLimitsContext.GameMaxHealth : ctx.MaxHealth;
            float minRange = float.IsNaN(ctx.MinRange) ? HackLimitsContext.GameMinRange : ctx.MinRange;
            __result = health > maxHealth ? HackHold.TargetTooHealthy : range < minRange ? HackHold.TooClose : HackHold.None;
        }

        private static void CaptureTimeSeconds_Postfix(float effectiveAttack, float effectiveDefence, float healthFraction, ref float __result)
        {
            if (CaptureTime.IsEmpty) return;
            var ctx = new HackTimeContext(effectiveAttack, effectiveDefence, healthFraction, __result);
            CaptureTime.Run(ctx);
            if (!float.IsNaN(ctx.Seconds) && !float.IsInfinity(ctx.Seconds)) __result = Math.Max(0.1f, ctx.Seconds); // the game divides by it
        }
    }

    /// <summary>One craft's hacking strength. Change <see cref="Strength"/>.</summary>
    public sealed class HackStrengthContext
    {
        internal HackStrengthContext(MainConstruct craft, bool attack, float strength)
        {
            Craft = craft;
            IsAttack = attack;
            Strength = strength;
            OriginalStrength = strength;
        }

        /// <summary>The craft. Game object.</summary>
        public MainConstruct Craft { get; }

        /// <summary>True for the craft doing the hacking, false for the one defending.</summary>
        public bool IsAttack { get; }

        /// <summary>Processing power. In the game's formula each point takes 10 s off (attack) or adds 20 s (defence).</summary>
        public float Strength { get; set; }

        public float OriginalStrength { get; }
    }

    /// <summary>When a hack is held up. Change <see cref="MaxHealth"/> and <see cref="MinRange"/>.</summary>
    public sealed class HackLimitsContext
    {
        internal const float GameMaxHealth = HackingCaptureCalcs.MaxHealthToHack;
        internal const float GameMinRange = HackingCaptureCalcs.MinRangeMetres;

        internal HackLimitsContext(MainConstruct attacker, MainConstruct target, float health, float range)
        {
            Attacker = attacker;
            Target = target;
            TargetHealth = health;
            Range = range;
        }

        /// <summary>The craft doing the hacking. Game object. Null if the game asks outside a hack's update (it doesn't in 4.4.4).</summary>
        public MainConstruct Attacker { get; }

        /// <summary>The craft being hacked. Game object. Null if the game asks outside a hack's update (it doesn't in 4.4.4).</summary>
        public MainConstruct Target { get; }

        /// <summary>Fraction of the target's blocks alive (0 to 1).</summary>
        public float TargetHealth { get; }

        /// <summary>How long the cable is now, in metres.</summary>
        public float Range { get; }

        /// <summary>The hack is held while the target's health is above this (game: 0.8). 1 or more never holds it for health.</summary>
        public float MaxHealth { get; set; } = GameMaxHealth;

        /// <summary>The hack is held while the cable is shorter than this, in metres (game: 50). 0 never holds it for range.</summary>
        public float MinRange { get; set; } = GameMinRange;
    }

    /// <summary>The length of a capture. Change <see cref="Seconds"/>.</summary>
    public sealed class HackTimeContext
    {
        internal HackTimeContext(float attack, float defence, float health, float seconds)
        {
            AttackStrength = attack;
            DefenceStrength = defence;
            TargetHealth = health;
            Seconds = seconds;
            OriginalSeconds = seconds;
        }

        public float AttackStrength { get; }

        public float DefenceStrength { get; }

        /// <summary>Fraction of the target's blocks alive (0 to 1).</summary>
        public float TargetHealth { get; }

        /// <summary>Seconds from 0% to 100%.</summary>
        public float Seconds { get; set; }

        public float OriginalSeconds { get; }
    }
}
