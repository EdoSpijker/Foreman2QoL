using Foreman.Controls;
using Foreman.DataCaching;
using Foreman.DataCaching.DataTypes;
using Foreman.Graph;
using Foreman.Models;
using Foreman.Models.Nodes;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Foreman.ProductionGraphView.Elements {
    public class ItemTabElement : GraphElement {
        public static int TabWidth { get { return iconSize + border * 3; } } //I just use these two to get a decent aproximation as to how far to space new nodes when bulk-added
        public static int TabBorder { get { return border; } }

        public LinkType LinkType { get; set; }
        public ItemQualityPair Item { get; private set; }
        public IEnumerable<INodeLinkViewModel> Links { get { return LinkType == LinkType.Input ? NodeViewModel.InputLinks.Where(l => l.Item == Item) : NodeViewModel.OutputLinks.Where(l => l.Item == Item); } }

        public bool HideItemTab { get; set; }

        private const int iconSize = 32;
        private const int border = 3;
        private readonly int textHeight = 11;

        private static readonly StringFormat bottomFormat = new() { LineAlignment = StringAlignment.Far, Alignment = StringAlignment.Center };
        private static readonly StringFormat topFormat = new() { LineAlignment = StringAlignment.Near, Alignment = StringAlignment.Center };

        private static readonly Brush directionBrush = new SolidBrush(Color.FromArgb(40, Color.Black));

        private static readonly Pen regularBorderPen = new(Color.DimGray, 3);
        private static readonly Pen overproducedBorderPen = new(Color.DarkGoldenrod, 3);
        private static readonly Pen disconnectedBorderPen = new(Color.DarkRed, 3);

        private static readonly Brush textBrush = Brushes.Black;
        private static readonly Brush fillBrush = Brushes.White;

        private static readonly Font textFont = new(FontFamily.GenericSansSerif, 6);

        private Pen borderPen;
        private string text = "";

        private readonly INodeViewModel NodeViewModel;

        public ItemTabElement(ItemQualityPair item, LinkType type, ProductionGraphViewer graphViewer, BaseNodeElement node) : base(graphViewer, node) {
            NodeViewModel = node.ViewModel;
            Item = item;
            LinkType = type;
            HideItemTab = false;

            borderPen = regularBorderPen;
            int textHeight = (int)base.graphViewer.CreateGraphics().MeasureString("a", textFont).Height;
            Width = TabWidth;
            Height = iconSize + textHeight + border + 3;
            X = 0;
            Y = 0;
        }

        public Point GetConnectionPoint() //in graph coordinates
        {
            return (LinkType == LinkType.Input && NodeViewModel.NodeDirection == NodeDirection.Up) || (LinkType == LinkType.Output && NodeViewModel.NodeDirection == NodeDirection.Down)
                ? LocalToGraph(new Point(0, Height / 2))
                : LocalToGraph(new Point(0, -Height / 2));
        }

        public void UpdateValues(double recipeRate, double outputRate, bool isOverproduced) //if input then: recipe rate = consume rate; if output then recipe rate = production rate
        {
            borderPen = regularBorderPen;
            text = GraphicsStuff.DoubleToString(recipeRate);
            int textHeight = 10;
            if (isOverproduced) {
                borderPen = overproducedBorderPen;
                text = GraphicsStuff.DoubleToString(outputRate) + "\n" + text;
                textHeight += 10;
            } else if (!Links.Any())
                borderPen = disconnectedBorderPen;

            Height = iconSize + textHeight + border + 3;
        }

        protected override void Draw(Graphics graphics, NodeDrawingStyle style) {
            if (style == NodeDrawingStyle.IconsOnly || HideItemTab)
                return;

            Point trans = LocalToGraph(new Point(0, 0));

            //background
            GraphicsStuff.FillRoundRect(trans.X - (Bounds.Width / 2), trans.Y - (Bounds.Height / 2), Bounds.Width, Bounds.Height, border, graphics, fillBrush);

            //direction signs (only if using dynamic link width or not using arrows on links)
            if (graphViewer.DynamicLinkWidth || !graphViewer.ArrowsOnLinks) {
                if (NodeViewModel.NodeDirection == NodeDirection.Up)
                    graphics.FillPolygon(directionBrush, [new(trans.X - (Bounds.Width / 2), trans.Y + (Bounds.Height / 2)), new(trans.X + (Bounds.Width / 2), trans.Y + (Bounds.Height / 2)), new(trans.X, trans.Y - (Bounds.Height / 2))]);
                else
                    graphics.FillPolygon(directionBrush, [new(trans.X - (Bounds.Width / 2), trans.Y - (Bounds.Height / 2)), new(trans.X + (Bounds.Width / 2), trans.Y - (Bounds.Height / 2)), new(trans.X, trans.Y + (Bounds.Height / 2))]);
            }

            //border
            GraphicsStuff.DrawRoundRect(trans.X - (Bounds.Width / 2), trans.Y - (Bounds.Height / 2), Bounds.Width, Bounds.Height, border, graphics, borderPen);

            //text & icon
            if (style == NodeDrawingStyle.Regular || style == NodeDrawingStyle.PrintStyle) {
                if (LinkType == LinkType.Output) {
                    graphics.DrawString(text, textFont, textBrush, new PointF(trans.X, trans.Y + ((textHeight + border - Bounds.Height - 10) / 2)), topFormat);
                    graphics.DrawImage(Item.Icon ?? DataCache.UnknownIcon, trans.X - (Bounds.Width / 2) + (int)(border * 1.5), trans.Y + (Bounds.Height / 2) - border - iconSize, iconSize, iconSize);
                } else {
                    graphics.DrawString(text, textFont, textBrush, new PointF(trans.X, trans.Y - ((textHeight + border - Bounds.Height - 10) / 2)), bottomFormat);
                    graphics.DrawImage(Item.Icon ?? DataCache.UnknownIcon, trans.X - (Bounds.Width / 2) + (int)(border * 1.5), trans.Y - (Bounds.Height / 2) + border, iconSize, iconSize);
                }
            }
        }

        public override List<TooltipInfo> GetToolTips(Point graphPoint) {
            var toolTips = new List<TooltipInfo>();
            var tti = new TooltipInfo();
            if (myParent is not BaseNodeElement parentNode)
                return toolTips;

            if (parentNode.ViewModel is RecipeNodeViewModel rNode && rNode.BaseRecipe.Recipe is IRecipe recipe) {
                if (LinkType == LinkType.Input)
                    tti.Text = Item.Item is IFluid fluid ? recipe.GetIngredientFriendlyName(fluid) : Item.FriendlyName ?? "";
                else //if(LinkType == LinkType.Output)
                    tti.Text = Item.Item is IFluid fluid ? recipe.GetProductFriendlyName(fluid) : Item.FriendlyName ?? "";
            } else if ((Item.Item is IFluid fluid) && fluid.IsTemperatureDependent) {
                FRange tempRange = LinkChecker.GetTemperatureRange(
                    fluid,
                    parentNode.ViewModel,
                    (LinkType == LinkType.Input) ? LinkType.Output : LinkType.Input,
                    true,
                    graphViewer.Session); //input type tab means output of connection link and vice versa
                if (tempRange.Ignore && NodeViewModel is IPassthroughNodeViewModel)
                    tempRange = LinkChecker.GetTemperatureRange(fluid, parentNode.ViewModel, LinkType, true, graphViewer.Session); //if there was no temp range on this side of this throughput node, try to just copy the other side
                tti.Text = fluid.GetTemperatureRangeFriendlyName(tempRange);
            } else
                tti.Text = Item.FriendlyName ?? "";

            tti.Direction = ((LinkType == LinkType.Input && NodeViewModel.NodeDirection == NodeDirection.Up) || (LinkType == LinkType.Output && NodeViewModel.NodeDirection == NodeDirection.Down)) ? Direction.Up : Direction.Down;
            tti.ScreenLocation = graphViewer.GraphToScreen(GetConnectionPoint());
            toolTips.Add(tti);

            var helpToolTipInfo = new TooltipInfo {
                Text = "Drag to create a new connection.\nRight click for options.",
                Direction = Direction.None,
                ScreenLocation = new Point(10, 10)
            };
            toolTips.Add(helpToolTipInfo);

            return toolTips;
        }

        public override void MouseUp(Point graphPoint, MouseButtons button, bool wasDragged) {
            if (button == MouseButtons.Right) {
                if (LinkType == LinkType.Input)
                    OnInputTabRightClick(graphPoint);
                else
                    OnOutputTabRightClick(graphPoint);
            }
        }

        private void OnOutputTabRightClick(Point graphPoint) {
            var connections = NodeViewModel.OutputLinks.Where(l => l.Item == Item).Select(l => l.Id).ToList();
            AddDeleteConnectionsItem(connections);
            AddComputeRecycleLoopItem();
            RightClickMenu.Show(graphViewer, graphViewer.GraphToScreen(graphPoint));
        }

        private void OnInputTabRightClick(Point graphPoint) {
            var connections = NodeViewModel.InputLinks.Where(l => l.Item == Item).Select(l => l.Id).ToList();
            AddDeleteConnectionsItem(connections);
            AddRewireInputsItem();
            RightClickMenu.Show(graphViewer, graphViewer.GraphToScreen(graphPoint));
        }

        private void AddDeleteConnectionsItem(List<LinkId> connections) {
            RightClickMenu.Items.Add(new ToolStripMenuItem("Delete connections", null,
                new EventHandler((o, e) => {
                    RightClickMenu.Close();
                    foreach (LinkId linkId in connections)
                        graphViewer.Session.Editor.DeleteLink(linkId);
                    graphViewer.Graph.UpdateNodeValues();
                })) { Enabled = connections.Count > 0 });
        }

        private void AddRewireInputsItem() {
            bool shiftHeld = (Control.ModifierKeys & Keys.Shift) != 0;
            bool isMultiSelect = graphViewer.SelectedNodes.Count > 1 && graphViewer.SelectedNodes.Contains((BaseNodeElement)myParent!);

            // When Shift is held, process all ItemQualityPairs sharing the same base IItem; otherwise only the clicked item.
            List<ItemQualityPair> itemsToProcess = shiftHeld
                ? (isMultiSelect
                    ? graphViewer.SelectedNodes.SelectMany(n => n.ViewModel.Inputs)
                    : NodeViewModel.Inputs)
                  .Where(i => i.Item == Item.Item)
                  .Distinct()
                  .ToList()
                : [Item];

            bool anyEligible = itemsToProcess.Any(iqp => GetRewireConsumers(iqp, isMultiSelect)
                .SelectMany(n => n.InputLinks.Where(l => l.Item == iqp)).Count() >= 2);

            string label = shiftHeld
                ? "Rewire all quality inputs through passthroughs"
                : "Rewire inputs through passthrough";
            RightClickMenu.Items.Add(new ToolStripMenuItem(label, null,
                new EventHandler((o, e) => {
                    RightClickMenu.Close();
                    foreach (ItemQualityPair iqp in itemsToProcess)
                        RewireInputGroup(iqp, isMultiSelect);
                    graphViewer.Graph.UpdateNodeValues();
                    graphViewer.Graph.UpdateNodeStates(false);
                    graphViewer.UpdateGraphBounds();
                    graphViewer.Invalidate();
                })) { Enabled = anyEligible });
        }

        private List<INodeViewModel> GetRewireConsumers(ItemQualityPair iqp, bool isMultiSelect) {
            if (isMultiSelect)
                return graphViewer.SelectedNodes.Where(n => n.ViewModel.Inputs.Contains(iqp)).Select(n => n.ViewModel).ToList();
            return NodeViewModel.Inputs.Contains(iqp) ? [NodeViewModel] : [];
        }

        private void RewireInputGroup(ItemQualityPair iqp, bool isMultiSelect) {
            var consumers = GetRewireConsumers(iqp, isMultiSelect);
            if (consumers.Count == 0) return;

            var groupLinks = consumers.SelectMany(n => n.InputLinks.Where(l => l.Item == iqp)).ToList();
            if (groupLinks.Count < 2) return;

            var supplierIds = groupLinks.Select(l => l.SupplierId).Distinct().ToList();
            int avgSuppX = 0, avgSuppY = 0;
            foreach (NodeId sid in supplierIds)
                if (graphViewer.Session.View.TryGetNode(sid, out INodeViewModel? s) && s is not null) {
                    avgSuppX += s.Location.X; avgSuppY += s.Location.Y;
                }
            if (supplierIds.Count > 0) { avgSuppX /= supplierIds.Count; avgSuppY /= supplierIds.Count; }

            int avgConsX = consumers.Sum(n => n.Location.X) / consumers.Count;
            int avgConsY = consumers.Sum(n => n.Location.Y) / consumers.Count;

            Point ptMid = graphViewer.Grid.AlignToGrid(new Point(
                (avgSuppX + avgConsX) / 2,
                (avgSuppY + avgConsY) / 2));

            NodeId ptId = graphViewer.Session.Editor.CreatePassthroughNode(iqp, ptMid);
            if (graphViewer.Session.Editor.RequestNodeController(ptId) is PassthroughNodeController ptCtrl)
                ptCtrl.SetDirection(NodeViewModel.NodeDirection);

            foreach (var link in groupLinks)
                graphViewer.Session.Editor.DeleteLink(link.Id);
            foreach (NodeId sid in supplierIds)
                graphViewer.Session.Editor.CreateLink(sid, ptId, iqp);
            foreach (INodeViewModel consumer in consumers)
                graphViewer.Session.Editor.CreateLink(ptId, consumer.Id, iqp);
        }

        private void AddComputeRecycleLoopItem() {
            if (Item.Item is not IItem outputItem)
                return;
            if (graphViewer.DCache is not DataCache cache)
                return;

            bool recycleRecipeExists = RecycleLoopBuilder.FindRecyclingRecipe(outputItem, cache) is not null;

            RightClickMenu.Items.Add(new ToolStripSeparator());
            RightClickMenu.Items.Add(new ToolStripMenuItem("Compute recycle loop to destroy", null,
                new EventHandler((o, e) => {
                    RightClickMenu.Close();
                    BuildRecycleLoop(cache);
                })) { Enabled = recycleRecipeExists });
        }

        // Creates the recycler nodes and links for this output tab without triggering a graph refresh.
        // Call RefreshGraph() once after all tabs have been processed when building multiple loops at once.
        internal void BuildRecycleLoopNodesOnly(DataCache cache, int yRow = 0) {
            List<RecycleLoopBuilder.RecycleStep> steps = RecycleLoopBuilder.Build([Item], cache);
            if (steps.Count == 0)
                return;

            const int xSpacing = 200;
            const int ySpacing = 160;
            Point sourceLocation = NodeViewModel.Location;
            int newNodeCount = 0;

            var stepNodeIds = new NodeId[steps.Count];
            for (int i = 0; i < steps.Count; i++) {
                RecycleLoopBuilder.RecycleStep step = steps[i];

                IRecipeNodeViewModel? existing = graphViewer.Session.View.Nodes
                    .OfType<IRecipeNodeViewModel>()
                    .FirstOrDefault(n => n.BaseRecipe.Recipe == step.Recipe
                                      && n.BaseRecipe.Quality == step.ItemQuality
                                      && n.Inputs.Contains(step.Ingredient));

                if (existing is not null) {
                    stepNodeIds[i] = existing.Id;
                } else {
                    Point nodeLocation = new(sourceLocation.X + newNodeCount * xSpacing,
                                             sourceLocation.Y + (yRow + 1) * ySpacing);
                    if (graphViewer.Grid.ShowGrid)
                        nodeLocation = graphViewer.Grid.AlignToGrid(nodeLocation);

                    NodeId recyclerNodeId = graphViewer.Session.Editor.CreateRecipeNode(
                        new RecipeQualityPair(step.Recipe, step.ItemQuality), nodeLocation);

                    if (graphViewer.Session.Editor.RequestNodeController(recyclerNodeId) is BaseNodeController ctrl)
                        ctrl.SetDirection(NodeViewModel.NodeDirection);

                    stepNodeIds[i] = recyclerNodeId;
                    newNodeCount++;
                }
            }

            graphViewer.Session.Editor.CreateLink(NodeViewModel.Id, stepNodeIds[0], Item);

            for (int i = 0; i < steps.Count; i++) {
                NodeId supplierNodeId = stepNodeIds[i];
                foreach (KeyValuePair<ItemQualityPair, int> kv in steps[i].ProductDestinations) {
                    if (kv.Value < 0) continue;
                    ItemQualityPair productIqp = kv.Key;
                    NodeId consumerNodeId = stepNodeIds[kv.Value];
                    bool alreadyLinked = graphViewer.Session.View.Links
                        .Any(l => l.SupplierId == supplierNodeId
                               && l.ConsumerId == consumerNodeId
                               && l.Item == productIqp);
                    if (!alreadyLinked)
                        graphViewer.Session.Editor.CreateLink(supplierNodeId, consumerNodeId, productIqp);
                }
            }
        }

        internal void BuildRecycleLoop(DataCache cache, int yRow = 0) {
            BuildRecycleLoopNodesOnly(cache, yRow);
            graphViewer.Graph.UpdateNodeValues();
            graphViewer.Graph.UpdateNodeStates(false);
            graphViewer.UpdateGraphBounds();
            graphViewer.Invalidate();
        }
    }
}
