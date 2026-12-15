using System;
using UnityEngine;

namespace Strew
{
    /// <summary>
    /// How an item table picks for a target item level (a shop after floor 3, a chest on floor 5). Items above the
    /// target never turn up (unless <see cref="levelsAbove"/> lets them); items at it get their full weight, and each
    /// level below multiplies their weight by <see cref="falloff"/>; past <see cref="levelsBelow"/> they only turn up
    /// when nothing in range fits a node. Rarity multiplies on top.
    /// </summary>
    [Serializable]
    public class LevelRules
    {
        /// <summary>Weight left on items past Levels Below: enough to fill a node nothing else fits, never more.</summary>
        public const float OutOfRange = 0.0001f;

        [Tooltip("Items up to this many levels below the target turn up normally. Older ones only fill nodes nothing else fits. Negative = no limit.")]
        public int levelsBelow = 3;
        [Tooltip("Items up to this many levels above the target can turn up too (weighted down by Falloff the same way).")]
        [Min(0)] public int levelsAbove;
        [Tooltip("Weight kept for each level an item is away from the target: 1 = all levels in range alike, 0.5 = halved per level.")]
        [Range(0f, 1f)] public float falloff = 0.5f;
        [Tooltip("Multiply by the item's rarity weight.")]
        public bool useRarity = true;

        /// <summary>
        /// The factor an item's table weight is multiplied by when picking for <paramref name="target"/>. 0 = it can't
        /// turn up. Item level 0 = any level (factor 1, rarity still counts).
        /// </summary>
        public float Weight(int itemLevel, Rarity rarity, int target)
        {
            float rarityWeight = 1f;
            int minLevel = 0;
            if (useRarity && rarity != null)
            {
                rarityWeight = rarity.Weight;
                minLevel = rarity.MinItemLevel;
            }
            return Weight(itemLevel, rarityWeight, minLevel, target);
        }

        /// <summary>The same on plain numbers (for tests and other front ends).</summary>
        public float Weight(int itemLevel, float rarityWeight, int rarityMinLevel, int target)
        {
            if (rarityWeight <= 0f) return 0f;
            if (target < rarityMinLevel) return 0f;
            if (itemLevel <= 0) return rarityWeight;

            int distance = itemLevel - target;
            if (distance > Mathf.Max(0, levelsAbove)) return 0f;
            int away = Mathf.Abs(distance);
            float factor = Mathf.Pow(Mathf.Clamp01(falloff), away);
            if (distance < 0 && levelsBelow >= 0 && away > levelsBelow)
                factor = OutOfRange * factor;
            return factor * rarityWeight;
        }
    }
}
