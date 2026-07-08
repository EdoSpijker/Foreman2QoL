# Concept: Interaction

This file covers the interaction-model concepts: `DragOperation`, `StartConnectionType`,
`NewNodeType`, and `LockDragToAxis`.

---

## DragOperation

```csharp
private enum DragOperation { None, Item, Selection, DrawShape }
```

Tracks the kind of drag currently in progress inside `ProductionGraphViewer`.

| Value | Active when |
|-------|-------------|
| `None` | No drag |
| `Item` | Dragging a node or a link (`draggedLinkElement != null` or node move) |
| `Selection` | Rubber-band lasso selection |
| `DrawShape` | Drawing an annotation shape |

Only one operation can be active at a time. The viewer checks `currentDragOperation`
before responding to `MouseMove` and `MouseUp`.

File: `Foreman/ProductionGraphView/ProductionGraphViewer.cs`

---

## StartConnectionType (LinkType)

```csharp
public enum LinkType { Input, Output }
```

When a link drag begins, `DraggedLinkElement.StartConnectionType` records whether it
started from an **Output** tab (the dragged node is a supplier) or an **Input** tab (the
dragged node is a consumer). This determines:

- The directionality of the new link
- Which side of `ShiftQualityExpand` logic fires (output-side vs input-side)
- Whether a dropped new node is a `Consumer` or `Supplier`

```csharp
public LinkType StartConnectionType { get; private set; }
```

File: `Foreman/ProductionGraphView/Elements/DraggedLinkElement.cs`  
Enum: `Foreman/Models/ProductionGraph.cs`

---

## NewNodeType

```csharp
public enum NewNodeType { Disconnected, Supplier, Consumer }
```

Describes the intended role of a node that is about to be created from a drag-to-empty-canvas
gesture.

| Value | Meaning |
|-------|---------|
| `Disconnected` | Node placed freely with no link (e.g. from the Add Item button) |
| `Consumer` | Node will consume the dragged item — i.e. dragged from an output tab |
| `Supplier` | Node will supply the dragged item — i.e. dragged from an input tab |

Used in `ProductionGraphViewer.AddNewNode` to configure the recipe chooser and to know
which end of `FinalizeNodePosition` to wire.

File: `Foreman/ProductionGraphView/ProductionGraphViewer.cs` (enum declaration)

---

## LockDragToAxis

`GridManager.LockDragToAxis` is a boolean flag that, when `true`, constrains a node being
dragged to move along only one axis (horizontal or vertical), whichever the user moves
more.

Activated by holding **Shift** during a node drag. The locked axis is drawn in red on the
canvas (`lockedAxisPen`).

```csharp
public bool LockDragToAxis { get; set; }  // in GridManager
```

**Conflict with ShiftQualityExpand:** Both LockDragToAxis and ShiftQualityExpand are
activated by the Shift key. To prevent the axis-lock from firing when the user is
shift-dragging a *link*, the `KeyDown`/`KeyUp` handlers in `ProductionGraphViewer`
guard the axis-lock:

```csharp
// Only activate axis-lock when NOT dragging a link
if (draggedLinkElement == null)
    Grid.LockDragToAxis = true;
```

Files:
- `Foreman/ProductionGraphView/GridManager.cs` (`LockDragToAxis` property)
- `Foreman/ProductionGraphView/ProductionGraphViewer.cs` (`KeyDown`/`KeyUp` handlers)

---

## Related concepts

- [ShiftQualityExpand](ShiftQualityExpand.md) — shares the Shift key with LockDragToAxis
- [DraggedLinkElement](Link.md) — owns StartConnectionType and drives EndDrag
- [SupplierPool](SupplierPool.md) — built from SelectedNodes during an Item drag
- [MultiSelectPassthrough](MultiSelectPassthrough.md) — triggered during Item drag
