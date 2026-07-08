# Concept: RewireInputsThroughPassthrough

## Definition

**RewireInputsThroughPassthrough** is a right-click action on an **input tab** of a recipe
node. It takes all existing incoming links for that item, removes them, and replaces them
with a single `PassthroughNode` that merges all the original suppliers and fans out to all
the original consumers.

Before rewire:
```
Supplier A ──────────────────► Consumer X
Supplier B ──────────────────► Consumer X
```

After rewire:
```
Supplier A ──► [Passthrough] ──► Consumer X
Supplier B ──►
```

This tidies up the graph when multiple suppliers all feed the same input independently.

## How to trigger it

1. Right-click any **input tab** on a recipe node.
2. Select **"Rewire inputs through passthrough"** from the context menu.
   - The option is **disabled** if the input tab has fewer than 2 incoming links
     (nothing to merge).

## Variants

### Shift + right-click — Expand to QualitySiblings

Holding **Shift** while right-clicking changes the action to
**"Rewire all quality inputs through passthroughs"**.

Instead of rewiring only the clicked item, it rewires every input that shares the same
base `IItem` as the clicked tab — i.e. every [QualitySibling](QualitySibling.md) quality
variant of that item on the same node.

### Multi-select

If two or more nodes are **selected** and the right-clicked node is among them, the
consumers list expands to cover all selected nodes that accept the same item. All their
incoming links are merged into one shared passthrough.

Combining multi-select with Shift processes all item-quality variants across all selected
nodes simultaneously.

## Passthrough placement

The passthrough is placed at the **midpoint** between:
- The average location of all distinct **supplier** nodes
- The average location of all **consumer** nodes

The point is snapped to the grid if the grid is active.

## Eligibility check

The menu item is **enabled** only when at least one item in `itemsToProcess` has ≥ 2
incoming links on the relevant consumers. Checking this prevents the menu item from
appearing grayed-out when it would be a no-op.

## Code locations

| File | Method | Role |
|------|--------|------|
| `ItemTabElement.cs` `OnInputTabRightClick` | Entry point; delegates to `AddRewireInputsItem` |
| `ItemTabElement.cs` `AddRewireInputsItem` | Builds `itemsToProcess`, checks eligibility, creates menu item |
| `ItemTabElement.cs` `GetRewireConsumers` | Returns consumer node list (single node or multi-select) |
| `ItemTabElement.cs` `RewireInputGroup` | Core logic: delete old links, create passthrough, recreate links |

## Related concepts

- [MultiSelectPassthrough](MultiSelectPassthrough.md) — the passthrough type being created
- [QualitySibling](QualitySibling.md) — expanded set of items when Shift is held
- [ShiftQualityExpand](ShiftQualityExpand.md) — the drag-based equivalent
