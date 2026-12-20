using System;
using Assets.Scripts;
using BrilliantSkies.Core;
using BrilliantSkies.Core.Enumerations;
using BrilliantSkies.Core.Id;
using BrilliantSkies.Ftd.Planets.Instances.VictoryConditions;
using BrilliantSkies.FromTheDepths.Game;
using FtdModApi.Patching;
using UnityEngine;

namespace FtdModApi
{
    public static partial class Events
    {
        public static partial class Campaign
        {
            private static readonly EventHook PlayerBuildHook = new EventHook(Features.EventCampaign, () => new[]
            {
                new PatchSpec
                {
                    Id = "ForceManager.BuildDeadBlueprintBesideForce: Campaign.PlayerBuilding/PlayerBuilt",
                    FeatureId = Features.EventCampaign,
                    Target = () => EventHelpers.Declared(typeof(ForceManager), nameof(ForceManager.BuildDeadBlueprintBesideForce)),
                    Prefix = PatchSpec.Hook(typeof(Campaign), nameof(PlayerBuild_Prefix)),
                    Postfix = PatchSpec.Hook(typeof(Campaign), nameof(PlayerBuild_Postfix))
                }
            });

            private static readonly EventHook VictoryHook = new EventHook(Features.EventCampaign, () => new[]
            {
                new PatchSpec
                {
                    Id = "InstanceVictoryConditions.AssessConditions: Campaign.VictoryAssessing",
                    FeatureId = Features.EventCampaign,
                    Target = () => EventHelpers.Declared(typeof(InstanceVictoryConditions), nameof(InstanceVictoryConditions.AssessConditions)),
                    Postfix = PatchSpec.Hook(typeof(Campaign), nameof(AssessConditions_Postfix))
                }
            });

            /// <summary>
            /// A player picked a design in the map's Build window and is about to place it beside one of their craft (it arrives
            /// as a dead blueprint that is then repaired). Cancel to refuse, and set
            /// <see cref="PlayerBuildingEvent.Reason"/> to tell the player why. The AI's builds raise <see cref="DesignBuilding"/>
            /// instead. Host.
            /// </summary>
            public static EventChannel<PlayerBuildingEvent> PlayerBuilding { get; } = new EventChannel<PlayerBuildingEvent>(
                "Campaign.PlayerBuilding", EventSide.Host, "A player is about to build a design from the map.", PlayerBuildHook);

            /// <summary>A player placed a design from the map's Build window. All machines.</summary>
            public static EventChannel<PlayerBuiltEvent> PlayerBuilt { get; } = new EventChannel<PlayerBuiltEvent>(
                "Campaign.PlayerBuilt", EventSide.All, "A player built a design from the map.", PlayerBuildHook);

            /// <summary>
            /// The game just checked whether anyone has won or lost (every 4 seconds, in any scenario that can end).
            /// <see cref="VictoryAssessingEvent.Result"/> is what it found, or null to play on. Call
            /// <see cref="VictoryAssessingEvent.EndGame"/> for a victory rule of your own, or cancel to play on (it is asked again
            /// 4 seconds later). Keep your rule's state with <see cref="ModSaveData"/>. Host.
            /// </summary>
            public static EventChannel<VictoryAssessingEvent> VictoryAssessing { get; } = new EventChannel<VictoryAssessingEvent>(
                "Campaign.VictoryAssessing", EventSide.Host, "The game checked whether anyone has won or lost.", VictoryHook);

            private static bool PlayerBuild_Prefix(Force anchor, Blueprint BP, FactionObjectId designId, Vector3 positionInFleet, string name, ref Force __result)
            {
                // Clients are told by the host to place what it already agreed to.
                if (Net.IsClient || anchor == null || BP == null || !PlayerBuilding.HasSubscribers) return true;
                var e = new PlayerBuildingEvent(anchor, BP, designId, positionInFleet, name);
                PlayerBuilding.Raise(e);
                if (!e.IsCancelled) return true;
                if (!string.IsNullOrEmpty(e.Reason)) FtdApi.Log.Hud(e.Reason);
                __result = null; // the host then doesn't tell the clients either
                return false;
            }

            private static void PlayerBuild_Postfix(Force anchor, Blueprint BP, Force __result)
            {
                if (__result == null || !PlayerBuilt.HasSubscribers) return;
                PlayerBuilt.Raise(new PlayerBuiltEvent(anchor, BP, __result));
            }

