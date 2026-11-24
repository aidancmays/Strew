using UnityEngine;

namespace Strew
{
    /// <summary>
    /// How much room an item needs, or how much a spawn node has. A node takes items of its size and smaller.
    /// </summary>
    public enum ItemSize
    {
        /// <summary>Fits in a hand: candles, keys, bottles. Shelves, niches, tabletops.</summary>
        Small = 0,

        /// <summary>Carried in both arms: urns, skulls, lanterns, small chests.</summary>
        Medium = 1,

        /// <summary>Dragged or carried together: coffins, statues, big chests. Open ground.</summary>
        Large = 2,
    }

    public static class ItemSizes
    {
        /// <summary>The space a size class stands for, in metres (for gizmos and rough checks).</summary>
        public static Vector3 Box(ItemSize size)
        {
            switch (size)
            {
                case ItemSize.Small: return new Vector3(0.35f, 0.35f, 0.35f);
                case ItemSize.Medium: return new Vector3(0.7f, 0.7f, 0.7f);
                default: return new Vector3(1.4f, 1.2f, 1.4f);
            }
        }

        /// <summary>The colour nodes of a size class are drawn in.</summary>
        public static Color GizmoColor(ItemSize size)
        {
            switch (size)
            {
                case ItemSize.Small: return new Color(0.35f, 0.85f, 1f);
                case ItemSize.Medium: return new Color(1f, 0.8f, 0.25f);
                default: return new Color(1f, 0.4f, 0.3f);
            }
        }
    }
}
