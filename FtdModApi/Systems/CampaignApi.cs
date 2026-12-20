using System;
using System.Collections.Generic;
using BrilliantSkies.Core.Id;
using BrilliantSkies.Ftd.Modes.Campaign.SupplyLines;
using BrilliantSkies.Ftd.Planets.Instances;
using BrilliantSkies.Ftd.Planets.Instances.Resources;
using FtdModApi.Patching;

namespace FtdModApi
{
    /// <summary>Campaign rules mods can change. For what happens in a campaign, see <see cref="Events.Campaign"/>.</summary>
    public static class CampaignApi
    {
        /// <summary>
        /// How much each resource zone delivers (the game's "Supply lines" option: far from home delivers less). Change
        /// <see cref="SupplyLineContext.Factor"/>, 0 to 1. Asked once a second per zone, also when the option is off (the factor is
        /// then 1). Runs on a worker thread and on every machine, so a modifier must be thread-safe and give the same answer
        /// everywhere. Nothing is saved. Feature id: <see cref="Features.SupplyLines"/>.
        /// </summary>
        public static ModifierPipeline<SupplyLineContext> SupplyLine { get; } =
            new ModifierPipeline<SupplyLineContext>(Features.SupplyLines);

        internal static IEnumerable<PatchSpec> Specs()
        {
            yield return new PatchSpec
            {
                Id = "SupplyLineRule.Update: supply line modifiers",
                FeatureId = Features.SupplyLines,
                Target = () => EventHelpers.Declared(typeof(SupplyLineRule), nameof(SupplyLineRule.Update)),
                Postfix = PatchSpec.Hook(typeof(CampaignApi), nameof(Update_Postfix))
            };
        }

        private static void Update_Postfix(InstanceSpecification instance)
        {
            if (SupplyLine.IsEmpty || instance == null || !instance.Header.IsAnyCampaign) return;
            var zones = instance.ResourceZones.Zones;
            for (int i = 0; i < zones.Count; i++)
            {
                var zone = zones[i];
                var merged = zone?.MergedMaterial;
                if (merged == null) continue;
                var ctx = new SupplyLineContext(zone, merged.SupplyDistance, merged.SupplyFactor);
                SupplyLine.Run(ctx);
                if (!float.IsNaN(ctx.Factor)) merged.SupplyFactor = Math.Max(0f, Math.Min(1f, ctx.Factor));
            }
        }
    }

    /// <summary>One resource zone's supply line. Change <see cref="Factor"/>.</summary>
    public sealed class SupplyLineContext
    {
        internal SupplyLineContext(MapResourceZone zone, int distance, float factor)
        {
            Zone = zone;
            DistanceFromHome = distance;
            Factor = factor;
            OriginalFactor = factor;
        }

        /// <summary>The resource zone. Game object.</summary>
        public MapResourceZone Zone { get; }

        /// <summary>The faction that owns the zone's map square, or null.</summary>
        public ObjectId Owner
        {
            get
            {
                try
                {
                    return Zone.BoardSection?.FactionOwnedBy;
                }
                catch
                {
                    return null;
                }
            }
        }

        /// <summary>Map squares from the owner's home territory, or -1 when supply lines don't apply to the zone (option off, or an AI faction's).</summary>
        public int DistanceFromHome { get; }

        /// <summary>The share of its resources the zone delivers, 0 to 1.</summary>
        public float Factor { get; set; }

        public float OriginalFactor { get; }
    }
}