            private static void AssessConditions_Postfix(ref ConditionHeader __result)
            {
                if (Net.IsClient || !VictoryAssessing.HasSubscribers) return;
                var game = __result;
                var e = new VictoryAssessingEvent(game);
                VictoryAssessing.Raise(e);
                __result = e.IsCancelled ? null : e.Result;
                if (__result == null || ReferenceEquals(__result, game)) return;
                try
                {
                    // A result decided by a mod must not count as a score against other players' normal games.
                    GameProgression.Instance.OptOutOfLeaderboardInThisInstance = true;
                }
                catch (Exception ex)
                {
                    FtdApi.Log.Warning("Could not take this game off the leaderboard: " + ex.Message);
                }
            }
        }
    }

    /// <summary>A player is about to build a design from the map. Cancellable.</summary>
    public sealed class PlayerBuildingEvent : CancellableEvent
    {
        private float? _cost;

        internal PlayerBuildingEvent(Force beside, Blueprint blueprint, FactionObjectId designId, Vector3 positionInFleet, string name)
        {
            Beside = beside;
            Blueprint = blueprint;
            DesignId = designId;
            PositionInFleet = positionInFleet;
            DesignName = string.IsNullOrEmpty(name) ? blueprint.blueprintName : name;
        }

        public string DesignName { get; }

        /// <summary>The design. Game object: don't change it.</summary>
        public Blueprint Blueprint { get; }

        /// <summary>The faction design's id, when it is one (not valid for a design from the player's own files).</summary>
        public FactionObjectId DesignId { get; }

        /// <summary>The craft it is built beside; it joins that craft's fleet. Game object.</summary>
        public Force Beside { get; }

        public Fleet Fleet => Beside?.Fleet;

        public ObjectId Faction => Beside?.FactionId;

        /// <summary>Where it goes, relative to the fleet.</summary>
        public Vector3 PositionInFleet { get; }

        /// <summary>Material cost of the whole design (worked out on first use).</summary>
        public float Cost => _cost ?? (_cost = Blueprint.CalculateResourceCost(ValueQueryType.SubsAndDrones).Material).Value;

        /// <summary>Shown to the player when you cancel. Optional.</summary>
        public string Reason { get; set; }
    }

    /// <summary>A player built a design from the map.</summary>
    public sealed class PlayerBuiltEvent : GameEvent
    {
        internal PlayerBuiltEvent(Force beside, Blueprint blueprint, Force force)
        {
            Beside = beside;
            Blueprint = blueprint;
            Force = force;
        }

        /// <summary>The new craft: a dead blueprint for now. Game object.</summary>
        public Force Force { get; }

        public string Name => Force?.Name;

        public Force Beside { get; }

        public Blueprint Blueprint { get; }

        public Fleet Fleet => Force?.Fleet;

        public ObjectId Faction => Force?.FactionId;
    }

    /// <summary>The game checked for a winner. Cancellable.</summary>
    public sealed class VictoryAssessingEvent : CancellableEvent
    {
        internal VictoryAssessingEvent(ConditionHeader result)
        {
            GameResult = result;
            Result = result;
        }

        /// <summary>What the game found, or null when nobody has won or lost.</summary>
        public ConditionHeader GameResult { get; }

        /// <summary>The result to use; null to play on. Game object: to change it, use <see cref="EndGame"/> or set a new one.</summary>
        public ConditionHeader Result { get; set; }

        /// <summary>Ends the game with a win or a loss for one faction. It no longer counts for the leaderboard.</summary>
        /// <param name="faction">The faction that wins or loses.</param>
        /// <param name="wins">True for a victory, false for a defeat.</param>
        /// <param name="title">One line, such as "Convoy delivered".</param>
        /// <param name="text">The text on the victory screen.</param>
        public void EndGame(ObjectId faction, bool wins, string title, string text)
        {
            if (faction == null) throw new ArgumentNullException(nameof(faction));
            var header = new ConditionHeader { PassFail = wins ? enumPassFail.pass : enumPassFail.fail, FactionAffected = faction };
            header.OneLiner.ScrapableEnglish = title ?? string.Empty;
            header.Summary.ScrapableEnglish = title ?? string.Empty;
            header.PassFailDescription.ScrapableEnglish = text ?? string.Empty;
            Result = header;
        }
    }
}
