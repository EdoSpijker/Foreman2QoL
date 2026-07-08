# Concept: ShiftQualityExpand

## Definition

**ShiftQualityExpand** is the flag on `DraggedLinkElement` (and the corresponding local
variable `shiftQualityExpand` in `ProductionGraphViewer.AddNewNode`) that activates
quality-sibling wiring when the user holds **Shift** while completing a link drag.

When the flag is set, a single drag gesture is expanded into *N* link operations — one per
[QualitySibling](QualitySibling.md) of the target recipe.

## User interaction

| Gesture | Effect |
|---------|--------|
| Drag output → existing recipe node (no Shift) | One direct link |
| **Shift** + drag output → existing recipe node | Link to dropped node **plus** auto-wire to every QualitySibling of that recipe |
| **Shift** + drag output → empty canvas → pick recipe | New recipe node for the dropped quality **plus** new QualitySibling nodes for every other quality |
| **Shift** + drag input → existing supplier node | Link to dragged node **plus** auto-wire that supplier to every QualitySibling consumer |

## When the flag is set

The flag can be set at two moments:
1. **Drag start** — `ProductionGraphViewer.StartLinkDrag` reads `Control.ModifierKeys`
   and sets `draggedLinkElement.ShiftQualityExpand = true` immediately.
2. **Drag end** — `DraggedLinkElement.EndDrag` checks `Control.ModifierKeys` again,
   so the user can press Shift at any point during the drag and it will still take effect.

## Code locations

| File | Location |
|------|----------|
| `DraggedLinkElement.cs` | `public bool ShiftQualityExpand { get; set; }` — property |
| `ProductionGraphViewer.cs` `StartLinkDrag` | Sets the flag at drag start |
| `DraggedLinkElement.cs` `EndDrag` (line ~118) | Sets the flag again at drag end (allows late Shift press) |
| `DraggedLinkElement.cs` `EndDrag` output block | Consumes the flag; calls `QualitySiblings.FindAll` |
| `DraggedLinkElement.cs` `EndDrag` input block | Consumes the flag; calls `QualitySiblings.FindAll` |
| `ProductionGraphViewer.cs` `AddNewNode` | Local `shiftQualityExpand`; consumed in `NodeType.Recipe` case |

## Interaction with Shift axis-lock

The global `KeyDown`/`KeyUp` handlers in `ProductionGraphViewer` also use Shift to lock
movement to a single axis. To prevent that from interfering with link dragging, the axis-lock
code is guarded: it only fires when `draggedLinkElement == null`.

## Related concepts

- [QualitySibling](QualitySibling.md) — what gets expanded
- [SupplierPool](SupplierPool.md) — which suppliers are wired to each sibling
- [MultiSelectPassthrough](MultiSelectPassthrough.md) — how multiple selected suppliers are merged per quality group
