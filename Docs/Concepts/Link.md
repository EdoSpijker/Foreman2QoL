# Concept: Link

## Definition

A **Link** (class `NodeLink`) is a directed connection in the production graph that carries
a specific `ItemQualityPair` from one node's output to another node's input.

Links are the **edges** of the graph. The graph is a directed acyclic graph (with respect
to material flow); cycles are not meaningful for the solver.

## Structure

```csharp
public class NodeLink {
    public BaseNode SupplierNode { get; }  // source node
    public BaseNode ConsumerNode { get; }  // destination node
    public ItemQualityPair Item { get; }   // what flows along this link
    public double Throughput { get; }      // solver-computed flow rate (scaled by RateUnit)
    public bool IsValid { get; }           // temperature/compatibility check at creation
}
```

## Creation rules

`ProductionGraph.CreateLink` validates before creating:

```csharp
if (!nodes.Contains(supplier) || !nodes.Contains(consumer)
    || !supplier.Outputs.Contains(item) || !consumer.Inputs.Contains(item))
    Trace.Fail("Node link creation called with invalid parameters!");
```

All code that creates links must therefore ensure:
1. Both nodes are already registered in the graph.
2. The supplier's `Outputs` contains exactly the `ItemQualityPair` being linked.
3. The consumer's `Inputs` contains exactly the same `ItemQualityPair`.

Violating any of these causes a `Trace.Fail` (critical error in debug builds).

## Uniqueness

If a link between the same supplier, consumer, and item already exists, `CreateLink`
returns the existing link rather than creating a duplicate.

## Validity

`IsValid` is set once at construction via `LinkChecker.IsPossibleConnection`. It checks
temperature ranges for fluid ingredients and products. An invalid link is still stored in
the graph but causes an `InvalidLinks` error on the affected nodes.

## File locations

| Class | File |
|-------|------|
| `NodeLink` | `Foreman/Models/Nodes/NodeLink.cs` |
| `ProductionGraph.CreateLink` | `Foreman/Models/ProductionGraph.cs` line 186 |
| `LinkChecker` | `Foreman/Models/LinkChecker.cs` |
| `LinkElement` | `Foreman/ProductionGraphView/Elements/LinkElement.cs` |
| `DraggedLinkElement` | `Foreman/ProductionGraphView/Elements/DraggedLinkElement.cs` |

## Related concepts

- [Node](Node.md) — the endpoints of a link
- [ItemQualityPair](ItemQualityPair.md) — the typed item a link carries
- [LinkId](NodeId.md) — view-layer identifier for a link
- [DraggedLinkElement](DraggedLinkElement.md) — temporary visual during link drag
