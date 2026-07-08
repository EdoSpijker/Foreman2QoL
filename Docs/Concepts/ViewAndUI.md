# Concept: View & UI

This file covers the visual layer that sits on top of the graph model: the viewer control,
node and link elements, item tabs, LOD system, drawing styles, grid, and viewport.

---

## ProductionGraphViewer

The **ProductionGraphViewer** is the main `UserControl` that renders the entire graph and
handles all mouse/keyboard interaction. It is the top-level owner of the view-layer
session, grid, and all visual elements.

Key responsibilities:
- Maintains `nodeElements` (list of `BaseNodeElement`) and `linkElements` (list of
  `LinkElement`), and corresponding `NodeElementDictionary` / `LinkElementDictionary`
  keyed by `NodeId` / `LinkId`
- Translates mouse events to graph-space coordinates and dispatches them to hit-tested
  elements
- Manages the active `DragOperation` (None, Item, Selection, DrawShape)
- Owns `selectedNodes` (the multi-select set)
- Drives the `DraggedLinkElement` lifecycle (`StartLinkDrag`, `DisposeLinkDrag`)
- Exposes `ViewScale` (zoom) and `ViewOffset` (pan)
- Calls `Graph.UpdateNodeValues()` and `Graph.UpdateNodeStates()` after mutations

File: `Foreman/ProductionGraphView/ProductionGraphViewer.cs`

---

## BaseNodeElement

The **BaseNodeElement** is the visual representation of a single node on the canvas. Each
`BaseNode` in the graph has exactly one corresponding `BaseNodeElement` registered in
`NodeElementDictionary`.

Key responsibilities:
- `ContainsPoint` / `GetBounds` — hit-testing for mouse events
- `Paint` — draws the node body, assembler icon, modules, rate text (LOD-dependent)
- `MouseDown` / `MouseUp` / `MouseMoved` — start node drag, open right-click menu
- Hosts child `ItemTabElement` instances for each input and output slot

Subclasses: `RecipeNodeElement`, `SupplierNodeElement`, `ConsumerNodeElement`,
`PassthroughNodeElement`, `SpoilNodeElement`, `PlantNodeElement`

File: `Foreman/ProductionGraphView/Elements/BaseNodeElement.cs`

---

## LinkElement / DraggedLinkElement

A **LinkElement** draws a permanent bezier curve between two `BaseNodeElement` instances,
coloured by flow state.

A **DraggedLinkElement** is a temporary floating link drawn while the user holds down the
mouse button after clicking an `ItemTabElement`. It follows the cursor until dropped on a
target node or empty canvas. It also owns the `ShiftQualityExpand` flag and the
`EndDrag` logic.

Files:
- `Foreman/ProductionGraphView/Elements/LinkElement.cs`
- `Foreman/ProductionGraphView/Elements/DraggedLinkElement.cs`

---

## ItemTabElement

An **ItemTabElement** is the small icon tab on the edge of a node body representing one
input or output item slot. Dragging from it starts a link drag. Right-clicking opens a
context menu with connection management options.

```csharp
public ItemQualityPair Item { get; }   // which item this tab represents
public LinkType LinkType { get; }      // Input or Output
```

Right-click menu options:
- **Delete connections** — removes all links on this tab
- **Rewire inputs through passthrough** (input tabs only) — see
  [RewireInputsThroughPassthrough](RewireInputsThroughPassthrough.md)

File: `Foreman/ProductionGraphView/Elements/ItemTabElement.cs`

---

## LOD (Level of Detail)

```csharp
public enum LOD { Low, Medium, High }
```

| Level | What is drawn |
|-------|---------------|
| `Low` | Node box + item/recipe name only |
| `Medium` | + Assembler icon, beacon count, module slots |
| `High` | + Assembler speed %, productivity %, rate values |

LOD is set globally on `ProductionGraphViewer.LevelOfDetail`. `NodeCountForSimpleView`
can also force a simpler drawing mode when the node count is high.

File: `Foreman/ProductionGraphView/ProductionGraphViewer.cs` (enum declaration)

---

## NodeDrawingStyle

```csharp
public enum NodeDrawingStyle { Regular, PrintStyle, Simple, IconsOnly }
```

| Style | Usage |
|-------|-------|
| `Regular` | Normal interactive view |
| `PrintStyle` | Adjustments for image export (sharper text, no selection highlights) |
| `Simple` | Only node boxes and link lines — used when zoomed far out |
| `IconsOnly` | Node replaced by a single item icon — used at very small zoom |

File: `Foreman/ProductionGraphView/ProductionGraphViewer.cs` (enum declaration)

---

## GridManager

The **GridManager** manages the snap grid. It is owned by `ProductionGraphViewer` as
`Grid`.

Key properties:
```csharp
bool ShowGrid              // draw grid lines
bool ShowZeroAxis          // draw X=0 and Y=0 axis lines
int CurrentGridUnit        // minor grid spacing in graph pixels
int CurrentMajorGridUnit   // major grid spacing
bool LockDragToAxis        // constrain node drag to one axis (Shift)
Point DragOrigin           // start point of the current drag (for axis lock)
```

`AlignToGrid(point)` snaps a point to the nearest grid intersection.

File: `Foreman/ProductionGraphView/GridManager.cs`

---

## ViewScale / ViewOffset

```csharp
float ViewScale { get; }    // current zoom factor (1.0 = 100%)
Point ViewOffset { get; }   // pan offset in graph coordinates
```

These define the viewport transformation. `GraphToScreen` and `ScreenToGraph`
on `ProductionGraphViewer` convert between the two coordinate spaces.

File: `Foreman/ProductionGraphView/ProductionGraphViewer.cs`

---

## SelectedNodes

```csharp
public IReadOnlyCollection<BaseNodeElement> SelectedNodes { get; }
```

The set of nodes currently highlighted. Populated by single-click selection or by
lasso-dragging. Used by:
- [SupplierPool](SupplierPool.md) — determines which nodes contribute to a shift-drag
- [MultiSelectPassthrough](MultiSelectPassthrough.md) — merges ≥2 selected suppliers
- [RewireInputsThroughPassthrough](RewireInputsThroughPassthrough.md) — expands rewire scope

File: `Foreman/ProductionGraphView/ProductionGraphViewer.cs`

---

## Related concepts

- [Node](Node.md) — the domain objects that elements represent
- [Link](Link.md) — the domain objects that link elements represent
- [ShiftQualityExpand](ShiftQualityExpand.md) — gesture handled by DraggedLinkElement
- [GridManager / LockDragToAxis](Interaction.md) — axis-lock during node drag
