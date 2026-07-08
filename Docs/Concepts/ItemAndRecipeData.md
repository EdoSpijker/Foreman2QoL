# Concept: Item & Recipe Data

This file covers the core data-cache types that describe **what** flows through the
production graph: `IItem`, `IRecipe`, `IQuality`, and the pair structs built from them.

---

## Item (`IItem`)

An **Item** is a game object (solid item, fluid, or virtual item) that can flow through
links in the graph. It is the base identity — independent of quality.

Key properties:
```csharp
string Name / FriendlyName          // game identifier / display name
IReadOnlyCollection<IRecipe> ProductionRecipes   // recipes that produce this item
IReadOnlyCollection<IRecipe> ConsumptionRecipes  // recipes that consume this item
IItem? SpoilResult                  // what this item decays into (null if it doesn't spoil)
IPlantProcess? PlantResult          // farming process if this item is a seed
```

File: `Foreman/DataCaching/DataTypes/Item.cs`

---

## Recipe (`IRecipe`)

A **Recipe** is a crafting definition: a set of ingredient items consumed and product
items produced in one craft cycle. Recipes are read-only data from the game cache.

Key properties:
```csharp
IReadOnlyDictionary<IItem, double> IngredientSet  // items consumed and their amounts
IReadOnlyDictionary<IItem, double> ProductSet     // items produced and their amounts
IReadOnlyCollection<IAssembler> Assemblers        // machines that can run this recipe
double Time                                        // base crafting time in seconds
bool AllowQualityBonus                             // whether quality modules apply
```

File: `Foreman/DataCaching/DataTypes/Recipe.cs`

---

## Quality (`IQuality`)

A **Quality** is a Factorio 2.0 quality tier (Normal, Uncommon, Rare, Epic, Legendary).
Qualities form a linked list via `NextQuality`/`PrevQuality`. Each has an integer `Level`
used for ordering.

Key properties:
```csharp
int Level                   // tier index (Normal=0, Uncommon=1, …)
IQuality? NextQuality       // the next higher tier
double NextProbability      // base probability of upgrading to next tier
```

File: `Foreman/DataCaching/DataTypes/Quality.cs`

---

## ItemQualityPair

An **ItemQualityPair** combines an `IItem` with an `IQuality` to uniquely identify one
specific quality-tier of an item. Used everywhere a distinction between item qualities
matters — as link labels, node input/output descriptors, and passthrough identifiers.

```csharp
public readonly struct ItemQualityPair {
    public IItem? Item { get; }
    public IQuality? Quality { get; }
}
```

File: `Foreman/Models/QualityPairs.cs`

---

## RecipeQualityPair

A **RecipeQualityPair** combines an `IRecipe` with an `IQuality` (the assembler quality)
to uniquely identify one recipe node's crafting configuration.

```csharp
public readonly struct RecipeQualityPair {
    public IRecipe Recipe { get; }
    public IQuality Quality { get; }   // quality of the assembler running the recipe
}
```

File: `Foreman/Models/QualityPairs.cs`

---

## AssemblerQualityPair

An **AssemblerQualityPair** pairs an `IAssembler` machine with an `IQuality` tier.
Each `RecipeNode` stores a `SelectedAssembler` of this type.

File: `Foreman/Models/QualityPairs.cs`

---

## ModuleQualityPair

A **ModuleQualityPair** pairs an `IModule` upgrade with an `IQuality` tier (modules
themselves have quality in Factorio 2.0). Recipe nodes store lists of these for both
assembler modules and beacon modules.

File: `Foreman/Models/QualityPairs.cs`

---

## BeaconQualityPair

A **BeaconQualityPair** pairs an `IBeacon` with an `IQuality`. Recipe nodes store one
`SelectedBeacon` of this type alongside a list of `BeaconModules`.

File: `Foreman/Models/QualityPairs.cs`

---

## Assembler (`IAssembler`)

An **Assembler** is a machine entity that can execute recipes (Assembling Machine,
Furnace, Chemical Plant, etc.). The full set of compatible recipes is in `Recipes`.

File: `Foreman/DataCaching/DataTypes/Assembler.cs`

---

## Module (`IModule`)

A **Module** is a speed/productivity/efficiency upgrade inserted into an assembler or
beacon. Recipe nodes store `ModuleQualityPair` lists for both assembler slots and beacon
broadcast slots.

File: `Foreman/DataCaching/DataTypes/Module.cs`

---

## Beacon (`IBeacon`)

A **Beacon** is a support building that broadcasts its module effects to nearby
assemblers. Recipe nodes can have beacons configured via `SelectedBeacon` and
`BeaconModules`.

File: `Foreman/DataCaching/DataTypes/Beacon.cs`

---

## Related concepts

- [Node](Node.md) — nodes carry ItemQualityPair inputs and outputs
- [Link](Link.md) — links are labelled with an ItemQualityPair
- [QualitySibling](QualitySibling.md) — nodes sharing IRecipe but differing in IQuality
