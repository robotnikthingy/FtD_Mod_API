using System;
using System.Collections.Generic;
using BrilliantSkies.Blocks.Ai.WeaponControl.Ciws;
using BrilliantSkies.Ftd.Missiles.Blueprints;
using FtdModApi.Patching;
using GameMissile = BrilliantSkies.Ftd.Missiles.Missile;

namespace FtdModApi
{
    /// <summary>
    /// Missile countermeasures mods can change: jamming of missiles' guidance links, and how strongly decoys pull missiles. For
    /// launches, reloads and detonations, see <see cref="Events.Missiles"/>. Feature ids: <see cref="Features.MissileJamming"/>,
    /// <see cref="Features.MissileDecoys"/>.
    /// </summary>
    public static class MissileApi
    {
        /// <summary>
        /// Interference a jammer puts on one missile's wireless link (remote guidance, Lua receiver or breadboard receiver). Asked
        /// 20 times a second for each missile in a Directional ECM Jammer's beam, and for each enemy missile near a Sensor scrambler.
        /// Set <see cref="MissileJammingContext.Strength"/> to 0 to leave the missile alone. Runs on every machine, possibly on a
        /// worker thread: keep a modifier fast and thread-safe, and give the same answer on every machine. Nothing is saved.
        /// </summary>
        /// <example>
        /// <code>
        /// MissileApi.Jamming.Add("MyMod", ctx => { if (ctx.IsDirectional) ctx.Strength *= 1.5f; }); // stronger directional jammers
        /// </code>
        /// </example>
        public static ModifierPipeline<MissileJammingContext> Jamming { get; } =
            new ModifierPipeline<MissileJammingContext>(Features.MissileJamming);

        /// <summary>
        /// How strongly decoys and flares pull one missile, worked out once when it is launched (the game rolls a number between
        /// the seeker's lowest and highest, times its signal processor's factor). A decoy's signal is multiplied by it, so 0 makes
        /// the missile ignore decoys. Not asked for missiles with a Lua receiver: the game also scales their Lua aim error (and so
        /// any jamming) by this number. Main thread, on every machine.
        /// </summary>
        public static ModifierPipeline<MissileDecoyContext> DecoyPull { get; } =
            new ModifierPipeline<MissileDecoyContext>(Features.MissileDecoys);

        internal static IEnumerable<PatchSpec> Specs()
        {
            yield return new PatchSpec
            {
                Id = "MissileBlueprint.AddInterferenceToWirelessLinks: missile jamming",
                FeatureId = Features.MissileJamming,
                Target = () => EventHelpers.Declared(typeof(MissileBlueprint), nameof(MissileBlueprint.AddInterferenceToWirelessLinks)),
                Prefix = PatchSpec.Hook(typeof(MissileApi), nameof(AddInterference_Prefix))
            };
            // Optional: which block is jamming.
            yield return new PatchSpec
            {
                Id = "CiwsJammerBlock.JamMissilesInBeam: which jammer",
                FeatureId = Features.MissileJamming,
                Required = false,
                Target = () => EventHelpers.Declared(typeof(CiwsJammerBlock), "JamMissilesInBeam"),
                Prefix = PatchSpec.Hook(typeof(MissileApi), nameof(Jammer_Prefix)),
                Finalizer = PatchSpec.Hook(typeof(MissileApi), nameof(Jammer_Finalizer))
            };
            yield return new PatchSpec
            {
                Id = "AISensorScrambler.InterfereWithMissiles: which scrambler",
                FeatureId = Features.MissileJamming,
                Required = false,
                Target = () => EventHelpers.Declared(typeof(AISensorScrambler), nameof(AISensorScrambler.InterfereWithMissiles)),
                Prefix = PatchSpec.Hook(typeof(MissileApi), nameof(Scrambler_Prefix)),
                Finalizer = PatchSpec.Hook(typeof(MissileApi), nameof(Jammer_Finalizer))
            };
            yield return new PatchSpec
            {
                // Initiate sets Missile.DecoySusceptibility from MissileDetection.RollDecoySusceptibility, and nothing changes it later.
                Id = "Missile.Initiate: decoy pull",
                FeatureId = Features.MissileDecoys,
                Target = () => EventHelpers.Declared(typeof(GameMissile), nameof(GameMissile.Initiate)),
                Postfix = PatchSpec.Hook(typeof(MissileApi), nameof(Initiate_Postfix))
            };
        }

