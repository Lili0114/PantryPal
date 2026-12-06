using PantryPal.Domain.Entities;
using PantryPal.Domain.Rules;
using Xunit;

namespace PantryPal.Tests.UnitTests;

public class KitchenRulesTests
{
    private static readonly DateOnly Today = new(2026, 12, 1);
    private static readonly Guid IngredientId = Guid.NewGuid();
    private static PantryItem Batch(decimal quantity, string unit, int? expiresIn) => new()
    {
        IngredientId = IngredientId, Quantity = quantity, Unit = unit, PurchaseDate = Today.AddDays(-2),
        ExpirationDate = expiresIn.HasValue ? Today.AddDays(expiresIn.Value) : null
    };
    private static Recipe Recipe(params RecipeIngredient[] ingredients) => new() { Servings = 2, PreparationTimeMinutes = 20, Ingredients = [.. ingredients] };
    private static RecipeIngredient Line(decimal quantity, string unit = "g", bool optional = false) => new() { IngredientId = IngredientId, Quantity = quantity, Unit = unit, Optional = optional };

    [Theory]
    [InlineData(null, "Unknown")]
    [InlineData(-1, "Expired")]
    [InlineData(0, "ExpiringSoon")]
    [InlineData(3, "ExpiringSoon")]
    [InlineData(4, "Fresh")]
    public void Expiration_boundaries_are_explicit(int? days, string expected) =>
        Assert.Equal(expected, KitchenRules.ExpirationStatus(days.HasValue ? Today.AddDays(days.Value) : null, Today, 3));

    [Theory]
    [InlineData(1, "kg", "g", 1000)]
    [InlineData(250, "ml", "l", .25)]
    [InlineData(1, "tbsp", "ml", 15)]
    [InlineData(1, "cup", "ml", 240)]
    [InlineData(5, "pieces", "pieces", 5)]
    public void Compatible_conversions_are_decimal(decimal amount, string from, string to, decimal expected) => Assert.Equal(expected, Units.Convert(amount, from, to));

    [Theory]
    [InlineData("g", "ml")]
    [InlineData("pieces", "packages")]
    [InlineData("unknown", "g")]
    public void Incompatible_or_unknown_units_are_rejected(string from, string to) => Assert.Throws<DomainException>(() => Units.Convert(1, from, to));

