using System;
using System.Collections.Generic;
using BrilliantSkies.Core.Id;
using BrilliantSkies.Ftd.Constructs.Modules.All.Collisions;
using BrilliantSkies.Ftd.DamageLogging;
using FtdModApi.Patching;

namespace FtdModApi
{
    /// <summary>
    /// Damage a piercing hit is about to shed into the blocks around its hole, instead of carrying it on (game 4.4.4: 10 to 20%
    /// per metre of armour). Change <see cref="Shed"/> to shed less. Reused: don't keep it.
    /// </summary>
    public sealed class PierceShedContext
    {
        [ThreadStatic] private static PierceShedContext _cached;

        private bool _inUse;

        private PierceShedContext()
        {
        }

        internal static PierceShedContext Rent(Block block, IDamageLogger attacker, float shed, float ringShare, float ap, bool laser)
        {
            var c = _cached != null && !_cached._inUse ? _cached : (_cached == null ? (_cached = new PierceShedContext()) : new PierceShedContext());
            c._inUse = true;
            c.Block = block;
            c.Attacker = attacker;
            c.Shed = shed;
            c.OriginalShed = shed;
            c.RingShieldShare = ringShare;
            c.ArmourPierce = ap;
            c.IsLaser = laser;
            return c;
        }

        internal void Release()
        {
            _inUse = false;
            Block = null;
            Attacker = null;
        }

        /// <summary>
        /// The damage the hit loses here. You can only lower it (0 = shed nothing): the shell must not lose more than it has. To
        /// shed more, raise the game's own rates, such as the tunable <c>AdvCannon.KineticThumpFractionPerMetre</c>.
        /// </summary>
        public float Shed { get; set; }

        /// <summary>The game's value.</summary>
        public float OriginalShed { get; private set; }

        /// <summary>The extra share per metre from ring shields around the block, 0 to 0.75. 0 when none protects it.</summary>
        public float RingShieldShare { get; private set; }

        /// <summary>The armour piercing of the hit, which the shed damage has too.</summary>
        public float ArmourPierce { get; private set; }

        /// <summary>True for pulsed lasers, false for shells and particle beams.</summary>
        public bool IsLaser { get; private set; }

        /// <summary>Who fired. May be null.</summary>
        public IDamageLogger Attacker { get; private set; }

        public ObjectId AttackerTeam => Attacker?.FactionId;

        /// <summary>The structural block that was pierced. Raw game block.</summary>
        public Block Block { get; private set; }

        public string BlockName => Block?.item?.ComponentId?.Name;

        public Guid BlockGuid => Block?.item?.ComponentId?.Guid ?? Guid.Empty;

        /// <summary>The craft it is on, or null.</summary>
        public MainConstruct TargetConstruct => Block?.MainConstruct as MainConstruct;
    }

    internal static class PierceShedPatch
    {
        internal static IEnumerable<PatchSpec> Specs()
        {
            yield return new PatchSpec
            {
                // The one way out for shells, pulsed lasers and particle beams.
                Id = "PierceThump.Shed: shed damage modifiers",
                FeatureId = Features.PierceShed,
                Target = () => EventHelpers.Declared(typeof(PierceThump), nameof(PierceThump.Shed)),
                Prefix = PatchSpec.Hook(typeof(PierceShedPatch), nameof(Shed_Prefix))
            };
        }

        private static void Shed_Prefix(IDamageLogger gunner, Block block, ref float thump, float ringShed, float armourPierce, bool asLaser)
        {
            var pipeline = DamageApi.PierceShed;
            if (pipeline.IsEmpty || block is null) return;
            var ctx = PierceShedContext.Rent(block, gunner, thump, ringShed, armourPierce, asLaser);
            try
            {
                pipeline.Run(ctx);
                // The caller takes the result off the shell's damage, so never more than the game's own figure.
                if (!float.IsNaN(ctx.Shed)) thump = Math.Max(0f, Math.Min(thump, ctx.Shed));
            }
            finally
            {
                ctx.Release();
            }
        }
    }
}
