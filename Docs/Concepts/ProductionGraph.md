# Concept: ProductionGraph

## Definition

The **ProductionGraph** is the central data model of Foreman. It owns the complete set of
nodes and links that describe a production chain, runs the linear-programming solver, and is
the single source of truth for all production rate calculations.

## Responsibilities

- Stores all `BaseNode` instances (`nodes`) and all `NodeLink` instances (`nodeLinks`)
- Exposes mutating factory methods: `CreateRecipeNode`, `CreateSupplierNode`,
  `CreateConsumerNode`, `CreatePassthroughNode`, `CreateSpoilNode`, `CreatePlantNode`,
  `CreateLink`
- Fires events (`NodeAdded`, `NodeDeleted`, `LinkAdded`, `LinkDeleted`,
  `NodeValuesUpdated`, `GraphCleared`) so the view layer stays in sync
- Owns global graph settings: `DefaultNodeDirection`, `SelectedRateUnit`,
  `PullOutputNodes`, `LowPriorityPower`, `EnableExtraProductivityForNonMiners`
- Owns selector strategies: `AssemblerSelector`, `ModuleSelector`, `FuelSelector`

## Key methods (public surface)

```csharp
// Creating nodes
BaseNode CreateRecipeNode(RecipeQualityPair recipe, Point location);
BaseNode CreateSupplierNode(ItemQualityPair item, Point location);
// ... etc.

// Creating links — validates supplier.Outputs and consumer.Inputs; Trace.Fail on mismatch
NodeLink CreateLink(BaseNode supplier, BaseNode consumer, ItemQualityPair item);

// Solving
void UpdateNodeValues();          // run solver + propagate rates
void UpdateNodeStates(bool full); // recompute Clean/Error/Warning flags
```

## Rate units

`RateUnit` scales all displayed rates (per second, per minute, etc.).
`GetRateMultipler()` returns the active multiplier; all node `ActualRate`/`DesiredRate`
values multiply by this before display.

## File location

`Foreman/Models/ProductionGraph.cs`

## Related concepts

- [Node](Node.md) — individual production steps stored by the graph
- [Link](Link.md) — directed connections between nodes
- [ProductionGraphSession](ProductionGraphSession.md) — bridges graph to the view layer
- [IProductionGraphEditor](IProductionGraphEditor.md) — safe write interface for the UI
