using System;
using System.Collections.Generic;
using FtdModApi.Patching;

namespace FtdModApi
{
    /// <summary>
    /// Walker rules mods can change. For feet and balance, see <see cref="Events.Walkers"/>. Feature id:
    /// <see cref="Features.WalkerPower"/>.
    /// </summary>
    public static class WalkerApi
    {
        /// <summary>
        /// The power a walker's legs draw to hold the craft up while it walks, for the whole craft. The game shares it out between
        /// the legs with a foot down, and slows the walk when the craft can't supply it. The game's figure is half the craft's
        /// mass. Asked for each leg in every power step, on a worker thread and on every machine: keep a modifier fast and
        /// thread-safe, give the same answer for every leg of one craft, and the same answer on every machine. The gait driver's
        /// window still shows the game's figure. Nothing is saved.
        /// </summary>
        /// <example>
        /// <code>
        /// WalkerApi.SupportPower.Add("MyMod", ctx => ctx.Power *= 0.5f); // walkers cost half as much to keep upright
        /// </code>
        /// </example>
        public static ModifierPipeline<WalkerPowerContext> SupportPower { get; } =
            new ModifierPipeline<WalkerPowerContext>(Features.WalkerPower);

        internal static IEnumerable<PatchSpec> Specs()
        {
            yield return new PatchSpec
            {
                // What each leg asks the power system for.
                Id = "Spinners.SupportPowerNow: walker support power",
                FeatureId = Features.WalkerPower,
                Target = () => EventHelpers.Declared(typeof(Spinners), "get_" + nameof(Spinners.SupportPowerNow)),
                Postfix = PatchSpec.Hook(typeof(WalkerApi), nameof(SupportPowerNow_Postfix))
            };
            yield return new PatchSpec
            {
                // The figure in the joint's tooltip.
                Id = "Spinners.SupportPowerWhileWalking: walker support power (tooltip)",
                FeatureId = Features.WalkerPower,
                Required = false,
                Target = () => EventHelpers.Declared(typeof(Spinners), "get_" + nameof(Spinners.SupportPowerWhileWalking)),
                Postfix = PatchSpec.Hook(typeof(WalkerApi), nameof(SupportPowerWhileWalking_Postfix))
            };
        }

        // Game: SupportPower(craft mass, 1) * this leg's share. Most joints aren't the top of a leg with a foot down: they give 0.
        private static void SupportPowerNow_Postfix(Spinners __instance, ref float __result)
        {
            if (!(__result > 0f) || SupportPower.IsEmpty || __instance is null) return;
            float share = __instance.ShareOfTheVehicleHeldUp;
            if (!(share > 0f)) return;
            if (TryRun(__instance, __result / share, out float power)) __result = power * share;
        }

        private static void SupportPowerWhileWalking_Postfix(Spinners __instance, ref float __result)
        {
            if (!(__result > 0f) || SupportPower.IsEmpty || __instance is null) return;
            if (TryRun(__instance, __result, out float power)) __result = power;
        }

        private static bool TryRun(Spinners joint, float power, out float result)
        {
            var ctx = new WalkerPowerContext(joint, power);
            SupportPower.Run(ctx);
            result = ctx.Power;
            // Unchanged: keep the game's exact number (dividing by the share and multiplying back can be off by a hair).
            if (result == ctx.OriginalPower || float.IsNaN(result) || float.IsInfinity(result)) return false;
            result = Math.Max(0f, result);
            return true;
        }
    }

    /// <summary>The power a walker needs to hold itself up. Change <see cref="Power"/>.</summary>
    public sealed class WalkerPowerContext
    {
        internal WalkerPowerContext(Spinners joint, float power)
        {
            Joint = joint;
            Power = power;
            OriginalPower = power;
        }

        /// <summary>The joint at the top of the leg that asks (a spin block or ball joint). Game object: read only.</summary>
        public Spinners Joint { get; }

        /// <summary>The walking craft. Game object: read only.</summary>
        public MainConstruct Craft => Joint?.MainConstruct as MainConstruct;

        /// <summary>Power for the whole craft, before it is shared between the legs (0 or more).</summary>
        public float Power { get; set; }

        public float OriginalPower { get; }
    }
}
