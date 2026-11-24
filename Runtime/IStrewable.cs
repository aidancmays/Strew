using System.Collections.Generic;
using GameplayTags;

namespace Strew
{
    /// <summary>
    /// Something an item table can place: put a component that implements this on the item's prefab. Its size and
    /// tags decide which spawn nodes it can go on.
    /// </summary>
    public interface IStrewable
    {
        ItemSize Size { get; }
        IReadOnlyList<GameplayTag> Tags { get; }
    }
}