        [ThreadStatic] private static Block _jammer;
        [ThreadStatic] private static bool _directional;

        private static void Jammer_Prefix(CiwsJammerBlock __instance)
        {
            _jammer = __instance;
            _directional = true;
        }

        private static void Scrambler_Prefix(AISensorScrambler __instance)
        {
            _jammer = __instance;
            _directional = false;
        }

        private static void Jammer_Finalizer() => _jammer = null;

        private static bool AddInterference_Prefix(MissileBlueprint __instance, ref float strength, ref bool __result)
        {
            if (Jamming.IsEmpty || __instance == null) return true;
            var ctx = new MissileJammingContext(__instance, _jammer, _jammer != null && _directional, strength);
            Jamming.Run(ctx);
            if (float.IsNaN(ctx.Strength) || float.IsInfinity(ctx.Strength)) return true;
            if (ctx.Strength <= 0f)
            {
                __result = false; // nothing jammed: no sparks on the missile either
                return false;
            }
            strength = ctx.Strength;
            return true;
        }

        private static void Initiate_Postfix(GameMissile __instance)
        {
            if (DecoyPull.IsEmpty || __instance == null) return;
            // LuaBinding.SetLuaControlledMissileAimPoint multiplies the Lua aim error by the same field.
            if (__instance.Blueprint?.LuaReceiver != null) return;
            var ctx = new MissileDecoyContext(__instance, __instance.DecoySusceptibility);
            DecoyPull.Run(ctx);
            if (ctx.Pull == ctx.OriginalPull || float.IsNaN(ctx.Pull) || float.IsInfinity(ctx.Pull)) return;
            __instance.DecoySusceptibility = Math.Max(0f, ctx.Pull);
        }
    }

    /// <summary>Jamming on one missile. Change <see cref="Strength"/>.</summary>
    public sealed class MissileJammingContext
    {
        internal MissileJammingContext(MissileBlueprint blueprint, Block jammer, bool directional, float strength)
        {
            Blueprint = blueprint;
            Jammer = jammer;
            IsDirectional = directional;
            Strength = strength;
            OriginalStrength = strength;
        }

        /// <summary>The missile's parts. Game object: read only.</summary>
        public MissileBlueprint Blueprint { get; }

        /// <summary>The missile in flight, or null when the game asks about a design. Game object: read only.</summary>
        public GameMissile Missile => Blueprint?.Components != null && Blueprint.Components.Count > 0 ? Blueprint.Components[0]?.Missile : null;

        /// <summary>
        /// The block doing the jamming: a Directional ECM Jammer or a Sensor scrambler. Null when the game jams from somewhere else.
        /// </summary>
        public Block Jammer { get; }

        /// <summary>The craft of <see cref="Jammer"/>, or null.</summary>
        public MainConstruct JammerCraft => Jammer?.MainConstruct as MainConstruct;

        /// <summary>True for a Directional ECM Jammer's beam, false for a Sensor scrambler or when the jammer is unknown.</summary>
        public bool IsDirectional { get; }

        /// <summary>
        /// Interference added this tick. The missile's aim error grows with it: about (strength / 20000)^0.45 times
        /// Missile.BaseInterferenceError. A signal processor halves the effect and a cable link ignores it.
        /// </summary>
        public float Strength { get; set; }

        public float OriginalStrength { get; }
    }

    /// <summary>How strongly decoys pull one missile. Change <see cref="Pull"/>.</summary>
    public sealed class MissileDecoyContext
    {
        internal MissileDecoyContext(GameMissile missile, float pull)
        {
            Missile = missile;
            Pull = pull;
            OriginalPull = pull;
        }

        /// <summary>The missile just launched. Game object: read only.</summary>
        public GameMissile Missile { get; }

        public MissileBlueprint Blueprint => Missile?.Blueprint;

        /// <summary>What its seeker homes on (heat, radar, sonar, ...), or null when it has no seeker.</summary>
        public enumSignalType? Seeker => Blueprint?.Detection?.DetectionType;

        /// <summary>The craft that launched it, or null.</summary>
        public MainConstruct LaunchingCraft => Missile?.MissileNode?.MainConstruct as MainConstruct;

        /// <summary>Multiplies every decoy's signal for this missile (0 or more; the game's is usually around 1).</summary>
        public float Pull { get; set; }

        public float OriginalPull { get; }
    }
}
