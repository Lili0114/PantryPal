using PantryPal.Domain.Entities;

namespace PantryPal.Domain.Rules;

public sealed class DomainException(string message) : Exception(message);

public static class Units
{
    private static readonly Dictionary<string, (string Dimension, decimal Factor)> Definitions = new()
    {
        ["g"] = ("mass", 1m), ["kg"] = ("mass", 1000m),
        ["ml"] = ("volume", 1m), ["l"] = ("volume", 1000m),
        ["tsp"] = ("volume", 5m), ["tbsp"] = ("volume", 15m), ["cup"] = ("volume", 240m),
        ["pieces"] = ("count", 1m), ["packages"] = ("package", 1m)
    };

    public static string[] Supported => [.. Definitions.Keys];
    public static bool IsValid(string? unit) => unit != null && Definitions.ContainsKey(unit);
    public static string Dimension(string unit) => unit != null && Definitions.TryGetValue(unit, out var definition)
        ? definition.Dimension : throw new DomainException("Unsupported unit.");
    public static bool Compatible(string from, string to) => Dimension(from) == Dimension(to);
    public static decimal Convert(decimal quantity, string from, string to)
    {
        if (!Compatible(from, to)) throw new DomainException($"Cannot convert {from} to {to}.");
        return quantity * Definitions[from].Factor / Definitions[to].Factor;
    }
    public static string Base(string unit) => Dimension(unit) switch
    {
        "mass" => "g", "volume" => "ml", "count" => "pieces", _ => "packages"
    };
}

public record Requirement(Guid IngredientId, decimal Quantity, string Unit);
public record MissingIngredient(Guid IngredientId, decimal Quantity, string Unit);
public record MatchResult(decimal AvailabilityPercentage, int AvailableIngredients, int TotalIngredients,
    IReadOnlyList<MissingIngredient> MissingIngredients, decimal Score);
public record BatchConsumption(Guid PantryItemId, decimal Quantity, string Unit);

public static class KitchenRules
{
    public static string ExpirationStatus(DateOnly? expiration, DateOnly today, int warningDays) => expiration switch
    {
        null => "Unknown",
        var date when date < today => "Expired",
        var date when date <= today.AddDays(warningDays) => "ExpiringSoon",
        _ => "Fresh"
    };

    public static bool Usable(PantryItem item, DateOnly today) => !item.IsDeleted && item.Quantity > 0
        && (item.ExpirationDate is null || item.ExpirationDate >= today);

    public static List<Requirement> Aggregate(IEnumerable<Requirement> requirements) => requirements
        .GroupBy(requirement => (requirement.IngredientId, Unit: Units.Base(requirement.Unit)))
        .Select(group => new Requirement(group.Key.IngredientId,
            group.Sum(requirement => Units.Convert(requirement.Quantity, requirement.Unit, group.Key.Unit)), group.Key.Unit))
        .ToList();

    public static List<Requirement> Requirements(Recipe recipe, int servings)
    {
        if (servings is < 1 or > 100 || recipe.Servings < 1) throw new DomainException("Servings must be between 1 and 100.");
        return Aggregate(recipe.Ingredients.Where(ingredient => !ingredient.Optional)
            .Select(ingredient => new Requirement(ingredient.IngredientId,
                ingredient.Quantity * servings / recipe.Servings, ingredient.Unit)));
    }

    public static List<MissingIngredient> Missing(IEnumerable<Requirement> requirements, IEnumerable<PantryItem> inventory, DateOnly today)
    {
        var batches = inventory.Where(item => Usable(item, today)).ToList();
        return Aggregate(requirements).Select(requirement =>
        {
            var available = batches.Where(item => item.IngredientId == requirement.IngredientId && Units.Compatible(item.Unit, requirement.Unit))
                .Sum(item => Units.Convert(item.Quantity, item.Unit, requirement.Unit));
            return new MissingIngredient(requirement.IngredientId, Math.Max(0, requirement.Quantity - available), requirement.Unit);
        }).Where(item => item.Quantity > 0).ToList();
    }

    public static MatchResult Match(Recipe recipe, int servings, IEnumerable<PantryItem> inventory, DateOnly today, int warningDays)
    {
        var batches = inventory.ToList();
        var required = Requirements(recipe, servings);
        var missing = Missing(required, batches, today);
        var total = required.Count;
        var percentage = total == 0 ? 100m : 100m * (total - missing.Count) / total;
        var urgentCount = required.Count(requirement => batches.Any(item => item.IngredientId == requirement.IngredientId
            && Usable(item, today) && Units.Compatible(item.Unit, requirement.Unit)
            && ExpirationStatus(item.ExpirationDate, today, warningDays) == "ExpiringSoon"));
        var urgency = total == 0 ? 0 : 100m * urgentCount / total;
        var time = Math.Clamp(100m - recipe.PreparationTimeMinutes, 0m, 100m);
        var score = .4m * percentage + .3m * urgency + .15m * time + .15m * (recipe.IsFavorite ? 100 : 0);
        return new(Math.Round(percentage, 1), total - missing.Count, total, missing, Math.Round(score, 1));
    }

    public static List<BatchConsumption> PlanConsumption(IEnumerable<PantryItem> inventory, Guid ingredientId,
        decimal quantity, string unit, DateOnly today)
    {
        if (quantity <= 0 || quantity > 1_000_000) throw new DomainException("Quantity must be positive and at most 1,000,000.");
        _ = Units.Dimension(unit);
        var batches = inventory.Where(item => item.IngredientId == ingredientId && Usable(item, today) && Units.Compatible(item.Unit, unit))
            .OrderBy(item => item.ExpirationDate ?? DateOnly.MaxValue).ThenBy(item => item.PurchaseDate).ThenBy(item => item.Id).ToList();
        if (batches.Sum(item => Units.Convert(item.Quantity, item.Unit, unit)) < quantity)
            throw new DomainException("Not enough usable stock. Expired batches are excluded.");
        var remaining = quantity;
        var plan = new List<BatchConsumption>();
        foreach (var batch in batches)
        {
            if (remaining <= 0) break;
            var used = Math.Min(batch.Quantity, Units.Convert(remaining, unit, batch.Unit));
            plan.Add(new(batch.Id, used, batch.Unit));
            remaining -= Units.Convert(used, batch.Unit, unit);
        }
        return plan;
    }
}
