using System.Collections.Generic;
using GameplayTags;
using UnityEngine;

namespace Strew
{
    /// <summary>
    /// Decides which item goes on which node, from plain data (so it can be tested and used without scenes).
    /// Nodes are visited in a seeded shuffled order; each is filled with its chance, by a weighted pick among the
    /// items that fit it (<see cref="Fits"/>) and haven't reached their limit. Same input and seed, same result.
    /// </summary>
    public static class StrewPicker
    {
        /// <summary>A place an item can go.</summary>
        public struct Slot
        {
            public ItemSize size;
            public TagQuery query;
            /// <summary>0..1: how likely it is filled at all.</summary>
            public float chance;
        }

        /// <summary>An item that can be placed.</summary>
        public struct Candidate
        {
            public ItemSize size;
            public IReadOnlyList<GameplayTag> tags;
            public float weight;
            /// <summary>Most of this item placed in one pick. 0 = no limit.</summary>
            public int max;
        }

        public struct Placement
        {
            public int slot;
            public int candidate;
        }

        /// <summary>
        /// Can an item of this size and these tags go on a node of that size and query? Smaller items fit bigger
        /// nodes; the tags must match the query.
        /// </summary>
        public static bool Fits(ItemSize nodeSize, TagQuery query, ItemSize itemSize, IReadOnlyList<GameplayTag> itemTags)
        {
            if (itemSize > nodeSize) return false;
            return query == null || query.Matches(itemTags);
        }

        /// <summary>
        /// The picks, in slot order. <paramref name="sizeFalloff"/> (0..1) scales an item's weight for every size
        /// class it is below the node, so a large node mostly gets large things (1 = no preference; 0 = only the
        /// node's own size, unless nothing of that size fits). <paramref name="maxTotal"/> caps the whole pick
        /// (0 = no cap).
        /// </summary>
        public static List<Placement> Pick(IReadOnlyList<Slot> slots, IReadOnlyList<Candidate> candidates, int seed,
            float sizeFalloff = 0.5f, int maxTotal = 0)
        {
            var result = new List<Placement>();
            if (slots == null || candidates == null || slots.Count == 0 || candidates.Count == 0) return result;

            var random = new StrewRandom(seed);
            var order = new int[slots.Count];
            for (int i = 0; i < order.Length; i++) order[i] = i;
            for (int i = order.Length - 1; i > 0; i--)
            {
                int j = random.Range(0, i + 1);
                (order[i], order[j]) = (order[j], order[i]);
            }

            var used = new int[candidates.Count];
            var weights = new float[candidates.Count];
            sizeFalloff = Mathf.Clamp01(sizeFalloff);

            foreach (int s in order)
            {
                if (maxTotal > 0 && result.Count >= maxTotal) break;

                Slot slot = slots[s];
                // Both rolls every time, so one node's outcome doesn't shift the rolls of every node after it.
                float fillRoll = random.Value();
                float pickRoll = random.Value();
                if (fillRoll >= Mathf.Clamp01(slot.chance)) continue;

                float total = Weigh(slot, candidates, used, weights, sizeFalloff);
                // Own size only, but nothing of that size fits: take smaller things after all.
                if (total <= 0f && sizeFalloff <= 0f) total = Weigh(slot, candidates, used, weights, 1f);
                if (total <= 0f) continue;

                float target = pickRoll * total;
                int chosen = -1;
                for (int c = 0; c < candidates.Count; c++)
                {
                    if (weights[c] <= 0f) continue;
                    chosen = c;
                    target -= weights[c];
                    if (target < 0f) break;
                }
                if (chosen < 0) continue;

                used[chosen]++;
                result.Add(new Placement { slot = s, candidate = chosen });
            }

            result.Sort((a, b) => a.slot.CompareTo(b.slot));
            return result;
        }

        static float Weigh(Slot slot, IReadOnlyList<Candidate> candidates, int[] used, float[] weights, float falloff)
        {
            float total = 0f;
            for (int c = 0; c < candidates.Count; c++)
            {
                Candidate candidate = candidates[c];
                weights[c] = 0f;
                if (candidate.weight <= 0f || (candidate.max > 0 && used[c] >= candidate.max)) continue;
                if (!Fits(slot.size, slot.query, candidate.size, candidate.tags)) continue;

                int below = (int)slot.size - (int)candidate.size;
                weights[c] = below == 0 ? candidate.weight : candidate.weight * Mathf.Pow(falloff, below);
                total += weights[c];
            }
            return total;
        }
    }
}
