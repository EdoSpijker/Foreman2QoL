# Concept: Session & Editor

This file covers the architectural layer between the raw `ProductionGraph` model and the
view: `ProductionGraphSession`, `IProductionGraphEditor`, `NodeId`/`LinkId`, and
`BaseNodeController`.

---

## ProductionGraphSession

The **ProductionGraphSession** bridges the raw `ProductionGraph` model and the view layer.
It attaches to the graph's events and keeps a `GraphViewModel` (the view-facing read model)
in sync with the domain model.

```csharp
public sealed class ProductionGraphSession {
    public ProductionGraph Graph { get; }          // raw domain model
    public IGraphViewModel View { get; }           // read-only view model
    public IProductionGraphEditor Editor { get; }  // write interface
}
```

It also maintains a `GraphEntityRegistry` that maps `NodeId`/`LinkId` ↔
`BaseNode`/`NodeLink` domain objects, and fires view events:
`NodeViewModelAdded`, `NodeViewModelRemoved`, `LinkViewModelAdded`, `LinkViewModelRemoved`.

The viewer calls `Session.Attach()` when loading a graph and `Session.Detach()` before
replacing it.

File: `Foreman/Graph/ProductionGraphSession.cs`

---

## IProductionGraphEditor

The **IProductionGraphEditor** is the write interface for making changes to the graph.
All QoL drag features go through this interface. It:
- Calls `ProductionGraph` factory methods (which register new nodes/links)
- Returns `NodeId` / `LinkId` handles instead of domain objects
- Provides `RequestNodeController(NodeId)` to get a typed controller for post-creation
  configuration

```csharp
NodeId CreateRecipeNode(RecipeQualityPair recipe, Point location);
NodeId CreatePassthroughNode(ItemQualityPair item, Point location);
LinkId CreateLink(NodeId supplierId, NodeId consumerId, ItemQualityPair item);
void   DeleteLink(LinkId id);
void   DeleteNode(NodeId id);
BaseNodeController? RequestNodeController(NodeId id);
```

File: `Foreman/Graph/ProductionGraphEditor.cs`  
Interface: `Foreman/Graph/IGraphContracts.cs` (`IProductionGraphEditor`)

---

## NodeId / LinkId

**NodeId** and **LinkId** are opaque value-type identifiers for nodes and links. They
replace raw object references in all view-layer and QoL code, keeping the view decoupled
from domain internals.

```csharp
public readonly struct NodeId(int value, uint epoch) {
    public bool IsValid => Epoch != 0;
    public static NodeId Invalid => default;
}
```

The `epoch` component ensures that a `NodeId` from a previous graph load cannot
accidentally match a node in a new graph (epoch increments on each graph clear).

`GraphEntityRegistry` is the internal two-way map that resolves `NodeId ↔ BaseNode` and
`LinkId ↔ NodeLink`.

File: `Foreman/Graph/GraphIds.cs`  
Registry: `Foreman/Graph/GraphEntityRegistry.cs`

---

## BaseNodeController / RecipeNodeController / PassthroughNodeController

**Controllers** are returned by `IProductionGraphEditor.RequestNodeController(NodeId)`.
They provide typed post-creation configuration methods without exposing the domain node
directly.

| Controller | Used for |
|------------|----------|
| `BaseNodeController` | `SetLocation(Point)`, `SetDirection(NodeDirection)` — available for all nodes |
| `RecipeNodeController` | `AutoSetAssembler()`, `AutoSetAssemblerModules()`, and full recipe configuration |
| `PassthroughNodeController` | `SetDirection(NodeDirection)` — sets the passthrough's facing |

In QoL drag code, `RequestNodeController` is called immediately after `CreatePassthroughNode`
to set its direction to match the supplier:

```csharp
if (Session.Editor.RequestNodeController(passthroughId) is PassthroughNodeController ptCtrl)
    ptCtrl.SetDirection(qualityOriginElement.ViewModel.NodeDirection);
```

Files:
- `Foreman/Models/Nodes/BaseNode.cs` (`BaseNodeController`)
- `Foreman/Models/Nodes/RecipeNode.cs` (`RecipeNodeController`)
- `Foreman/Models/Nodes/PassthroughNode.cs` (`PassthroughNodeController`)

---

## Related concepts

- [ProductionGraph](ProductionGraph.md) — the domain model that Session wraps
- [Node](Node.md) — what NodeId identifies
- [Link](Link.md) — what LinkId identifies
- [MultiSelectPassthrough](MultiSelectPassthrough.md) — uses RequestNodeController to orient passthroughs
