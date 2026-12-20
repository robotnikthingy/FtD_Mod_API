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
                Id = "HackingCaptureCalcs.CaptureTimeSeconds: capture time",
                FeatureId = Features.HackingRules,
                Target = () => EventHelpers.Declared(typeof(HackingCaptureCalcs), nameof(HackingCaptureCalcs.CaptureTimeSeconds)),
                Postfix = PatchSpec.Hook(typeof(HackingApi), nameof(CaptureTimeSeconds_Postfix))
            };
        }

        private static void SumOverMainframes_Postfix(IMainConstructBlock construct, bool control, ref float __result)
        {
            if (Strength.IsEmpty || construct == null) return;
            var ctx = new HackStrengthContext(construct as MainConstruct, control, __result);
            Strength.Run(ctx);
            if (!float.IsNaN(ctx.Strength) && !float.IsInfinity(ctx.Strength)) __result = Math.Max(0f, ctx.Strength);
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
