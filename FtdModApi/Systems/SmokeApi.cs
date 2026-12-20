using System;
using System.Collections.Generic;
using BrilliantSkies.Core;
using BrilliantSkies.Core.Id;
using FtdModApi.Patching;
using UnityEngine;

namespace FtdModApi
{
    /// <summary>Smoke clouds: what they hide, and laying them from code. Feature id: <see cref="Features.SmokeObscuration"/>.</summary>
    public static class SmokeApi
    {
        /// <summary>
        /// How much smoke lies between two points, for lasers, LAMS, cameras and laser trackers alike. Change
        /// <see cref="SmokeContext.Smoke"/>: 0 is clear. Called very often and on several worker threads at once, so modifiers must
        /// be fast, thread-safe and keep no state.
        /// </summary>
        public static ModifierPipeline<SmokeContext> Obscuration { get; } =
            new ModifierPipeline<SmokeContext>(Features.SmokeObscuration);

        /// <summary>
        /// Lays a smoke cloud, as a smoke shell does: it thins over time, counts towards the 12 clouds a craft can have, and shows
        /// for every player. Any thread. Host only (does nothing on a client).
        /// </summary>
        /// <param name="position">World position. Nothing is laid below the water.</param>
        /// <param name="strength">Smoke strength; 2500 is as thick as smoke gets.</param>
        /// <param name="craft">The craft that lays it. Required: the game ties every cloud to one.</param>
        /// <param name="radius">Metres, 50 to 75.</param>
        /// <returns>False when nothing can be laid here.</returns>
        public static bool LayCloud(Vector3 position, float strength, MainConstruct craft, float radius = 50f)
        {
            if (Net.IsClient || craft is null || craft.Destroyed) return false;
            if (float.IsNaN(strength) || strength <= 0f || !ShellSmokeRules.MakesSmokeAt(position)) return false;
            ShellSmokeDeployer.Burst(position, strength, craft.GetTeam(), craft, Mathf.Clamp(radius, 50f, 75f));
            return true;
        }

        internal static IEnumerable<PatchSpec> Specs()
        {
            yield return new PatchSpec
            {
                Id = "LaserDamageHelper.TotalSmokeBetweenPoints: smoke modifiers",
                FeatureId = Features.SmokeObscuration,
                Target = () => EventHelpers.Declared(typeof(LaserDamageHelper), nameof(LaserDamageHelper.TotalSmokeBetweenPoints)),
                Postfix = PatchSpec.Hook(typeof(SmokeApi), nameof(TotalSmoke_Postfix))
            };
        }

        private static void TotalSmoke_Postfix(Vector3 A, Vector3 B, ObjectId TeamLookingThrough, SmokeSightType sight, ref float __result)
        {
            if (Obscuration.IsEmpty) return;
            var ctx = SmokeContext.Rent(A, B, TeamLookingThrough, sight == SmokeSightType.Laser, __result);
            try
            {
                Obscuration.Run(ctx);
                if (!float.IsNaN(ctx.Smoke) && !float.IsInfinity(ctx.Smoke)) __result = Math.Max(0f, ctx.Smoke);
            }
            finally
            {
                ctx.Release();
            }
        }
    }

    /// <summary>The smoke on one line of sight. Reused: don't keep it.</summary>
    public sealed class SmokeContext
    {
        [ThreadStatic] private static SmokeContext _cached;

        private bool _inUse;

        private SmokeContext()
        {
        }

        internal static SmokeContext Rent(Vector3 from, Vector3 to, ObjectId team, bool laser, float smoke)
        {
            var c = _cached != null && !_cached._inUse ? _cached : (_cached == null ? (_cached = new SmokeContext()) : new SmokeContext());
            c._inUse = true;
            c.From = from;
            c.To = to;
            c.Team = team;
            c.IsLaser = laser;
            c.Smoke = smoke;
            c.OriginalSmoke = smoke;
            return c;
        }

        internal void Release()
        {
            _inUse = false;
            Team = null;
        }

        /// <summary>Where the laser or sensor is.</summary>
        public Vector3 From { get; private set; }

        public Vector3 To { get; private set; }

        /// <summary>The team looking (or firing) through the smoke. May be null.</summary>
        public ObjectId Team { get; private set; }

        /// <summary>True for lasers and laser sensors, false for cameras.</summary>
        public bool IsLaser { get; private set; }

        /// <summary>Smoke strength in the way, 0 (clear) to 2500.</summary>
        public float Smoke { get; set; }

        public float OriginalSmoke { get; private set; }
    }
}
