# Concept: QualitySibling

## Definition

A **QualitySibling** is a recipe node that runs the **same recipe definition** (`IRecipe`) as
another node but at a **different assembler quality** (`IQuality`).

Two recipe nodes are QualitySiblings of each other when:
- `nodeA.BaseRecipe.Recipe == nodeB.BaseRecipe.Recipe`  — same recipe
- `nodeA.BaseRecipe.Quality != nodeB.BaseRecipe.Quality` — different assembler quality

## Example

| Node | Recipe | Assembler quality |
|------|--------|-------------------|
| A | Iron gear wheel | Normal |
| B | Iron gear wheel | Uncommon |
| C | Iron gear wheel | Rare |

A, B, and C are all QualitySiblings of each other.

## Why it matters

Factorio 2.0 quality mechanics mean a production line often runs the same recipe
simultaneously at several assembler qualities to upgrade intermediates step by step.
When wiring these nodes the user repeatedly has to connect the same supplier to every
sibling by hand. The QoL features detect and act on the sibling relationship
automatically.

## Where it lives in code

| File | Role |
|------|------|
| `Foreman/ProductionGraphView/QualitySiblings.cs` | `QualitySiblings.FindAll(graph, recipeDef)` — single lookup point; returns `(ByQuality, Duplicates)` |
| `DraggedLinkElement.cs` `EndDrag` | Uses `FindAll` for both the output-side and input-side **ShiftQualityExpand** paths |
| `ProductionGraphViewer.cs` `AddNewNode` | Uses `FindAll` (via `newQualitySiblingById`) for the new-node drop **ShiftQualityExpand** path |

## Edge cases

- **Ambiguous siblings** — two nodes with the same recipe *and* the same assembler quality
  are flagged in `Duplicates`. The auto-wiring skips them and shows a warning rather than
  guessing which one to use.
- **Quality-less items (fluids)** — when the dragged item has no quality variants,
  QualitySiblings are still expanded by iterating `ByQuality` directly, wiring the same
  item to every sibling.

## Related concepts

- [ShiftQualityExpand](ShiftQualityExpand.md) — the user gesture that triggers sibling expansion
- [SupplierPool](SupplierPool.md) — determines which nodes are considered as sources for each sibling
