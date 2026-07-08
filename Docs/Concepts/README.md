# Foreman2 Concepts — Index

This folder documents every named concept used in the Foreman2 QoL codebase
(branch `qol_testing`). Each file explains the definition, structure, code locations,
and relationships to other concepts.

---

## Graph Structure

| Concept | One-line summary | File |
|---------|-----------------|------|
| [ProductionGraph](ProductionGraph.md) | Central data model; owns all nodes, links, and the solver | `Models/ProductionGraph.cs` |
| [Node](Node.md) | A single production step; base class for all six node types | `Models/Nodes/BaseNode.cs` |
| [Link](Link.md) | A directed connection between two nodes carrying an ItemQualityPair | `Models/Nodes/NodeLink.cs` |

---

## Item & Recipe Data

| Concept | One-line summary | File |
|---------|-----------------|------|
| [Item & Recipe Data](ItemAndRecipeData.md) | IItem, IRecipe, IQuality, and all QualityPair structs | `DataCaching/DataTypes/` + `Models/QualityPairs.cs` |

Covered in that file: `IItem`, `IRecipe`, `IQuality`, `ItemQualityPair`,
`RecipeQualityPair`, `AssemblerQualityPair`, `ModuleQualityPair`, `BeaconQualityPair`,
`IAssembler`, `IModule`, `IBeacon`.

---

## Node Properties

| Concept | One-line summary | File |
|---------|-----------------|------|
| [Node Properties](NodeProperties.md) | NodeDirection, NodeState, RateType, KeyNode, ActualRate/DesiredRate | `Models/Nodes/BaseNode.cs` |

---

## View & UI

| Concept | One-line summary | File |
|---------|-----------------|------|
| [View & UI](ViewAndUI.md) | ProductionGraphViewer, BaseNodeElement, LinkElement, ItemTabElement, LOD, DrawingStyle, GridManager, ViewScale/ViewOffset, SelectedNodes | `ProductionGraphView/` |

---

## Session & Editor

| Concept | One-line summary | File |
|---------|-----------------|------|
| [Session & Editor](SessionAndEditor.md) | ProductionGraphSession, IProductionGraphEditor, NodeId/LinkId, Controllers | `Graph/` |

---

## Interaction

| Concept | One-line summary | File |
|---------|-----------------|------|
| [Interaction](Interaction.md) | DragOperation, StartConnectionType (LinkType), NewNodeType, LockDragToAxis | `ProductionGraphViewer.cs` + `GridManager.cs` |

---

## QoL Features (branch `qol_testing`)

| Concept | One-line summary | File |
|---------|-----------------|------|
| [QualitySibling](QualitySibling.md) | A recipe node running the same recipe but at a different assembler quality | `ProductionGraphView/QualitySiblings.cs` |
| [ShiftQualityExpand](ShiftQualityExpand.md) | Holding Shift during a link drag to auto-wire all QualitySiblings at once | `DraggedLinkElement.cs` + `ProductionGraphViewer.cs` |
| [SupplierPool](SupplierPool.md) | The set of supplier nodes considered as sources in a shift-quality or multi-select drag | `DraggedLinkElement.cs` + `ProductionGraphViewer.cs` |
| [MultiSelectPassthrough](MultiSelectPassthrough.md) | Auto-inserted passthrough that merges ≥2 selected suppliers into one consumer connection | `DraggedLinkElement.cs` + `ProductionGraphViewer.cs` |
| [RewireInputsThroughPassthrough](RewireInputsThroughPassthrough.md) | Right-click action to retroactively merge existing incoming links behind a passthrough | `ItemTabElement.cs` |

---

## How the QoL concepts relate

```
User holds Shift + drags output link
         │
         ▼
  ShiftQualityExpand = true
         │
         ├─── QualitySiblings.FindAll  →  map of assembler-quality → NodeId
         │
         ├─── SupplierPool  ←  SelectedNodes (if multi-select)
         │
         └─── for each QualitySibling:
                  contributors = pool nodes that output the right item
                  │
                  ├── count == 1  →  direct link
                  └── count >= 2  →  MultiSelectPassthrough


User right-clicks input tab → "Rewire inputs through passthrough"
         │
         ├── Shift held    →  expand to all QualitySiblings of same IItem
         ├── multi-select  →  expand consumers to all selected nodes
         └── RewireInputGroup: delete old links, insert passthrough, rewire
```

---

## Key source files

| File | Primary concept(s) |
|------|--------------------|
| `Foreman/Models/ProductionGraph.cs` | ProductionGraph |
| `Foreman/Models/Nodes/BaseNode.cs` | Node, NodeProperties |
| `Foreman/Models/Nodes/NodeLink.cs` | Link |
| `Foreman/Models/QualityPairs.cs` | ItemQualityPair, RecipeQualityPair, AssemblerQualityPair, … |
| `Foreman/Graph/ProductionGraphSession.cs` | ProductionGraphSession |
| `Foreman/Graph/ProductionGraphEditor.cs` | IProductionGraphEditor |
| `Foreman/Graph/GraphIds.cs` | NodeId, LinkId |
| `Foreman/ProductionGraphView/ProductionGraphViewer.cs` | ProductionGraphViewer, DragOperation, NewNodeType, SelectedNodes, ShiftQualityExpand (new-node path) |
| `Foreman/ProductionGraphView/GridManager.cs` | GridManager, LockDragToAxis |
| `Foreman/ProductionGraphView/QualitySiblings.cs` | QualitySibling lookup helper |
| `Foreman/ProductionGraphView/Elements/DraggedLinkElement.cs` | ShiftQualityExpand, SupplierPool, MultiSelectPassthrough |
| `Foreman/ProductionGraphView/Elements/ItemTabElement.cs` | RewireInputsThroughPassthrough |
| `Foreman/ProductionGraphView/Elements/BaseNodeElement.cs` | BaseNodeElement |
