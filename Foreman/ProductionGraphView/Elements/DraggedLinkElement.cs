using Foreman.DataCaching.DataTypes;
using Foreman.Graph;
using Foreman.Models;
using Foreman.Models.Nodes;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Foreman.ProductionGraphView.Elements {
    public class DraggedLinkElement : BaseLinkElement {
        public override ItemQualityPair Item { get; protected set; }
        public LinkType StartConnectionType { get; private set; }
        public Point EndpointLocation { get; set; }
        public bool ShiftQualityExpand { get; set; } //if true and this is an output drag, create sibling quality recipe nodes on drop

        private bool dragEnded;
        private readonly BaseNodeElement originElement;

        public DraggedLinkElement(ProductionGraphViewer graphViewer, BaseNodeElement startNode, LinkType startConnectionType, ItemQualityPair item) : base(graphViewer) {
            if (startNode == null)
                throw new ArgumentNullException(nameof(startNode), "Cant create a dragged link element with a null startNode!");
            originElement = startNode;
            Init(startConnectionType, item);
        }
        protected DraggedLinkElement(ProductionGraphViewer graphViewer, BaseNodeElement startNode, LinkType startConnectionType, ItemQualityPair item, DraggedLinkElement masterLink) : base(graphViewer, masterLink) {
            if (startNode == null)
                throw new ArgumentNullException(nameof(startNode), "Cant create a dragged link element with a null startNode!");
            originElement = startNode;
            Init(startConnectionType, item);
        }

        private void Init(LinkType startConnectionType, ItemQualityPair item) {
            if (startConnectionType == LinkType.Input)
                ConsumerElement = originElement;
            else
                SupplierElement = originElement;

            StartConnectionType = startConnectionType;
            Item = item;

            dragEnded = false;
        }


        public override void UpdateVisibility(Rectangle graphZone, int xborder, int yborder) { Visible = true; } //always visible.

        public override void PrePaint() {
            UpdateSlaveLinks();
            foreach (DraggedLinkElement slaveLink in SubElements.Where(e => e is DraggedLinkElement))
                slaveLink.LinkWidth = this.LinkWidth;
        }

        protected override Tuple<Point, Point>? GetCurveEndpoints() {
            if (dragEnded)
                return null; //no update

            Point supplierPoint = EndpointLocation;
            Point consumerPoint = EndpointLocation;
            if (SupplierElement != null)
                supplierPoint = iconOnlyDraw ? SupplierElement.Location : SupplierElement.GetOutputLineItemTab(Item).GetConnectionPoint();
            if (ConsumerElement != null)
                consumerPoint = iconOnlyDraw ? ConsumerElement.Location : ConsumerElement.GetInputLineItemTab(Item).GetConnectionPoint();

            return new Tuple<Point, Point>(supplierPoint, consumerPoint);
        }

        protected override Tuple<NodeDirection, NodeDirection> GetEndpointDirections() {

            if (SupplierElement == null) {
                if (ConsumerElement == null)
                    return new Tuple<NodeDirection, NodeDirection>(graphViewer.Graph.DefaultNodeDirection, graphViewer.Graph.DefaultNodeDirection);

                if (myParent is DraggedLinkElement masterLinkElement) {
                    Tuple<NodeDirection, NodeDirection> masterDirections = masterLinkElement.GetEndpointDirections();
                    return masterDirections.Item2 == ConsumerElement.ViewModel.NodeDirection
                        ? masterDirections
                        : new Tuple<NodeDirection, NodeDirection>(masterLinkElement.GetEndpointDirections().Item1 == NodeDirection.Up ? NodeDirection.Down : NodeDirection.Up, ConsumerElement.ViewModel.NodeDirection);
                }

                if (!graphViewer.SmartNodeDirection)
                    return new Tuple<NodeDirection, NodeDirection>(graphViewer.Graph.DefaultNodeDirection, ConsumerElement.ViewModel.NodeDirection);

                Point consumerPoint = iconOnlyDraw ? ConsumerElement.Location : ConsumerElement.GetInputLineItemTab(Item).GetConnectionPoint();
                return (ConsumerElement.ViewModel.NodeDirection == NodeDirection.Up && consumerPoint.Y > EndpointLocation.Y) || (ConsumerElement.ViewModel.NodeDirection == NodeDirection.Down && consumerPoint.Y < EndpointLocation.Y)
                    ? new Tuple<NodeDirection, NodeDirection>(ConsumerElement.ViewModel.NodeDirection == NodeDirection.Up ? NodeDirection.Down : NodeDirection.Up, ConsumerElement.ViewModel.NodeDirection)
                    : new Tuple<NodeDirection, NodeDirection>(ConsumerElement.ViewModel.NodeDirection, ConsumerElement.ViewModel.NodeDirection);
            }
            if (ConsumerElement == null) {
                if (SupplierElement == null)
                    return new Tuple<NodeDirection, NodeDirection>(graphViewer.Graph.DefaultNodeDirection, graphViewer.Graph.DefaultNodeDirection);

                if (myParent is DraggedLinkElement masterLinkElement) {
                    Tuple<NodeDirection, NodeDirection> masterDirections = masterLinkElement.GetEndpointDirections();
                    return masterDirections.Item1 == SupplierElement.ViewModel.NodeDirection
                        ? masterDirections
                        : new Tuple<NodeDirection, NodeDirection>(SupplierElement.ViewModel.NodeDirection, masterLinkElement.GetEndpointDirections().Item2 == NodeDirection.Up ? NodeDirection.Down : NodeDirection.Up);
                }

                if (!graphViewer.SmartNodeDirection)
                    return new Tuple<NodeDirection, NodeDirection>(SupplierElement.ViewModel.NodeDirection, graphViewer.Graph.DefaultNodeDirection);

                Point supplierPoint = iconOnlyDraw ? SupplierElement.Location : SupplierElement.GetOutputLineItemTab(Item).GetConnectionPoint();
                return (SupplierElement.ViewModel.NodeDirection == NodeDirection.Up && supplierPoint.Y < EndpointLocation.Y) || (SupplierElement.ViewModel.NodeDirection == NodeDirection.Down && supplierPoint.Y > EndpointLocation.Y)
                    ? new Tuple<NodeDirection, NodeDirection>(SupplierElement.ViewModel.NodeDirection, SupplierElement.ViewModel.NodeDirection == NodeDirection.Up ? NodeDirection.Down : NodeDirection.Up)
                    : new Tuple<NodeDirection, NodeDirection>(SupplierElement.ViewModel.NodeDirection, SupplierElement.ViewModel.NodeDirection);
            }

            return new Tuple<NodeDirection, NodeDirection>(SupplierElement.ViewModel.NodeDirection, ConsumerElement.ViewModel.NodeDirection);
        }

        private void EndDrag(Point graphPoint) {
            dragEnded = true;

            // Allow shift to be held at any point during the drag, not just at the moment dragging starts.
            if ((Control.ModifierKeys & Keys.Shift) == Keys.Shift)
                ShiftQualityExpand = true;

            if (SupplierElement != null && ConsumerElement != null) //no nulls -> this is a 'link 2 nodes' operation
            {
                // ShiftQualityExpand + MultiSelectPassthrough: shift + output drag to existing recipe node with multiple selected suppliers.
                // Each item-quality group gets its own passthrough (if ≥2 contributors) or a direct link (if 1).
                // For quality-less items (fluids), QualitySibling consumer nodes are wired with the same item.
                // Missing QualitySibling consumer nodes for item-quality groups are created on the fly.
                if (ShiftQualityExpand && StartConnectionType == LinkType.Output
                    && ConsumerElement.ViewModel is IRecipeNodeViewModel consumerRecipeVm
                    && consumerRecipeVm.BaseRecipe.Recipe is IRecipe consumerRecipeDef
                    && this.Item is { Item: IItem draggedItem, Quality: IQuality draggedQuality }) {
                    bool multiSelect = graphViewer.SelectedNodes.Count > 1 && graphViewer.SelectedNodes.Contains(SupplierElement);

                    // Collect all item-quality groups present across the supplier pool.
                    var itemQualities = new HashSet<IQuality> { draggedQuality };
                    IEnumerable<BaseNodeElement> supplierPool = multiSelect ? graphViewer.SelectedNodes : (IEnumerable<BaseNodeElement>)[SupplierElement];
                    foreach (BaseNodeElement node in supplierPool)
                        foreach (ItemQualityPair o in node.ViewModel.Outputs)
                            if (o.Item == draggedItem && o.Quality is IQuality q)
                                itemQualities.Add(q);

                    // Find all QualitySibling consumer nodes (same recipe def, different assembler quality).
                    var (qualitySiblingConsumerById, ambiguousQualitySiblings) =
                        QualitySiblings.FindAll(graphViewer.Session.View, consumerRecipeDef);

                    // Wire suppliers to the dropped consumer node and each of its QualitySiblings.
                    // For items with quality (e.g. plates): match each item-quality to the QualitySibling whose
                    //   assembler quality equals the item quality (missing siblings are created on the fly).
                    // For quality-less items (e.g. fluids): wire this.Item to every QualitySibling directly.
                    bool itemHasQualityVariants = itemQualities.Count > 1;
                    foreach (var (siblingAssemblerQuality, siblingConsumerId) in qualitySiblingConsumerById) {
                        // Determine which ItemQualityPair to link for this QualitySibling.
                        ItemQualityPair linkItem;
                        if (itemHasQualityVariants) {
                            // Only wire when a supplier outputs the item at this quality level.
                            if (!itemQualities.Contains(siblingAssemblerQuality)) continue;
                            linkItem = new ItemQualityPair(draggedItem, siblingAssemblerQuality);
                        } else {
                            // Quality-less item: all QualitySiblings accept the same item.
                            linkItem = this.Item;
                        }

                        // Resolve consumer node: use the dropped node for the dragged quality, otherwise the sibling.
                        NodeId consumerId;
                        if (siblingAssemblerQuality == consumerRecipeVm.BaseRecipe.Quality) {
                            consumerId = ConsumerElement.ViewModel.Id;
                        } else {
                            if (ambiguousQualitySiblings.Contains(siblingAssemblerQuality)) {
                                UserMessages.Show(
                                    $"Multiple QualitySibling nodes found for '{consumerRecipeDef.FriendlyName}' ({siblingAssemblerQuality.FriendlyName}). Skipping.",
                                    "Quality Expand", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                                continue;
                            }
                            consumerId = siblingConsumerId;
                        }

                        if (!graphViewer.Session.View.TryGetNode(consumerId, out INodeViewModel? sibConsumerVm) || sibConsumerVm is null) continue;
                        if (!sibConsumerVm.Inputs.Contains(linkItem)) continue;

                        // Collect suppliers that can feed this linkItem.
                        var contributors = supplierPool
                            .Where(n => n.ViewModel.Outputs.Contains(linkItem))
                            .ToList();
                        if (contributors.Count == 0) continue;

                        if (contributors.Count >= 2) {
                            // Place each passthrough at the midpoint between this quality's contributor
                            // centroid and its own consumer, so every sibling gets a unique position.
                            int suppAvgX = contributors.Sum(n => n.Location.X) / contributors.Count;
                            int suppAvgY = contributors.Sum(n => n.Location.Y) / contributors.Count;
                            Point midpoint = new Point((suppAvgX + sibConsumerVm.Location.X) / 2,
                                                        (suppAvgY + sibConsumerVm.Location.Y) / 2);
                            if (graphViewer.Grid.ShowGrid)
                                midpoint = graphViewer.Grid.AlignToGrid(midpoint);

                            NodeId passthroughId = graphViewer.Session.Editor.CreatePassthroughNode(linkItem, midpoint);
                            if (graphViewer.Session.Editor.RequestNodeController(passthroughId) is PassthroughNodeController ptController)
                                ptController.SetDirection(SupplierElement.ViewModel.NodeDirection);
                            foreach (BaseNodeElement supplier in contributors)
                                graphViewer.Session.Editor.CreateLink(supplier.ViewModel.Id, passthroughId, linkItem);
                            graphViewer.Session.Editor.CreateLink(passthroughId, consumerId, linkItem);
                        } else {
                            graphViewer.Session.Editor.CreateLink(contributors[0].ViewModel.Id, consumerId, linkItem);
                        }
                    }

                    // If a QualitySibling consumer node doesn't exist yet for a given item-quality, create it.
                    foreach (IQuality missingItemQuality in itemQualities.Where(q => q != draggedQuality && !qualitySiblingConsumerById.ContainsKey(q)).OrderBy(q => q.Level)) {
                        ItemQualityPair missingItem = new ItemQualityPair(draggedItem, missingItemQuality);
                        NodeId newSiblingId = graphViewer.Session.Editor.CreateRecipeNode(
                            new RecipeQualityPair(consumerRecipeDef, missingItemQuality),
                            new Point(ConsumerElement.Location.X + ConsumerElement.Width + 20, ConsumerElement.Location.Y));

                        if (!graphViewer.Session.View.TryGetNode(newSiblingId, out INodeViewModel? newSiblingVm) || newSiblingVm is null) continue;
                        if (!newSiblingVm.Inputs.Contains(missingItem)) continue;

                        var contributors = supplierPool.Where(n => n.ViewModel.Outputs.Contains(missingItem)).ToList();
                        if (contributors.Count == 0) continue;

                        if (contributors.Count >= 2) {
                            // Place passthrough at the midpoint between contributor centroid and the new sibling consumer.
                            int suppAvgX = contributors.Sum(n => n.Location.X) / contributors.Count;
                            int suppAvgY = contributors.Sum(n => n.Location.Y) / contributors.Count;
                            Point midpoint = new Point((suppAvgX + newSiblingVm.Location.X) / 2,
                                                        (suppAvgY + newSiblingVm.Location.Y) / 2);
                            if (graphViewer.Grid.ShowGrid) midpoint = graphViewer.Grid.AlignToGrid(midpoint);
                            NodeId passthroughId = graphViewer.Session.Editor.CreatePassthroughNode(missingItem, midpoint);
                            if (graphViewer.Session.Editor.RequestNodeController(passthroughId) is PassthroughNodeController ptController)
                                ptController.SetDirection(SupplierElement.ViewModel.NodeDirection);
                            foreach (BaseNodeElement supplier in contributors)
                                graphViewer.Session.Editor.CreateLink(supplier.ViewModel.Id, passthroughId, missingItem);
                            graphViewer.Session.Editor.CreateLink(passthroughId, newSiblingId, missingItem);
                        } else {
                            graphViewer.Session.Editor.CreateLink(contributors[0].ViewModel.Id, newSiblingId, missingItem);
                        }
                    }

                    graphViewer.Graph.UpdateNodeValues();
                    graphViewer.UpdateGraphBounds();
                    graphViewer.Invalidate();
                    graphViewer.DisposeLinkDrag();
                    return;
                }

                // Input-side shift expand: shift-drag from a recipe input tab wires the supplier to all
                // QualitySibling consumer nodes (same recipe def, every assembler quality) that accept this item.
                // Works for both quality items and quality-less items like fluids.
                if (ShiftQualityExpand && StartConnectionType == LinkType.Input
                    && ConsumerElement.ViewModel is IRecipeNodeViewModel inputConsumerRvm
                    && inputConsumerRvm.BaseRecipe.Recipe is IRecipe inputRecipeDef) {

                    // Find all QualitySibling consumer nodes for this recipe.
                    var (qualitySiblingConsumersById, ambiguousQualitySiblings) =
                        QualitySiblings.FindAll(graphViewer.Session.View, inputRecipeDef);

                    // Wire the supplier to every QualitySibling that accepts this item.
                    foreach (var (siblingAssemblerQuality, siblingConsumerId) in qualitySiblingConsumersById) {
                        if (ambiguousQualitySiblings.Contains(siblingAssemblerQuality)) {
                            UserMessages.Show(
                                $"Multiple QualitySibling nodes found for '{inputRecipeDef.FriendlyName}' ({siblingAssemblerQuality.FriendlyName}). Skipping.",
                                "Quality Expand", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            continue;
                        }
                        if (!graphViewer.Session.View.TryGetNode(siblingConsumerId, out INodeViewModel? sibConsVm) || sibConsVm is null) continue;
                        if (!sibConsVm.Inputs.Contains(this.Item)) continue;
                        graphViewer.Session.Editor.CreateLink(SupplierElement.ViewModel.Id, siblingConsumerId, this.Item);
                    }

                    graphViewer.Graph.UpdateNodeValues();
                    graphViewer.UpdateGraphBounds();
                    graphViewer.Invalidate();
                    graphViewer.DisposeLinkDrag();
                    return;
                }

                // MultiSelectPassthrough output: ≥2 selected suppliers → shared passthrough → existing consumer node.
                bool multiSelectPassthroughApplied = false;
                if (StartConnectionType == LinkType.Output && graphViewer.SelectedNodes.Count > 1
                    && graphViewer.SelectedNodes.Contains(SupplierElement)) {
                    var contributingSuppliers = graphViewer.SelectedNodes
                        .Where(n => n.ViewModel.Outputs.Contains(this.Item))
                        .ToList();
                    if (contributingSuppliers.Count > 1) {
                        Point midpoint = new Point(
                            (SupplierElement.Location.X + ConsumerElement.Location.X) / 2,
                            (SupplierElement.Location.Y + ConsumerElement.Location.Y) / 2);
                        if (graphViewer.Grid.ShowGrid)
                            midpoint = graphViewer.Grid.AlignToGrid(midpoint);

                        NodeId passthroughId = graphViewer.Session.Editor.CreatePassthroughNode(this.Item, midpoint);
                        if (graphViewer.Session.Editor.RequestNodeController(passthroughId) is PassthroughNodeController ptController)
                            ptController.SetDirection(SupplierElement.ViewModel.NodeDirection);

                        foreach (BaseNodeElement supplier in contributingSuppliers)
                            graphViewer.Session.Editor.CreateLink(supplier.ViewModel.Id, passthroughId, this.Item);
                        graphViewer.Session.Editor.CreateLink(passthroughId, ConsumerElement.ViewModel.Id, this.Item);
                        multiSelectPassthroughApplied = true;
                    }
                }

                // MultiSelectPassthrough input: new supplier → shared passthrough → multiple selected consumers.
                if (!multiSelectPassthroughApplied && StartConnectionType == LinkType.Input && graphViewer.SelectedNodes.Count > 1
                    && graphViewer.SelectedNodes.Contains(ConsumerElement)) {
                    var contributingConsumers = graphViewer.SelectedNodes
                        .Where(n => n.ViewModel.Inputs.Contains(this.Item))
                        .ToList();
                    if (contributingConsumers.Count > 1) {
                        Point midpoint = new Point(
                            (SupplierElement.Location.X + ConsumerElement.Location.X) / 2,
                            (SupplierElement.Location.Y + ConsumerElement.Location.Y) / 2);
                        if (graphViewer.Grid.ShowGrid)
                            midpoint = graphViewer.Grid.AlignToGrid(midpoint);

                        NodeId passthroughId = graphViewer.Session.Editor.CreatePassthroughNode(this.Item, midpoint);
                        if (graphViewer.Session.Editor.RequestNodeController(passthroughId) is PassthroughNodeController ptController)
                            ptController.SetDirection(ConsumerElement.ViewModel.NodeDirection);

                        graphViewer.Session.Editor.CreateLink(SupplierElement.ViewModel.Id, passthroughId, this.Item);
                        foreach (BaseNodeElement consumer in contributingConsumers)
                            graphViewer.Session.Editor.CreateLink(passthroughId, consumer.ViewModel.Id, this.Item);
                        multiSelectPassthroughApplied = true;
                    }
                }

                if (!multiSelectPassthroughApplied) {
                    graphViewer.Session.Editor.CreateLink(SupplierElement.ViewModel.Id, ConsumerElement.ViewModel.Id, this.Item);
                }

                graphViewer.Graph.UpdateNodeValues();
                graphViewer.UpdateGraphBounds();
                graphViewer.Invalidate();
                graphViewer.DisposeLinkDrag();
            } else if (SubElements.Any(e => e is DraggedLinkElement)) //at least one null + sub-link -> this is an 'add new passthrough nodes operation
              {
                graphViewer.AddPassthroughNodesFromSelection(StartConnectionType, (Size)Point.Subtract(EndpointLocation, (Size)originElement.Location));
            } else //at least one null -> this is an 'add new recipe' operation
              {
                var screenPoint = new Point(graphViewer.GraphToScreen(graphPoint).X - 150, 15);
                screenPoint.X = Math.Max(15, Math.Min(graphViewer.Width - 650, screenPoint.X)); //want to position the recipe selector such that it is well visible.

                if (StartConnectionType == LinkType.Input && SupplierElement == null)
                    graphViewer.AddNewNode(screenPoint, Item, EndpointLocation, NewNodeType.Supplier, ConsumerElement, true);
                else if (StartConnectionType == LinkType.Output && ConsumerElement == null)
                    graphViewer.AddNewNode(screenPoint, Item, EndpointLocation, NewNodeType.Consumer, SupplierElement, true);
                else
                    Trace.Fail("Both null dragged link!");
            }
        }

        public override void MouseDown(Point graphPoint, MouseButtons button) {
            if (button == MouseButtons.Left)
                EndDrag(graphPoint);
            else if (button == MouseButtons.Right) //cancel drag-link
                graphViewer.DisposeLinkDrag();
        }

        public override void MouseUp(Point graphPoint, MouseButtons button, bool wasDragged) {
            if (button == MouseButtons.Left)
                EndDrag(graphPoint);
        }

        public override void MouseMoved(Point graphPoint) {
            if (dragEnded)
                return;

            BaseNodeElement? mousedElement = graphViewer.GetNodeAtPoint(graphPoint);
            if (mousedElement != null) {
                if (StartConnectionType == LinkType.Input && mousedElement.ViewModel.Outputs.Contains(Item))
                    SupplierElement = mousedElement;
                else if (StartConnectionType == LinkType.Output && mousedElement.ViewModel.Inputs.Contains(Item))
                    ConsumerElement = mousedElement;

                //if we have found a possible connection above (both supplier & consumer are no longer null), but the item temperature check fails, break connection
                if (SupplierElement != null &&
                    ConsumerElement != null &&
                    !LinkChecker.IsPossibleConnection(Item, SupplierElement.ViewModel, ConsumerElement.ViewModel, graphViewer.Session)) {
                    if (StartConnectionType == LinkType.Input)
                        SupplierElement = null;
                    else  //if(StartConnectionType == LinkType.Output)
                        ConsumerElement = null;
                }

                if (SupplierElement != null && ConsumerElement != null && SubElements.Any(e => e is DraggedLinkElement))
                    foreach (DraggedLinkElement link in SubElements.Where(e => e is DraggedLinkElement).ToList())
                        link.Dispose();
            } else //no node under mouse, break any previously established connections (ex:when mouse drag leaves a possible connection)
              {
                if (StartConnectionType == LinkType.Input)
                    SupplierElement = null;
                else  //if(StartConnectionType == LinkType.Output)
                    ConsumerElement = null;
            }
            UpdateEndpoint();
        }

        private void UpdateSlaveLinks() {
            if (SupplierElement == null || ConsumerElement == null) {
                if ((Control.ModifierKeys & Keys.Control) == Keys.Control && !SubElements.Any(e => e is DraggedLinkElement) && originElement is PassthroughNodeElement && graphViewer.SelectedNodes.Count > 1 && graphViewer.SelectedNodes.Contains(originElement) && !graphViewer.SelectedNodes.Any(e => !(e is PassthroughNodeElement)))
                    foreach (PassthroughNodeElement node in graphViewer.SelectedNodes.Where(e => e != originElement)) {
                        var dle = new DraggedLinkElement(graphViewer, node, StartConnectionType, ((IPassthroughNodeViewModel)node.ViewModel).PassthroughItem, this);
                        try {
                            if (SubElements.Contains(dle))
                                dle = null;
                        } finally {
                            dle?.Dispose();
                        }
                    }
                else if ((Control.ModifierKeys & Keys.Control) != Keys.Control)
                    foreach (DraggedLinkElement link in SubElements.Where(e => e is DraggedLinkElement).ToList())
                        link.Dispose();
                UpdateEndpoint();
            }
        }

        private void UpdateEndpoint() {
            EndpointLocation = graphViewer.ScreenToGraph(graphViewer.PointToClient(Cursor.Position));
            if (graphViewer.Grid.ShowGrid && graphViewer.Grid.CurrentGridUnit > 0)
                EndpointLocation = graphViewer.Grid.AlignToGrid(EndpointLocation);

            if (SubElements.Any(e => e is DraggedLinkElement)) {
                foreach (DraggedLinkElement slaveLink in SubElements.Where(e => e is DraggedLinkElement)) {
                    BaseNodeElement? anchor = StartConnectionType == LinkType.Input ? slaveLink.ConsumerElement : slaveLink.SupplierElement;
                    if (anchor != null)
                        slaveLink.EndpointLocation = Point.Add(anchor.Location, (Size)Point.Subtract(EndpointLocation, (Size)originElement.Location));
                }
            }
        }
    }
}
