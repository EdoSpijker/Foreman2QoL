# Concept: MultiSelectPassthrough

## Definition

A **MultiSelectPassthrough** is a `PassthroughNode` that is automatically inserted
between a group of selected supplier nodes and a single consumer node when two or more
suppliers in the [SupplierPool](SupplierPool.md) produce the same item.

Without a passthrough, each supplier would need its own direct link to the consumer,
cluttering the graph. The passthrough merges all those flows into a single connection
on the consumer side.

## When it is created

A MultiSelectPassthrough is created whenever the contributor count for a given
item-quality group is **≥ 2**:

```csharp
if (contributors.Count >= 2) {
    NodeId passthroughId = Session.Editor.CreatePassthroughNode(linkItem, midpoint);
    foreach (BaseNodeElement supplier in contributors)
        Session.Editor.CreateLink(supplier.ViewModel.Id, passthroughId, linkItem);
    Session.Editor.CreateLink(passthroughId, consumerNodeId, linkItem);
} else {
    Session.Editor.CreateLink(contributors[0].ViewModel.Id, consumerNodeId, linkItem);
}
```

## Placement

The passthrough is placed at the **midpoint** between the contributor centroid and the
consumer node's position, so each per-quality passthrough naturally lands at a different
canvas location with no manual offset needed.

## Applies to

| Scenario | Passthrough created? |
|----------|----------------------|
| Single output drag, 1 supplier selected | No — direct link |
| **Multi-select** output drag, ≥2 nodes output the same item | **Yes** |
| [ShiftQualityExpand](ShiftQualityExpand.md) with ≥2 suppliers per quality group | **Yes** (one passthrough per quality group) |
| Right-click "Rewire inputs through passthrough" with ≥2 suppliers | **Yes** — see [RewireInputsThroughPassthrough](RewireInputsThroughPassthrough.md) |

## Relationship to ShiftQualityExpand

When [ShiftQualityExpand](ShiftQualityExpand.md) is active, it suppresses the
automatic MultiSelectPassthrough that `FinalizeNodePosition` would normally insert for
the primary dropped node. The ShiftQualityExpand wiring loop then creates its own
passthroughs — one per quality group — so that each quality gets exactly one correctly
placed passthrough.

## Code locations

| File | Location |
|------|----------|
| `DraggedLinkElement.cs` `EndDrag` output block | `multiSelectPassthroughApplied` path, link-2-nodes |
| `DraggedLinkElement.cs` `EndDrag` input block | `contributingConsumers.Count > 1` branch |
| `DraggedLinkElement.cs` `EndDrag` ShiftQualityExpand block | Per-sibling `contributors.Count >= 2` branch |
| `ProductionGraphViewer.cs` `FinalizeNodePosition` | `contributingSuppliers.Count > 1` and `contributingConsumers.Count > 1` |
| `ProductionGraphViewer.cs` `AddNewNode` shift block | Per-sibling `contributors.Count >= 2` branch |
| `ItemTabElement.cs` `RewireInputGroup` | Passthrough midway between avg supplier and avg consumer |

## Related concepts

- [SupplierPool](SupplierPool.md) — defines which nodes are contributors
- [ShiftQualityExpand](ShiftQualityExpand.md) — triggers per-quality-group passthroughs
- [RewireInputsThroughPassthrough](RewireInputsThroughPassthrough.md) — right-click equivalent
