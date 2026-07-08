# Concept: SupplierPool

## Definition

The **SupplierPool** is the set of node elements that are treated as candidate suppliers
during a shift-quality-expand drag operation.

Its contents depend on whether the drag originates from a **multi-select**:

| Situation | SupplierPool |
|-----------|--------------|
| Only the dragged node is selected (or nothing is selected) | `{ SupplierElement }` — just the single dragged node |
| Two or more nodes are selected **and** the dragged node is among them | All nodes in `graphViewer.SelectedNodes` |

```csharp
// From DraggedLinkElement.EndDrag:
IEnumerable<BaseNodeElement> supplierPool =
    multiSelect ? graphViewer.SelectedNodes
                : (IEnumerable<BaseNodeElement>)[SupplierElement];
```

## Role in quality expansion

When [ShiftQualityExpand](ShiftQualityExpand.md) is active, the code iterates the
SupplierPool to:

1. **Collect item-quality groups** — all distinct item qualities produced by any node in
   the pool for the dragged item. This determines which [QualitySiblings](QualitySibling.md)
   need to be wired (or created).
2. **Find contributors per sibling** — for each target quality, the subset of pool nodes
   that actually outputs that item quality. A single contributor means a direct link;
   two or more means a [MultiSelectPassthrough](MultiSelectPassthrough.md) is inserted.

## Example

Three selected nodes: Normal assembler (outputs iron-plate/Normal), Uncommon assembler
(outputs iron-plate/Uncommon), Rare assembler (outputs iron-plate/Rare).

SupplierPool = all three.

- Item qualities collected: `{Normal, Uncommon, Rare}`
- Contributors for `iron-plate/Uncommon` = `[Uncommon assembler]` → direct link
- Contributors for `iron-plate/Rare` = `[Rare assembler]` → direct link

If there were two Rare assemblers selected, contributors would have count ≥ 2 → passthrough.

## Code locations

| File | Variable name |
|------|---------------|
| `DraggedLinkElement.cs` `EndDrag` output/input blocks | `supplierPool` |
| `ProductionGraphViewer.cs` `AddNewNode` shift block | `supplierPool` |

## Related concepts

- [ShiftQualityExpand](ShiftQualityExpand.md) — activates pool-based wiring
- [MultiSelectPassthrough](MultiSelectPassthrough.md) — used when pool has ≥2 contributors for one quality
- [QualitySibling](QualitySibling.md) — the consumer nodes that the pool wires into
