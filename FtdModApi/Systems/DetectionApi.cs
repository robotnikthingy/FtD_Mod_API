using System;
using System.Collections.Generic;
using FtdModApi.Patching;
using UnityEngine;

namespace FtdModApi
{
    /// <summary>The ways a craft can be noticed.</summary>
    public enum SignatureKind
    {
        /// <summary>Noise, as an Acoustic Sensor hears it (from any side, above and below water).</summary>
        Acoustic,
        /// <summary>Noise and pings, as passive sonar hears them.</summary>
        PassiveSonar,
        ActiveSonar,
        /// <summary>Radar cross-section, with decoys and chaff.</summary>
        Radar,
        /// <summary>Radar emissions, as passive radar picks them up.</summary>
        PassiveRadar,
        /// <summary>Heat.</summary>
        Infrared,
        Visual,
        /// <summary>Wireless traffic, as a wireless snooper picks it up.</summary>
        WirelessSnooping
    }

    /// <summary>How far away craft can be noticed. Feature id: <see cref="Features.DetectionSignatures"/>.</summary>
    public static class DetectionApi
    {
        /// <summary>
        /// The range at which one craft can be noticed by one kind of sensor. Change <see cref="SignatureContext.Range"/>. Runs on
        /// the detection thread (and for the detection view in build mode), a few times a second per sensor and target: keep
        /// modifiers fast and thread-safe, and don't touch Unity objects.
        /// </summary>
        /// <example>
        /// <code>
        /// DetectionApi.SignatureRange.Add("MyMod", ctx => { if (ctx.Kind == SignatureKind.Acoustic) ctx.Range *= 0.8f; });
        /// </code>
        /// </example>
        public static ModifierPipeline<SignatureContext> SignatureRange { get; } =
            new ModifierPipeline<SignatureContext>(Features.DetectionSignatures);

        internal static IEnumerable<PatchSpec> Specs()
        {
            yield return Spec(nameof(MainConstruct.AssessAcousticRange), nameof(Acoustic_Postfix));
            yield return Spec(nameof(MainConstruct.AssessPassiveSonarRange), nameof(PassiveSonar_Postfix));
            yield return Spec(nameof(MainConstruct.AssessActiveSonarRange), nameof(ActiveSonar_Postfix));
            yield return Spec(nameof(MainConstruct.AssessActiveRadarRange), nameof(Radar_Postfix));
            yield return Spec(nameof(MainConstruct.AssessPassiveRadarRange), nameof(PassiveRadar_Postfix));
            yield return Spec(nameof(MainConstruct.AssessIrBandRange), nameof(Infrared_Postfix));
            yield return Spec(nameof(MainConstruct.AssessVisibleBandRange), nameof(Visual_Postfix));
            yield return Spec(nameof(MainConstruct.AssessWirelessSnoopingRange), nameof(Snooping_Postfix));
        }

        private static PatchSpec Spec(string method, string postfix) => new PatchSpec
        {
            Id = $"MainConstruct.{method}: signature modifiers",
            FeatureId = Features.DetectionSignatures,
            Required = false, // losing one kind only degrades the feature
            Target = () => EventHelpers.Declared(typeof(MainConstruct), method),
            Postfix = PatchSpec.Hook(typeof(DetectionApi), postfix)
        };

        private static void Acoustic_Postfix(MainConstruct __instance, ref float __result)
            => Apply(__instance, SignatureKind.Acoustic, Vector3.zero, ref __result);

        private static void PassiveSonar_Postfix(MainConstruct __instance, Vector3 pointingVector, ref float __result)
            => Apply(__instance, SignatureKind.PassiveSonar, pointingVector, ref __result);

        private static void ActiveSonar_Postfix(MainConstruct __instance, Vector3 pointingVector, ref float __result)
            => Apply(__instance, SignatureKind.ActiveSonar, pointingVector, ref __result);

        private static void Radar_Postfix(MainConstruct __instance, Vector3 pointingVector, ref float __result)
            => Apply(__instance, SignatureKind.Radar, pointingVector, ref __result);

        private static void PassiveRadar_Postfix(MainConstruct __instance, Vector3 pointingVector, ref float __result)
            => Apply(__instance, SignatureKind.PassiveRadar, pointingVector, ref __result);

        private static void Infrared_Postfix(MainConstruct __instance, Vector3 pointingVector, ref float __result)
            => Apply(__instance, SignatureKind.Infrared, pointingVector, ref __result);

        private static void Visual_Postfix(MainConstruct __instance, Vector3 pointingVector, ref float __result)
            => Apply(__instance, SignatureKind.Visual, pointingVector, ref __result);

        private static void Snooping_Postfix(MainConstruct __instance, Vector3 pointingVector, ref float __result)
            => Apply(__instance, SignatureKind.WirelessSnooping, pointingVector, ref __result);

        private static void Apply(MainConstruct craft, SignatureKind kind, Vector3 direction, ref float range)
        {
            var pipeline = SignatureRange;
            if (pipeline.IsEmpty || craft is null) return;
            // The game adds and subtracts each block's share, so rounding can leave its total a hair below zero (seen: active sonar).
            var ctx = SignatureContext.Rent(craft, kind, direction, Math.Max(0f, range));
            try
            {
                pipeline.Run(ctx);
                if (!float.IsNaN(ctx.Range) && !float.IsInfinity(ctx.Range)) range = Math.Max(0f, ctx.Range);
            }
            finally
            {
                ctx.Release();
            }
        }
    }

    /// <summary>One craft's signature. Reused: don't keep it.</summary>
    public sealed class SignatureContext
    {
        [ThreadStatic] private static SignatureContext _cached;

        private bool _inUse;

        private SignatureContext()
        {
        }

        internal static SignatureContext Rent(MainConstruct craft, SignatureKind kind, Vector3 direction, float range)
        {
            var c = _cached != null && !_cached._inUse ? _cached : (_cached == null ? (_cached = new SignatureContext()) : new SignatureContext());
            c._inUse = true;
            c.Craft = craft;
            c.Kind = kind;
            c.Direction = direction;
            c.Range = range;
            c.OriginalRange = range;
            return c;
        }

        internal void Release()
        {
            _inUse = false;
            Craft = null;
        }

        /// <summary>The craft that may be noticed. Game object.</summary>
        public MainConstruct Craft { get; private set; }

        public SignatureKind Kind { get; private set; }

        /// <summary>The direction the sensor points (world). Zero for <see cref="SignatureKind.Acoustic"/>, which hears all round.</summary>
        public Vector3 Direction { get; private set; }

        /// <summary>The range in metres the game uses for its detection chance: more is easier to notice.</summary>
        public float Range { get; set; }

        public float OriginalRange { get; private set; }
    }
}
