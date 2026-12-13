using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Strew.Tests
{
    public class LevelRulesTests
    {
        static LevelRules Rules(int below = 3, int above = 0, float falloff = 0.5f) =>
            new LevelRules { levelsBelow = below, levelsAbove = above, falloff = falloff };

        [Test]
        public void AtTheTargetFullWeight() => Assert.AreEqual(1f, Rules().Weight(4, 1f, 0, 4), 1e-6f);

        [Test]
        public void EachLevelBelowFallsOff()
        {
            var rules = Rules();
            Assert.AreEqual(0.5f, rules.Weight(3, 1f, 0, 4), 1e-6f);
            Assert.AreEqual(0.25f, rules.Weight(2, 1f, 0, 4), 1e-6f);
        }

        [Test]
        public void AboveTheTargetNeverTurnsUp() => Assert.AreEqual(0f, Rules().Weight(5, 1f, 0, 4));

        [Test]
        public void LevelsAboveLetsHigherOnesIn()
        {
            var rules = Rules(above: 1);
            Assert.AreEqual(0.5f, rules.Weight(5, 1f, 0, 4), 1e-6f);
            Assert.AreEqual(0f, rules.Weight(6, 1f, 0, 4));
        }

        [Test]
        public void PastLevelsBelowOnlyAFallback()
        {
            float w = Rules(below: 2).Weight(1, 1f, 0, 4);
            Assert.Greater(w, 0f);
            Assert.Less(w, 0.001f);
        }

        [Test]
        public void NegativeLevelsBelowHasNoLimit() =>
            Assert.AreEqual(Mathf.Pow(0.5f, 9), Rules(below: -1).Weight(1, 1f, 0, 10), 1e-7f);

        [Test]
        public void LevelZeroIsAnyLevel()
        {
            var rules = Rules();
            Assert.AreEqual(1f, rules.Weight(0, 1f, 0, 1), 1e-6f);
            Assert.AreEqual(1f, rules.Weight(0, 1f, 0, 30), 1e-6f);
        }

        [Test]
        public void RarityMultipliesAndGates()
        {
            var rules = Rules();
            Assert.AreEqual(0.1f, rules.Weight(4, 0.1f, 0, 4), 1e-6f);
            Assert.AreEqual(0f, rules.Weight(4, 1f, 5, 4));
            Assert.AreEqual(0f, rules.Weight(4, 0f, 0, 4));
        }

        [Test]
        public void RarityAssetIsRead()
        {
            var rare = ScriptableObject.CreateInstance<Rarity>();
            try
            {
                rare.Weight = 0.2f;
                rare.MinItemLevel = 2;
                var rules = Rules();
                Assert.AreEqual(0f, rules.Weight(1, rare, 1));
                Assert.AreEqual(0.2f, rules.Weight(2, rare, 2), 1e-6f);
                rules.useRarity = false;
                Assert.AreEqual(1f, rules.Weight(1, rare, 1), 1e-6f);
            }
            finally
            {
                Object.DestroyImmediate(rare);
            }
        }

        // ---- Through the table ----

        public sealed class Levelled : MonoBehaviour, IStrewable, ILevelled
        {
            public int level;
            public Rarity rarity;
            public ItemSize Size => ItemSize.Small;
            public IReadOnlyList<GameplayTags.GameplayTag> Tags => System.Array.Empty<GameplayTags.GameplayTag>();
            public int ItemLevel => level;
            public Rarity Rarity => rarity;
        }

        [Test]
        public void TablePicksOnlyItemsInReach()
        {
            var made = new List<Object>();
            try
            {
                GameObject Prefab(string n, int level)
                {
                    var go = new GameObject(n);
                    go.AddComponent<Levelled>().level = level;
                    made.Add(go);
                    return go;
                }
                var low = Prefab("Low", 1);
                var high = Prefab("High", 6);
                var table = ScriptableObject.CreateInstance<ItemTable>();
                made.Add(table);
                table.FillChance = 1f;
                table.Entries.Add(new ItemTable.Entry { prefab = low });
                table.Entries.Add(new ItemTable.Entry { prefab = high });

                var nodes = new List<SpawnNode>();
                for (int i = 0; i < 12; i++)
                {
                    var node = new GameObject("Node").AddComponent<SpawnNode>();
                    made.Add(node.gameObject);
                    nodes.Add(node);
                }

                var picks = table.Pick(nodes, 7, 2, new LevelRules());
                Assert.AreEqual(12, picks.Count);
                foreach (var pick in picks) Assert.AreSame(low, pick.prefab);

                // Without rules both turn up.
                var plain = table.Pick(nodes, 7);
                Assert.IsTrue(plain.Exists(p => p.prefab == high));
            }
            finally
            {
                foreach (var o in made) if (o != null) Object.DestroyImmediate(o);
            }
        }
    }
}
