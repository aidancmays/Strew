# Strew

Seeded item placement for procedural levels: spawn nodes say what fits where, item tables say what can turn up and
how often, and a seeded picker fills the nodes. The same nodes, table and seed give the same placement.

## Pieces

- **`SpawnNode`** (component): a place an item can go. Its position is where the item's bottom rests, its forward
  is the way the item faces (turned by up to **Yaw Jitter**). It has a **size** (`Small`, `Medium`, `Large`; it takes
  items of its size and smaller), a **tag query** (`TagQuery`: tags the item must all have, any of, or none of;
  hierarchical Gameplay Tags, so a node asking for *Light* takes a *Candle*), and optionally its own fill chance.
  Gizmos show its size class as a box (blue small, yellow medium, red large), with a second box when it has a query.
- **`IStrewable`**: put a component implementing it on each item prefab (its size and tags).
- **`ItemTable`** (asset, *Create > Strew > Item Table*): entries of prefab, weight and an optional limit per pick;
  a fill chance for nodes that don't set their own; **Size Falloff** (an item's weight is multiplied by this for every
  size class it is below its node, so big nodes mostly get big things); an optional cap on the whole pick.
  `table.Pick(nodes, seed)` returns which prefab goes on which node.
- **`StrewPicker`**: the same picking on plain data (`Slot`s and `Candidate`s), for tests or other front ends.
  `StrewPicker.Fits(nodeSize, query, itemSize, itemTags)` is the one rule: the item is no bigger than the node and
  its tags match the query.

- **`Rarity`** (asset, *Create > Strew > Rarity*): a weight multiplier and a minimum item level.
- **`ILevelled`**: next to `IStrewable`, an item's **item level** (0 = any level) and **rarity**.
- **`LevelRules`**: how a table picks for a target item level. Items above the target are out (unless **Levels
  Above** lets some in), each level below multiplies the weight by **Falloff**, items more than **Levels Below** under
  it only fill nodes nothing else fits, and the rarity's weight multiplies on top.
  `table.Pick(nodes, seed, itemLevel, rules)` (shops restocked for the floor just played, loot by depth).

Strew doesn't spawn anything itself: the game collects nodes after building a level (in an order that is the same
every time) and instantiates or network-spawns the picks at `node.PoseFor(seed)`.

## Dependencies

- `com.aidancmays.gameplay-tags` 0.1.0
