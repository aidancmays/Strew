# Changelog

## [0.2.0] - 2026-12-03

- Item levels and rarity: `Rarity` asset (weight, min item level, order, colour), `ILevelled` (item level + rarity
  on an item prefab), `LevelRules` (levels below/above the target, falloff per level, rarity on/off) and
  `ItemTable.Pick(nodes, seed, itemLevel, rules)`. Items past Levels Below only fill nodes nothing else fits; item
  level 0 = any level. EditMode tests.

## [0.1.0] - 2026-11-24

- First version: `SpawnNode` (size class, tag query, own fill chance, yaw jitter, gizmos), `IStrewable`,
  `ItemTable` (weights, per-item limits, fill chance, size falloff, cap), `StrewPicker` (seeded, deterministic),
  `TagQuery`, `StrewRandom`. EditMode tests.
