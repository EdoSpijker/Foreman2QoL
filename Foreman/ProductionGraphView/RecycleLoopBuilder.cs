using Foreman.DataCaching;
using Foreman.DataCaching.DataTypes;
using Foreman.Models;
using System.Collections.Generic;
using System.Linq;

namespace Foreman.ProductionGraphView {
    // Computes the full recycling destruction loop for one or more items.
    //
    // Starting from a set of (item, quality) pairs, this walks the recycling recipe graph recursively:
    //   - For each item find the recycling recipe whose sole ingredient is that item.
    //   - Each product of that recipe becomes a new item to recycle.
    //   - When an item is encountered that was already queued (a self-loop), its recycling
    //     output is mapped back to feed the original recycler node for that item.
    //
    // The result is a flat list of RecycleStep values that the caller materialises as recipe nodes and links.
    internal static class RecycleLoopBuilder {

        // One recycling step: a recipe node for Recipe at assembler quality ItemQuality,
        // fed by Ingredient, whose products route to the step indices in ProductDestinations (-1 = no route).
        internal readonly record struct RecycleStep(
            IRecipe Recipe,
            IQuality ItemQuality,
            ItemQualityPair Ingredient,
            IReadOnlyDictionary<ItemQualityPair, int> ProductDestinations);

        // Builds the destruction loop for startItems.
        // Returns an empty list when no recycling recipe exists for any starting item.
        internal static List<RecycleStep> Build(IEnumerable<ItemQualityPair> startItems, DataCache cache) {
            // Map: ingredient IQP → index in result list (which recycler consumes it).
            var ingredientToStepIndex = new Dictionary<ItemQualityPair, int>();
            var result = new List<RecycleStep>();
            var queue = new Queue<ItemQualityPair>(startItems);

            while (queue.Count > 0) {
                ItemQualityPair iqp = queue.Dequeue();

                // Already being recycled — self-loop, no new node needed.
                if (ingredientToStepIndex.ContainsKey(iqp))
                    continue;

                if (iqp.Item is not IItem iqpItem || iqp.Quality is not IQuality iqpQuality)
                    continue;

                IRecipe? recipe = FindRecyclingRecipe(iqpItem, cache);
                if (recipe is null)
                    continue;

                // Reserve an index before processing products so self-referential outputs resolve here.
                int stepIndex = result.Count;
                ingredientToStepIndex[iqp] = stepIndex;
                result.Add(default); // placeholder

                // Products inherit the same quality as the input.
                var productDestinations = new Dictionary<ItemQualityPair, int>();
                foreach (IItem productItem in recipe.ProductList) {
                    var productIqp = new ItemQualityPair(productItem, iqpQuality);

                    if (ingredientToStepIndex.TryGetValue(productIqp, out int existingIndex)) {
                        // Self-loop: already queued/processed — point back to that step.
                        productDestinations[productIqp] = existingIndex;
                    } else if (FindRecyclingRecipe(productItem, cache) is not null) {
                        productDestinations[productIqp] = -1; // resolved in second pass
                        queue.Enqueue(productIqp);
                    } else {
                        productDestinations[productIqp] = -1; // no recycling path — leave open
                    }
                }

                result[stepIndex] = new RecycleStep(recipe, iqpQuality, iqp, productDestinations);
            }

            // Second pass: fill in -1 destinations that were enqueued after the step was written.
            for (int i = 0; i < result.Count; i++) {
                RecycleStep step = result[i];
                var resolved = new Dictionary<ItemQualityPair, int>();
                foreach (KeyValuePair<ItemQualityPair, int> kv in step.ProductDestinations)
                    resolved[kv.Key] = ingredientToStepIndex.TryGetValue(kv.Key, out int idx) ? idx : -1;
                result[i] = step with { ProductDestinations = resolved };
            }

            return result;
        }

        // Finds the recycling recipe whose sole ingredient is item, or null if none exists.
        internal static IRecipe? FindRecyclingRecipe(IItem item, DataCache cache) =>
            cache.AvailableRecipes
                .FirstOrDefault(r => r.IsRecycling
                    && r.IngredientList.Count == 1
                    && r.IngredientList[0] == item);
    }
}
