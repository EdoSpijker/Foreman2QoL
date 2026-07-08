using Foreman.DataCaching.DataTypes;
using Foreman.Graph;
using System.Collections.Generic;

namespace Foreman.ProductionGraphView {
    /// <summary>
    /// A QualitySibling is a recipe node that uses the same recipe definition (IRecipe) as another node,
    /// but with a different assembler quality. For example, a Normal iron-gear recipe node and an Uncommon
    /// iron-gear recipe node are QualitySiblings of each other.
    /// </summary>
    internal static class QualitySiblings {
        /// <summary>
        /// Finds all QualitySibling recipe nodes of <paramref name="recipeDef"/> in the graph.
        /// Returns a map of assembler-quality → NodeId covering every quality that appears exactly once.
        /// Qualities that appear on more than one node are placed in <c>Duplicates</c> and cannot be
        /// auto-wired safely.
        /// </summary>
        public static (IReadOnlyDictionary<IQuality, NodeId> ByQuality, IReadOnlySet<IQuality> Duplicates)
            FindAll(IGraphViewModel graph, IRecipe recipeDef) {
            var byQuality = new Dictionary<IQuality, NodeId>();
            var duplicates = new HashSet<IQuality>();
            foreach (INodeViewModel node in graph.Nodes) {
                if (node is IRecipeNodeViewModel rvm
                    && rvm.BaseRecipe.Recipe == recipeDef
                    && rvm.BaseRecipe.Quality is IQuality assemblerQuality) {
                    if (byQuality.ContainsKey(assemblerQuality))
                        duplicates.Add(assemblerQuality);
                    else
                        byQuality[assemblerQuality] = node.Id;
                }
            }
            return (byQuality, duplicates);
        }
    }
}
