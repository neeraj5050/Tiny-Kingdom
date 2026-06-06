using System;
using System.Collections.Generic;
using UnityEngine;

namespace TinyKingdom.Core
{
    /// <summary>
    /// Calculates offline rewards based on time away.
    /// Standalone utility that can be used by ResourceManager or shown in UI.
    /// </summary>
    public static class OfflineRewardCalc
    {
        /// <summary>Maximum offline hours for rewards.</summary>
        public const float MAX_OFFLINE_HOURS = 12f;

        /// <summary>Default offline efficiency (50%).</summary>
        public const float DEFAULT_EFFICIENCY = 0.5f;

        /// <summary>Gold has a lower offline efficiency (40%).</summary>
        public const float GOLD_EFFICIENCY = 0.4f;

        /// <summary>
        /// Calculate offline rewards for a given duration and production rates.
        /// </summary>
        /// <param name="offlineDuration">How long the player was away.</param>
        /// <param name="productionRates">Production rates per minute for each resource.</param>
        /// <param name="currentResources">Current resource amounts (for cap checking).</param>
        /// <param name="storageCaps">Storage caps per resource type.</param>
        /// <param name="maxOfflineHours">Override for max offline hours (can be increased by research).</param>
        /// <returns>Dictionary of rewards per resource type.</returns>
        public static Dictionary<ResourceType, float> Calculate(
            TimeSpan offlineDuration,
            Dictionary<ResourceType, float> productionRates,
            Dictionary<ResourceType, float> currentResources,
            Dictionary<ResourceType, float> storageCaps,
            float maxOfflineHours = MAX_OFFLINE_HOURS)
        {
            var rewards = new Dictionary<ResourceType, float>();

            float offlineMinutes = (float)Math.Min(offlineDuration.TotalMinutes, maxOfflineHours * 60f);

            if (offlineMinutes < 1f) return rewards;

            foreach (var kvp in productionRates)
            {
                ResourceType type = kvp.Key;
                float rate = kvp.Value;

                if (type == ResourceType.Gems || rate <= 0f) continue;

                float efficiency = type == ResourceType.Gold ? GOLD_EFFICIENCY : DEFAULT_EFFICIENCY;
                float reward = rate * offlineMinutes * efficiency;

                // Cap rewards so they don't exceed storage
                if (storageCaps.ContainsKey(type) && currentResources.ContainsKey(type))
                {
                    float spaceRemaining = storageCaps[type] - currentResources[type];
                    reward = Mathf.Min(reward, spaceRemaining);
                }

                reward = Mathf.Max(reward, 0f);

                if (reward > 0f)
                {
                    rewards[type] = reward;
                }
            }

            return rewards;
        }

        /// <summary>
        /// Formats offline duration into a human-readable string.
        /// </summary>
        public static string FormatDuration(TimeSpan duration)
        {
            if (duration.TotalHours >= 1)
            {
                int hours = (int)duration.TotalHours;
                int minutes = duration.Minutes;
                return minutes > 0 ? $"{hours}h {minutes}m" : $"{hours}h";
            }
            else if (duration.TotalMinutes >= 1)
            {
                return $"{(int)duration.TotalMinutes}m";
            }
            return "less than a minute";
        }
    }
}
