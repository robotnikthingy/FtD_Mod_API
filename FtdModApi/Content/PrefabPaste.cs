using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using BrilliantSkies.Core.Types;
using BrilliantSkies.Ftd.Avatar.Build;
using BrilliantSkies.Ftd.Avatar.Build.UndoRedo;
using BrilliantSkies.Modding;
using BrilliantSkies.Modding.Containers;
using FtdModApi.Patching;
using UnityEngine;

namespace FtdModApi
{
    /// <summary>
    /// Leaves blocks named by <see cref="Content.PreventPaste"/> out of prefab pastes (the build tool's prefab mode,
    /// including prefabs captured from other craft and blueprints).
    /// </summary>
    /// <remarks>
    /// The paste gets its own filtered copy of the prefab when the game creates the paste command, so:
    /// the player's prefab (and any prefab file they save) is never changed; undo and redo use the filtered copy;
    /// in multiplayer the filtered copy is what is sent and placed, so host and clients place the same blocks.
    /// Spawning a blueprint, loading a save, retrofitting and undoing an erase are not affected, so existing
    /// designs never lose blocks.
    /// </remarks>
    internal static class PrefabPaste
    {
        // True while the local player's build tool is pasting (so only they get the "left out" message).
        [ThreadStatic] private static bool _localPaste;

        private static readonly MethodInfo CloneMethod =
            typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic);

        internal static IEnumerable<PatchSpec> Specs()
        {
            yield return new PatchSpec
            {
                Id = "PrefabCommand..ctor: leave out blocks that may not be pasted",
                FeatureId = Features.ContentPaste,
                Target = () => typeof(PrefabCommand).GetConstructor(new[]
                {
                    typeof(Blueprint), typeof(AllConstruct), typeof(Vector3i), typeof(Quaternion), typeof(MirrorSet)
                }),
                Prefix = PatchSpec.Hook(typeof(PrefabPaste), nameof(PrefabCommandCtor_Prefix))
            };
            yield return new PatchSpec
            {
                Id = "cBuild.PerformPrefabOperation: tell the player which blocks were left out",
                FeatureId = Features.ContentPaste,
                Required = false,
                Target = () => EventHelpers.Declared(typeof(cBuild), "PerformPrefabOperation"),
                Prefix = PatchSpec.Hook(typeof(PrefabPaste), nameof(Perform_Prefix)),
                Finalizer = PatchSpec.Hook(typeof(PrefabPaste), nameof(Perform_Finalizer))
            };
        }

        private static void Perform_Prefix() => _localPaste = true;

        private static void Perform_Finalizer() => _localPaste = false;

        private static void PrefabCommandCtor_Prefix(ref Blueprint prefab)
        {
            try
            {
                var filtered = Filter(prefab, out var removed);
                if (ReferenceEquals(filtered, prefab)) return;
                prefab = filtered;
                Report(removed, _localPaste);
            }
            catch (Exception e)
            {
                // Never stop the paste itself.
                FtdApi.Log.ErrorOnce("PrefabPaste.Filter", "Checking a prefab paste for blocks that may not be pasted failed; it was pasted unchanged.", e);
            }
        }

        private static void Report(Dictionary<string, Dictionary<string, int>> removed, bool tellPlayer)
        {
            if (removed == null) return;
            foreach (var byMod in removed)
            {
                int total = byMod.Value.Values.Sum();
                var names = string.Join(", ", byMod.Value.OrderBy(kv => kv.Key, StringComparer.OrdinalIgnoreCase)
                    .Select(kv => kv.Value > 1 ? $"{kv.Key} x{kv.Value}" : kv.Key));
                var text = $"{total} block{(total == 1 ? "" : "s")} left out of the pasted prefab (not allowed by {byMod.Key}): {names}";
                var log = FtdApi.GetLog(byMod.Key);
                if (tellPlayer) log.Hud(text);
                else log.Info(text);
            }
        }

