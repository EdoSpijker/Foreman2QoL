# Concept: Node Properties

This file covers the small property concepts that every node carries:
`NodeDirection`, `NodeState`, `RateType`, `KeyNode`, `ActualRate`, and `DesiredRate`.

---

## NodeDirection

```csharp
public enum NodeDirection { Up, Down }
```

Controls which visual side inputs and outputs appear on. When `Up`, input tabs are at the
top and output tabs are at the bottom (the node "faces up"). When `Down`, they are
reversed.

The graph has a `DefaultNodeDirection`. Individual nodes can override it.
`SmartNodeDirection` in `ProductionGraphViewer` auto-assigns direction based on the
spatial relationship between a newly created node and the node it was dragged from.

File: `Foreman/Models/Nodes/BaseNode.cs` (enum in `BaseNode.cs` header)

---

## NodeState

```csharp
public enum NodeState { Clean, MissingLink, Warning, Error }
```

| State | Meaning |
|-------|---------|
| `Clean` | Node is fully connected and error-free |
| `MissingLink` | At least one input or output slot has no link |
| `Warning` | Configuration issue that doesn't block solving (e.g. disabled recipe) |
| `Error` | Blocking configuration issue (e.g. missing assembler, invalid link) |

Computed by `BaseNode.GetUpdatedState()` and stored as `NodeState`. The viewer
colours nodes differently based on state.

File: `Foreman/Models/Nodes/BaseNode.cs`

---

## RateType

```csharp
public enum RateType { Auto, Manual }
```

| Value | Behaviour |
|-------|-----------|
| `Auto` | The solver calculates `ActualRate` freely based on graph constraints |
| `Manual` | The user has set `DesiredRate`; the solver treats this as a fixed constraint |

File: `Foreman/Models/Nodes/BaseNode.cs`

---

## KeyNode

A boolean flag (`BaseNode.KeyNode`) that marks a node as a goal node — something the
graph is trying to produce. The solver maximises flow toward key nodes when
`PullOutputNodes` is enabled.

Toggled via the node's right-click menu. Displayed as a star or border highlight.

File: `Foreman/Models/Nodes/BaseNode.cs`

---

## ActualRate / DesiredRate

```csharp
double ActualRate  { get; }        // what the solver says this node can achieve
double DesiredRate { get; set; }   // what the user wants (only meaningful when Manual)
```

Both are scaled by `ProductionGraph.GetRateMultipler()` (the selected `RateUnit`) before
being surfaced through the view model or displayed in the UI.

The raw per-second values are `ActualRatePerSec` and `DesiredRatePerSec`.

The concrete meaning of "rate" varies by node type:
- **Recipe node** — crafts per unit time (→ displayed as "number of assemblers" via `SetValue`)
- **Supplier / Consumer** — item flow per unit time
- **Spoil node** — rate is derived from `DesiredSetValue` (inventory slots)
- **Plant node** — rate is derived from `DesiredSetValue` (farming tiles)

File: `Foreman/Models/Nodes/BaseNode.cs`

---

## Related concepts

- [Node](Node.md) — the node types that carry these properties
- [ProductionGraph](ProductionGraph.md) — owns `DefaultNodeDirection`, `SelectedRateUnit`
- [ProductionGraphViewer](ProductionGraphViewer.md) — `SmartNodeDirection`, LOD display
