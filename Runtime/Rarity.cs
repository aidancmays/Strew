using UnityEngine;

namespace Strew
{
    /// <summary>
    /// How rare an item is (Common, Rare...): an asset items point at. Its weight multiplies the item's own weight in
    /// an item table, so rarer tiers turn up less often, and it can be kept off low item levels altogether.
    /// </summary>
    [CreateAssetMenu(menuName = "Strew/Rarity", fileName = "Rarity")]
    public class Rarity : ScriptableObject
    {
        [Tooltip("Multiplies the weight of every item of this rarity. Common might be 1, rare 0.1.")]
        [Min(0f)]
        [SerializeField] float weight = 1f;
        [Tooltip("Items of this rarity don't turn up below this item level, whatever their own level.")]
        [Min(0)]
        [SerializeField] int minItemLevel;
        [Tooltip("Sort order, lowest = most common (for editor lists and gizmos).")]
        [SerializeField] int order;
        [Tooltip("For gizmos and editor lists.")]
        [SerializeField] Color color = Color.white;

        public float Weight { get => weight; set => weight = Mathf.Max(0f, value); }
        public int MinItemLevel { get => minItemLevel; set => minItemLevel = Mathf.Max(0, value); }
        public int Order { get => order; set => order = value; }
        public Color Color { get => color; set => color = value; }
    }
}