        /// <summary>
        /// The prefab without blocked blocks, or <paramref name="prefab"/> itself when nothing is blocked.
        /// Never changes <paramref name="prefab"/>.
        /// </summary>
        internal static Blueprint Filter(Blueprint prefab, out Dictionary<string, Dictionary<string, int>> removedByMod)
        {
            removedByMod = null;
            var blocked = Content.PasteBlocked;
            if (blocked.Count == 0 || prefab?.BlockIds == null || prefab.BlockIds.Length == 0) return prefab;
            var items = Configured.i?.Get<ModificationComponentContainerItem>();
            if (items == null) return prefab;

            int n = prefab.BlockIds.Length;
            bool[] drop = null;
            int dropped = 0;
            for (int i = 0; i < n; i++)
            {
                var def = items.FindUsingTheRuntimeId(prefab.BlockIds[i], out bool found);
                if (!found || def?.ComponentId == null) continue;
                if (!blocked.TryGetValue(def.ComponentId.Guid, out var modId)) continue;

                if (drop == null) drop = new bool[n];
                drop[i] = true;
                dropped++;
                if (removedByMod == null) removedByMod = new Dictionary<string, Dictionary<string, int>>();
                if (!removedByMod.TryGetValue(modId, out var names)) removedByMod[modId] = names = new Dictionary<string, int>();
                var name = ItemInfo.SafeEnglish(def.DisplayName);
                if (string.IsNullOrEmpty(name)) name = def.ComponentId.Name;
                names.TryGetValue(name, out int count);
                names[name] = count + 1;
            }
            if (dropped == 0) return prefab;

            try
            {
                return WithoutBlocks(prefab, drop, n - dropped);
            }
            catch (Exception e)
            {
                // Unexpected prefab layout: keep every array as it is and only make the blocked entries unplaceable
                // (the game skips block ids it cannot find). Correct locally; multiplayer logs a lookup error per block.
                FtdApi.Log.WarningOnce("PrefabPaste.Layout", "A prefab had an unexpected data layout (" + e.Message + "); blocked blocks are skipped without rebuilding it.");
                var copy = Clone(prefab);
                copy.BlockIds = (int[])prefab.BlockIds.Clone();
                for (int i = 0; i < n; i++) if (drop[i]) copy.BlockIds[i] = -1;
                return copy;
            }
        }

        // RemoveBlocks is the game's own (4.4.4): it re-indexes every per-block array and the packed block settings, and puts new
        // arrays on the copy, so the original prefab's are never touched.
        private static Blueprint WithoutBlocks(Blueprint prefab, bool[] drop, int kept)
        {
            int removed = drop.Length - kept;
            var copy = Clone(prefab);
            if (copy.RemoveBlocks(drop) != removed || copy.BlockIds.Length != kept)
                throw new InvalidDataException($"{copy.BlockIds.Length} blocks left, expected {kept}");
            if (prefab.TotalBlockCount >= removed) copy.TotalBlockCount = prefab.TotalBlockCount - removed;
            copy.BytesTransferBlockIdsGuids = null;
            return copy;
        }

        private static Blueprint Clone(Blueprint prefab)
        {
            var copy = (Blueprint)CloneMethod.Invoke(prefab, null);
            ResetCostCache(copy);
            return copy;
        }

        private static FieldInfo _costCache;
        private static bool _costCacheLooked;

        // The cost cache object would otherwise be shared with the original prefab.
        private static void ResetCostCache(Blueprint copy)
        {
            if (!_costCacheLooked)
            {
                _costCache = typeof(Blueprint).GetField("_resourceCost", BindingFlags.Instance | BindingFlags.NonPublic);
                _costCacheLooked = true;
            }
            try
            {
                _costCache?.SetValue(copy, null); // the game recreates it when needed
            }
            catch
            {
                // Only a cache.
            }
        }
    }
}
