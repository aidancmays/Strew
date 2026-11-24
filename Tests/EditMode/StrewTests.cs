using System.Collections.Generic;
using GameplayTags;
using NUnit.Framework;
using UnityEngine;

namespace Strew.Tests
{
    public class StrewTests
    {
        readonly List<Object> made = new List<Object>();
        GameplayTag light, candle, relic, bone;

        [SetUp]
        public void SetUp()
        {
            light = Tag("Light");
            candle = Tag("Candle", light);
            relic = Tag("Relic");
            bone = Tag("Bone");
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in made)
                if (o != null) Object.DestroyImmediate(o);
            made.Clear();
        }

        GameplayTag Tag(string tagName, GameplayTag parent = null)
        {
            var tag = ScriptableObject.CreateInstance<GameplayTag>();
            tag.name = tagName;
            if (parent != null)
            {
                // The parent field is private and serialized; set it the way the inspector would.
                var field = typeof(GameplayTag).GetField("parent", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                field.SetValue(tag, parent);
            }
            made.Add(tag);
            return tag;
        }

        static TagQuery Query(GameplayTag[] all = null, GameplayTag[] any = null, GameplayTag[] none = null) => new TagQuery
        {
            all = new List<GameplayTag>(all ?? new GameplayTag[0]),
            any = new List<GameplayTag>(any ?? new GameplayTag[0]),
            none = new List<GameplayTag>(none ?? new GameplayTag[0]),
        };

        static StrewPicker.Candidate Item(ItemSize size, float weight = 1f, int max = 0, params GameplayTag[] tags) =>
            new StrewPicker.Candidate { size = size, tags = tags, weight = weight, max = max };

        static StrewPicker.Slot Slot(ItemSize size, float chance = 1f, TagQuery query = null) =>
            new StrewPicker.Slot { size = size, chance = chance, query = query };

        // ---- Fitting ----

        [Test]
        public void SmallerItemsFitBiggerNodes()
        {
            Assert.IsTrue(StrewPicker.Fits(ItemSize.Large, null, ItemSize.Small, null));
            Assert.IsTrue(StrewPicker.Fits(ItemSize.Medium, null, ItemSize.Medium, null));
            Assert.IsFalse(StrewPicker.Fits(ItemSize.Small, null, ItemSize.Medium, null));
            Assert.IsFalse(StrewPicker.Fits(ItemSize.Medium, null, ItemSize.Large, null));
        }

        [Test]
        public void EmptyQueryMatchesAnything()
        {
            Assert.IsTrue(Query().Matches(null));
            Assert.IsTrue(Query().Matches(new[] { bone }));
            Assert.IsTrue(Query().IsEmpty);
        }

        [Test]
        public void QueryMatchesDescendantTags()
        {
            Assert.IsTrue(Query(all: new[] { light }).Matches(new[] { candle }));
            Assert.IsFalse(Query(all: new[] { candle }).Matches(new[] { light }), "a parent tag doesn't count as its child");
        }

        [Test]
        public void QueryAllAnyNone()
        {
            var q = Query(all: new[] { relic }, any: new[] { light, bone }, none: new[] { candle });
            Assert.IsTrue(q.Matches(new[] { relic, bone }));
            Assert.IsFalse(q.Matches(new[] { bone }), "missing an All tag");
            Assert.IsFalse(q.Matches(new[] { relic }), "none of the Any tags");
            Assert.IsFalse(q.Matches(new[] { relic, candle }), "a None tag (Candle also counts as Light, but None wins)");
            Assert.IsTrue(q.Matches(new[] { relic, light }));
        }

        [Test]
        public void TagsDecideFit()
        {
            Assert.IsTrue(StrewPicker.Fits(ItemSize.Small, Query(any: new[] { light }), ItemSize.Small, new[] { candle }));
            Assert.IsFalse(StrewPicker.Fits(ItemSize.Small, Query(any: new[] { light }), ItemSize.Small, new[] { bone }));
            Assert.IsFalse(StrewPicker.Fits(ItemSize.Small, Query(any: new[] { light }), ItemSize.Medium, new[] { candle }), "size still counts");
        }

        // ---- Picking ----

        [Test]
        public void SameSeedSamePick()
        {
            var slots = new List<StrewPicker.Slot>();
            for (int i = 0; i < 40; i++) slots.Add(Slot((ItemSize)(i % 3), 0.5f));
            var items = new[] { Item(ItemSize.Small), Item(ItemSize.Medium, 2f), Item(ItemSize.Large) };

            var a = StrewPicker.Pick(slots, items, 1234);
            var b = StrewPicker.Pick(slots, items, 1234);
            var c = StrewPicker.Pick(slots, items, 4321);
            Assert.AreEqual(a.Count, b.Count);
            for (int i = 0; i < a.Count; i++)
            {
                Assert.AreEqual(a[i].slot, b[i].slot);
                Assert.AreEqual(a[i].candidate, b[i].candidate);
            }
            Assert.IsFalse(Same(a, c), "a different seed should (almost always) give a different pick");
        }

        static bool Same(List<StrewPicker.Placement> a, List<StrewPicker.Placement> b)
        {
            if (a.Count != b.Count) return false;
            for (int i = 0; i < a.Count; i++)
                if (a[i].slot != b[i].slot || a[i].candidate != b[i].candidate) return false;
            return true;
        }

        [Test]
        public void EveryPickFitsItsSlot()
        {
            var slots = new List<StrewPicker.Slot>();
            for (int i = 0; i < 60; i++)
            {
                TagQuery q = i % 4 == 0 ? Query(any: new[] { light }) : i % 4 == 1 ? Query(none: new[] { relic }) : null;
                slots.Add(Slot((ItemSize)(i % 3), 1f, q));
            }
            var items = new[]
            {
                Item(ItemSize.Small, 1f, 0, candle),
                Item(ItemSize.Small, 1f, 0, relic),
                Item(ItemSize.Medium, 1f, 0, bone),
                Item(ItemSize.Large, 1f, 0, relic),
            };

            for (int seed = 0; seed < 25; seed++)
            {
                foreach (var p in StrewPicker.Pick(slots, items, seed))
                {
                    var s = slots[p.slot];
                    var c = items[p.candidate];
                    Assert.IsTrue(StrewPicker.Fits(s.size, s.query, c.size, c.tags), $"seed {seed}: slot {p.slot} got item {p.candidate}");
                }
            }
        }

        [Test]
        public void FullChanceFillsEverySlotSomethingFits()
        {
            var slots = new[] { Slot(ItemSize.Small), Slot(ItemSize.Medium), Slot(ItemSize.Large), Slot(ItemSize.Small, 1f, Query(all: new[] { bone })) };
            var items = new[] { Item(ItemSize.Small, 1f, 0, candle) };
            var picks = StrewPicker.Pick(slots, items, 7);
            Assert.AreEqual(3, picks.Count, "the Bone-only slot has nothing that fits");
            foreach (var p in picks) Assert.AreNotEqual(3, p.slot);
        }

        [Test]
        public void ZeroChanceFillsNothing()
        {
            var slots = new[] { Slot(ItemSize.Large, 0f), Slot(ItemSize.Large, 0f) };
            Assert.AreEqual(0, StrewPicker.Pick(slots, new[] { Item(ItemSize.Small) }, 3).Count);
        }

        [Test]
        public void ChanceIsRoughlyKept()
        {
            var slots = new List<StrewPicker.Slot>();
            for (int i = 0; i < 2000; i++) slots.Add(Slot(ItemSize.Medium, 0.3f));
            int count = StrewPicker.Pick(slots, new[] { Item(ItemSize.Medium) }, 99).Count;
            Assert.That(count, Is.InRange(500, 700));
        }

        [Test]
        public void MaxPerItemAndTotalAreKept()
        {
            var slots = new List<StrewPicker.Slot>();
            for (int i = 0; i < 30; i++) slots.Add(Slot(ItemSize.Large));
            var items = new[] { Item(ItemSize.Large, 100f, 2), Item(ItemSize.Large, 1f) };

            var picks = StrewPicker.Pick(slots, items, 11);
            Assert.AreEqual(30, picks.Count);
            Assert.AreEqual(2, picks.FindAll(p => p.candidate == 0).Count);

            Assert.AreEqual(5, StrewPicker.Pick(slots, items, 11, 0.5f, 5).Count);
        }

        [Test]
        public void WeightsSteerThePick()
        {
            var slots = new List<StrewPicker.Slot>();
            for (int i = 0; i < 1000; i++) slots.Add(Slot(ItemSize.Small));
            var picks = StrewPicker.Pick(slots, new[] { Item(ItemSize.Small, 9f), Item(ItemSize.Small, 1f) }, 5);
            int heavy = picks.FindAll(p => p.candidate == 0).Count;
            Assert.That(heavy, Is.InRange(850, 950));
        }

        [Test]
        public void SizeFalloffPrefersTheNodesOwnSize()
        {
            var slots = new List<StrewPicker.Slot>();
            for (int i = 0; i < 1000; i++) slots.Add(Slot(ItemSize.Large));
            var items = new[] { Item(ItemSize.Small), Item(ItemSize.Large) };

            int smallNoPreference = StrewPicker.Pick(slots, items, 5, 1f).FindAll(p => p.candidate == 0).Count;
            int smallWithFalloff = StrewPicker.Pick(slots, items, 5, 0.25f).FindAll(p => p.candidate == 0).Count;
            int smallExactOnly = StrewPicker.Pick(slots, items, 5, 0f).FindAll(p => p.candidate == 0).Count;
            Assert.That(smallNoPreference, Is.InRange(420, 580));
            Assert.Less(smallWithFalloff, 120);
            Assert.AreEqual(0, smallExactOnly);
        }

        [Test]
        public void ExactSizeOnlyFallsBackWhenNothingOfTheSizeFits()
        {
            var picks = StrewPicker.Pick(new[] { Slot(ItemSize.Large) }, new[] { Item(ItemSize.Small) }, 1, 0f);
            Assert.AreEqual(1, picks.Count);
        }

        [Test]
        public void EmptyInputsGiveNothing()
        {
            Assert.AreEqual(0, StrewPicker.Pick(null, new[] { Item(ItemSize.Small) }, 1).Count);
            Assert.AreEqual(0, StrewPicker.Pick(new[] { Slot(ItemSize.Small) }, new StrewPicker.Candidate[0], 1).Count);
        }

        // ---- Components ----

        public sealed class TestItem : MonoBehaviour, IStrewable
        {
            public ItemSize size;
            public List<GameplayTag> tags = new List<GameplayTag>();
            public ItemSize Size => size;
            public IReadOnlyList<GameplayTag> Tags => tags;
        }

        [Test]
        public void TablePicksPrefabsForNodes()
        {
            var shelf = new GameObject("Shelf").AddComponent<SpawnNode>();
            shelf.Size = ItemSize.Small;
            shelf.SetChance(1f);
            var floor = new GameObject("Floor").AddComponent<SpawnNode>();
            floor.Size = ItemSize.Large;
            floor.SetChance(1f);
            made.Add(shelf.gameObject);
            made.Add(floor.gameObject);

            var bigObject = new GameObject("Big");
            var big = bigObject.AddComponent<TestItem>();
            big.size = ItemSize.Large;
            var plain = new GameObject("No Strewable");
            made.Add(bigObject);
            made.Add(plain);

            var table = ScriptableObject.CreateInstance<ItemTable>();
            made.Add(table);
            table.Entries.Add(new ItemTable.Entry { prefab = bigObject, weight = 1f });
            table.Entries.Add(new ItemTable.Entry { prefab = plain, weight = 1f });

            UnityEngine.TestTools.LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("No Strewable"));
            var picks = table.Pick(new[] { shelf, floor }, 3);
            Assert.AreEqual(1, picks.Count, "the large item doesn't fit the shelf");
            Assert.AreSame(floor, picks[0].node);
            Assert.AreSame(bigObject, picks[0].prefab);
            Assert.IsTrue(floor.Accepts(big));
            Assert.IsFalse(shelf.Accepts(big));
        }

        [Test]
        public void NodePoseKeepsPositionAndJitterLimit()
        {
            var node = new GameObject("Node").AddComponent<SpawnNode>();
            made.Add(node.gameObject);
            node.transform.SetPositionAndRotation(new Vector3(1f, 2f, 3f), Quaternion.Euler(0f, 90f, 0f));
            node.YawJitter = 10f;
            for (int seed = 0; seed < 20; seed++)
            {
                Pose pose = node.PoseFor(seed);
                Assert.AreEqual(node.transform.position, pose.position);
                Assert.LessOrEqual(Quaternion.Angle(node.transform.rotation, pose.rotation), 10.01f);
            }
            Assert.AreEqual(node.PoseFor(4).rotation, node.PoseFor(4).rotation);
        }
    }
}
