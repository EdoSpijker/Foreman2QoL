# Concept: Node

## Definition

A **Node** is a single unit in the production graph. It represents one step (or endpoint)
in a production chain: consuming some items and/or producing others. Every node type
inherits from `BaseNode`.

## Node types

| Type | Class | `NodeType` enum | Description |
|------|-------|-----------------|-------------|
| Recipe | `RecipeNode` | `Recipe` | Runs a crafting recipe in an assembler |
| Supplier | `SupplierNode` | `Supplier` | External source that injects an item into the graph |
| Consumer | `ConsumerNode` | `Consumer` | External sink that removes an item from the graph |
| Passthrough | `PassthroughNode` | `Passthrough` | Forwards an item unchanged; used to merge or split flows |
| Spoil | `SpoilNode` | `Spoil` | Models item spoilage: one item decays into another |
| Plant | `PlantNode` | `Plant` | Models a farming/planting process |

## Common properties (BaseNode)

```csharp
int NodeID { get; }                  // stable integer identity within the graph
Point Location { get; set; }         // canvas position
NodeDirection NodeDirection { get; } // Up or Down
RateType RateType { get; }           // Auto or Manual
double ActualRate { get; }           // solver result × rate multiplier
double DesiredRate { get; set; }     // user-set manual target
bool KeyNode { get; }                // marks this as a goal node for the solver
NodeState State { get; }             // Clean / MissingLink / Warning / Error

IEnumerable<ItemQualityPair> Inputs  { get; } // abstract — items consumed
IEnumerable<ItemQualityPair> Outputs { get; } // abstract — items produced
```

## Validation

Each node type defines a bitfield `Errors` and `Warnings` enum. `GetUpdatedState()`
evaluates them and returns the appropriate `NodeState`. The graph calls this during
`UpdateNodeStates`.

## File locations

| Class | File |
|-------|------|
| `BaseNode` | `Foreman/Models/Nodes/BaseNode.cs` |
| `RecipeNode` | `Foreman/Models/Nodes/RecipeNode.cs` |
| `SupplierNode` | `Foreman/Models/Nodes/SupplierNode.cs` |
| `ConsumerNode` | `Foreman/Models/Nodes/ConsumerNode.cs` |
| `PassthroughNode` | `Foreman/Models/Nodes/PassthroughNode.cs` |
| `SpoilNode` | `Foreman/Models/Nodes/SpoilNode.cs` |
| `PlantNode` | `Foreman/Models/Nodes/PlantNode.cs` |

## Related concepts

- [Link](Link.md) — connects two nodes
- [ItemQualityPair](ItemQualityPair.md) — the typed item flowing through Inputs/Outputs
- [NodeId](NodeId.md) — view-layer identifier used instead of the raw integer `NodeID`
- [BaseNodeElement](BaseNodeElement.md) — visual representation of a node on the canvas
- [NodeState / RateType / NodeDirection](NodeProperties.md) — node property concepts
