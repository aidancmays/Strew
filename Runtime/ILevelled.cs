namespace Strew
{
    /// <summary>
    /// An item with an item level and a rarity, next to its <see cref="IStrewable"/>. Item tables picking for an item
    /// level (<see cref="ItemTable.Pick(System.Collections.Generic.IReadOnlyList{SpawnNode}, int, int, LevelRules)"/>)
    /// read it; items without one count as level 0 (any level) and no rarity.
    /// </summary>
    public interface ILevelled
    {
        /// <summary>The item level it belongs to (1 and up). 0 = any level: always in reach, never fades out.</summary>
        int ItemLevel { get; }

        /// <summary>Its rarity. Null = none (weight 1).</summary>
        Rarity Rarity { get; }
    }
}