    [Fact]
    public void Fefo_consumes_earliest_batch_before_later_batches()
    {
        var early = Batch(300, "g", 2);
        var late = Batch(500, "g", 9);
        var plan = KitchenRules.PlanConsumption([late, early], IngredientId, 400, "g", Today);
        Assert.Collection(plan, first => { Assert.Equal(early.Id, first.PantryItemId); Assert.Equal(300, first.Quantity); },
            second => { Assert.Equal(late.Id, second.PantryItemId); Assert.Equal(100, second.Quantity); });
        Assert.Equal(300, early.Quantity);
    }
    [Fact]
    public void Unknown_dates_sort_last_and_expired_batches_are_excluded()
    {
        var unknown = Batch(500, "g", null);
        var expired = Batch(500, "g", -1);
        var fresh = Batch(100, "g", 4);
        var plan = KitchenRules.PlanConsumption([unknown, expired, fresh], IngredientId, 300, "g", Today);
        Assert.Equal(fresh.Id, plan[0].PantryItemId);
        Assert.Equal(unknown.Id, plan[1].PantryItemId);
        Assert.DoesNotContain(plan, use => use.PantryItemId == expired.Id);
    }
    [Fact]
    public void Consumption_converts_between_compatible_batch_units()
    {
        var plan = KitchenRules.PlanConsumption([Batch(.5m, "kg", 3)], IngredientId, 200, "g", Today);
        Assert.Equal(.2m, plan.Single().Quantity);
        Assert.Equal("kg", plan.Single().Unit);
    }
    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(501)]
    public void Invalid_or_excess_consumption_never_mutates_inventory(decimal amount)
    {
        var batch = Batch(500, "g", 3);
        Assert.Throws<DomainException>(() => KitchenRules.PlanConsumption([batch], IngredientId, amount, "g", Today));
        Assert.Equal(500, batch.Quantity);
    }
    [Fact]
    public void Deleted_and_empty_batches_do_not_count()
    {
        var deleted = Batch(100, "g", 3); deleted.IsDeleted = true;
        Assert.Throws<DomainException>(() => KitchenRules.PlanConsumption([deleted, Batch(0, "g", 2)], IngredientId, 1, "g", Today));
    }
    [Fact]
    public void Duplicate_recipe_lines_are_aggregated_before_stock_is_deducted()
    {
        var recipe = Recipe(Line(200), Line(.3m, "kg"));
        var result = KitchenRules.Match(recipe, 2, [Batch(300, "g", 3)], Today, 3);
        Assert.Equal(1, result.TotalIngredients);
        Assert.Equal(0, result.AvailabilityPercentage);
        Assert.Equal(200, result.MissingIngredients.Single().Quantity);
    }
    [Fact]
    public void Servings_scale_requirements()
    {
        var missing = KitchenRules.Missing(KitchenRules.Requirements(Recipe(Line(100)), 4), [Batch(50, "g", 2)], Today);
        Assert.Equal(150, missing.Single().Quantity);
    }
    [Fact]
    public void Optional_ingredients_do_not_reduce_availability()
    {
        var result = KitchenRules.Match(Recipe(Line(100, optional: true)), 2, [], Today, 3);
        Assert.Equal(100, result.AvailabilityPercentage);
        Assert.Empty(result.MissingIngredients);
    }
    [Fact]
    public void Availability_matches_the_blueprint_example()
    {
        var recipe = Recipe(Line(300), new() { IngredientId = Guid.NewGuid(), Quantity = 200, Unit = "g" },
            new() { IngredientId = Guid.NewGuid(), Quantity = 100, Unit = "ml" }, new() { IngredientId = Guid.NewGuid(), Quantity = 2, Unit = "pieces" });
        var inventory = recipe.Ingredients.Select(line => new PantryItem { IngredientId = line.IngredientId, Quantity = line.Unit == "ml" ? 50 : line.Quantity, Unit = line.Unit }).ToList();
        var result = KitchenRules.Match(recipe, 2, inventory, Today, 3);
        Assert.Equal(75, result.AvailabilityPercentage);
        Assert.Equal(50, result.MissingIngredients.Single().Quantity);
    }
    [Fact]
    public void Meal_plan_aggregation_deducts_pantry_only_once()
    {
        var requirements = KitchenRules.Requirements(Recipe(Line(300)), 2).Concat(KitchenRules.Requirements(Recipe(Line(300)), 2));
        var missing = KitchenRules.Missing(requirements, [Batch(400, "g", 3)], Today);
        Assert.Equal(200, missing.Single().Quantity);
    }
    [Fact]
    public void Incompatible_units_do_not_silently_satisfy_a_recipe()
    {
        var missing = KitchenRules.Missing([new(IngredientId, 100, "g")], [Batch(1000, "ml", 5)], Today);
        Assert.Equal(100, missing.Single().Quantity);
    }
    [Fact]
    public void Different_canonical_ingredients_are_not_merged()
    {
        var missing = KitchenRules.Missing([new(Guid.NewGuid(), 100, "g")], [Batch(1000, "g", 3)], Today);
        Assert.Equal(100, missing.Single().Quantity);
    }
    [Fact]
    public void Ranking_rewards_urgency_and_favorites_without_exceeding_bounds()
    {
        var recipe = Recipe(Line(100));
        var normal = KitchenRules.Match(recipe, 2, [Batch(100, "g", 10)], Today, 3);
        recipe.IsFavorite = true;
        var urgent = KitchenRules.Match(recipe, 2, [Batch(100, "g", 1)], Today, 3);
        Assert.True(urgent.Score > normal.Score);
        Assert.InRange(urgent.Score, 0, 100);
    }
}
