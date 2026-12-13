using System;
using System.Collections.Generic;
using UnityEngine;

namespace Strew
{
    /// <summary>
    /// What can turn up on spawn nodes, and how often. Each entry is a prefab with an <see cref="IStrewable"/>
    /// component (its size and tags), a weight and an optional limit. <see cref="Pick(IReadOnlyList{SpawnNode}, int)"/> fills nodes from it.
    /// </summary>
    [CreateAssetMenu(menuName = "Strew/Item Table", fileName = "Item Table")]
    public class ItemTable : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            [Tooltip("A prefab with a component that implements IStrewable (its size and tags).")]
            public GameObject prefab;
            [Min(0f)] public float weight = 1f;
            [Tooltip("Most of this placed in one pick (one level). 0 = no limit.")]
            [Min(0)] public int max;
        }

        [Tooltip("How likely a node is filled, unless the node sets its own.")]
        [Range(0f, 1f)]
        [SerializeField] float fillChance = 0.4f;
        [Tooltip("For each size class an item is below its node, its weight is multiplied by this: big nodes mostly get big things. 1 = no preference, 0 = only the node's size unless nothing of it fits.")]
        [Range(0f, 1f)]
        [SerializeField] float sizeFalloff = 0.35f;
        [Tooltip("Most items placed in one pick. 0 = no limit.")]
        [Min(0)]
        [SerializeField] int maxItems;
        [SerializeField] List<Entry> entries = new List<Entry>();

        public float FillChance { get => fillChance; set => fillChance = Mathf.Clamp01(value); }
        public float SizeFalloff { get => sizeFalloff; set => sizeFalloff = Mathf.Clamp01(value); }
        public int MaxItems { get => maxItems; set => maxItems = Mathf.Max(0, value); }
        public List<Entry> Entries => entries;

        /// <summary>A node and the prefab picked for it.</summary>
        public struct Placement
        {
            public SpawnNode node;
            public GameObject prefab;
        }

        /// <summary>
        /// Which prefab goes on which node, for a seed. Nodes are taken in the order given (collect them in an order
        /// that is the same every time, such as piece order). Entries without an IStrewable are skipped with a
        /// warning.
        /// </summary>
        public List<Placement> Pick(IReadOnlyList<SpawnNode> nodes, int seed) => Pick(nodes, seed, 0, null);

        /// <summary>
        /// As <see cref="Pick(IReadOnlyList{SpawnNode}, int)"/>, picking for an item level: each entry's weight is
        /// multiplied by <paramref name="rules"/>' factor for its prefab's <see cref="ILevelled"/> (item level and
        /// rarity) at <paramref name="itemLevel"/>; entries that come out at 0 can't turn up. Null rules = no level
        /// filtering (the plain pick).
        /// </summary>
        public List<Placement> Pick(IReadOnlyList<SpawnNode> nodes, int seed, int itemLevel, LevelRules rules)
        {
            var result = new List<Placement>();
            if (nodes == null || nodes.Count == 0) return result;

            var candidates = new List<StrewPicker.Candidate>();
            var prefabs = new List<GameObject>();
            foreach (Entry entry in entries)
            {
                if (entry == null || entry.prefab == null || entry.weight <= 0f) continue;
                if (!entry.prefab.TryGetComponent(out IStrewable strewable))
                {
                    Debug.LogWarning($"{name}: {entry.prefab.name} has no IStrewable component, so it can't be placed.", this);
                    continue;
                }
                float weight = entry.weight;
                if (rules != null)
                {
                    entry.prefab.TryGetComponent(out ILevelled levelled);
                    weight *= levelled != null ? rules.Weight(levelled.ItemLevel, levelled.Rarity, itemLevel) : rules.Weight(0, null, itemLevel);
                    if (weight <= 0f) continue;
                }
                candidates.Add(new StrewPicker.Candidate
                {
                    size = strewable.Size,
                    tags = strewable.Tags,
                    weight = weight,
                    max = entry.max,
                });
                prefabs.Add(entry.prefab);
            }

            var slots = new StrewPicker.Slot[nodes.Count];
            for (int i = 0; i < nodes.Count; i++)
            {
                SpawnNode node = nodes[i];
                slots[i] = node == null
                    ? new StrewPicker.Slot { chance = 0f }
                    : new StrewPicker.Slot { size = node.Size, query = node.Query, chance = node.ChanceOr(fillChance) };
            }

            foreach (StrewPicker.Placement p in StrewPicker.Pick(slots, candidates, seed, sizeFalloff, maxItems))
                result.Add(new Placement { node = nodes[p.slot], prefab = prefabs[p.candidate] });
            return result;
        }
    }
}
