using Microsoft.EntityFrameworkCore;
using PantryPal.Domain.Entities;
using PantryPal.Domain.Rules;

namespace PantryPal.Infrastructure.Persistence;

public static class SampleKitchen
{
    public static async Task InitializeUser(KitchenDbContext database, Guid userId)
    {
        database.Preferences.Add(new UserPreferences { UserId = userId });
        database.Locations.AddRange(new[] { "Fridge", "Freezer", "Cupboard" }
            .Select(name => new StorageLocation { UserId = userId, Name = name, Type = name }));
        await database.SaveChangesAsync();
    }

    public static Task<bool> Seed(KitchenDbContext database, Guid userId, DateOnly today) => database.Write(userId, async () =>
    {
        if (await database.Ingredients.AnyAsync(ingredient => ingredient.UserId == userId)
            || await database.Recipes.AnyAsync(recipe => recipe.UserId == userId))
            throw new DomainException("Sample data can only be added to an empty kitchen.");
        var locations = (await database.Locations.Where(location => location.UserId == userId).ToListAsync())
            .GroupBy(location => location.Type).ToDictionary(group => group.Key, group => group.First());
        foreach (var type in new[] { "Fridge", "Freezer", "Cupboard" })
        {
            if (locations.ContainsKey(type)) continue;
            var location = new StorageLocation { UserId = userId, Name = $"Sample {type}", Type = type };
            database.Locations.Add(location);
            locations.Add(type, location);
        }
        (string Name, string Category, string Unit, decimal Quantity, int Days, string Location)[] sample =
        {
            ("Baby spinach", "Vegetables", "g", 200m, 1, "Fridge"),
            ("Cherry tomatoes", "Vegetables", "g", 350m, 3, "Fridge"),
            ("Avocado", "Fruit", "pieces", 2m, 2, "Cupboard"),
            ("Eggs", "Dairy & eggs", "pieces", 6m, 12, "Fridge"),
            ("Greek yogurt", "Dairy & eggs", "g", 400m, 5, "Fridge"),
            ("Spaghetti", "Grains & pasta", "g", 500m, 180, "Cupboard"),
            ("Chickpeas", "Canned & dry", "g", 400m, 120, "Cupboard"),
            ("Feta", "Dairy & eggs", "g", 150m, 7, "Fridge"),
            ("Olive oil", "Oils & spices", "ml", 250m, 180, "Cupboard"),
            ("Garlic", "Vegetables", "pieces", 4m, 20, "Cupboard"),
            ("Sourdough bread", "Bakery", "pieces", 4m, 2, "Cupboard"),
            ("Lemon", "Fruit", "pieces", 1m, 14, "Fridge")
        };
        var ingredients = new Dictionary<string, Ingredient>();
        foreach (var entry in sample)
        {
            var ingredient = new Ingredient { UserId = userId, Name = entry.Name, Category = entry.Category, DefaultUnit = entry.Unit };
            ingredients.Add(entry.Name, ingredient);
            database.Ingredients.Add(ingredient);
            var batch = new PantryItem { UserId = userId, IngredientId = ingredient.Id, StorageLocationId = locations[entry.Location].Id,
                Quantity = entry.Quantity, Unit = entry.Unit, PurchaseDate = today.AddDays(-2), ExpirationDate = today.AddDays(entry.Days) };
            database.PantryItems.Add(batch);
            database.Transactions.Add(new InventoryTransaction { UserId = userId, PantryItemId = batch.Id,
                QuantityChange = batch.Quantity, Unit = batch.Unit, Type = "Added", Reason = "Sample kitchen — fictional data" });
        }
        Recipe MakeRecipe(string name, string description, int minutes, string category, string instructions,
            params (string Name, decimal Quantity, string Unit)[] lines) => new()
            {
                UserId = userId, Name = name, Description = description, PreparationTimeMinutes = minutes, Category = category,
                Instructions = instructions, Servings = 2, Ingredients = lines.Select(line => new RecipeIngredient
                    { IngredientId = ingredients[line.Name].Id, Quantity = line.Quantity, Unit = line.Unit }).ToList()
            };
        var pasta = MakeRecipe("Garden spinach pasta", "A little green, a little comfort. Your pantry's finest in one bowl.", 20, "Dinner",
            "1. Bring salted water to a boil and cook the spaghetti according to the package.\n2. Warm olive oil, add chopped garlic and halved tomatoes, and cook until softened.\n3. Fold in the spinach until wilted. Toss with pasta and a splash of cooking water.\n4. Finish with crumbled feta and serve.",
            ("Spaghetti", 200m, "g"), ("Baby spinach", 150m, "g"), ("Cherry tomatoes", 200m, "g"), ("Garlic", 2m, "pieces"), ("Olive oil", 20m, "ml"), ("Feta", 50m, "g"));
        pasta.IsFavorite = true;
        var toast = MakeRecipe("Avocado & egg toast", "A bright start, with creamy avocado and a perfectly cooked egg.", 15, "Breakfast",
            "1. Toast the sourdough.\n2. Mash avocado with lemon juice.\n3. Cook the eggs to your preference until safely cooked.\n4. Spread avocado onto toast and top with eggs.",
            ("Sourdough bread", 2m, "pieces"), ("Avocado", 1m, "pieces"), ("Eggs", 2m, "pieces"), ("Lemon", .5m, "pieces"));
        var salad = MakeRecipe("Mediterranean chickpea bowl", "Crunchy, colorful, and just right for a no-fuss lunch.", 10, "Lunch",
            "1. Drain and rinse cooked chickpeas.\n2. Halve tomatoes and roughly chop spinach.\n3. Toss with olive oil and lemon juice.\n4. Top with feta and serve.",
            ("Chickpeas", 400m, "g"), ("Cherry tomatoes", 200m, "g"), ("Baby spinach", 100m, "g"), ("Feta", 100m, "g"), ("Olive oil", 20m, "ml"), ("Lemon", 1m, "pieces"));
        database.Recipes.AddRange(pasta, toast, salad);
        var monday = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));
        database.MealPlans.Add(new MealPlan { UserId = userId, Name = "A delicious week", StartDate = monday, EndDate = monday.AddDays(6),
            Items = [new MealPlanItem { RecipeId = pasta.Id, Date = today, MealType = "Dinner", Servings = 2 }] });
        database.ShoppingLists.Add(new ShoppingList { UserId = userId, Name = "This week's top-ups", Items =
            [new ShoppingListItem { Name = "Oat milk", Quantity = 1, Unit = "l", Category = "Dairy & eggs" },
             new ShoppingListItem { IngredientId = ingredients["Lemon"].Id, Name = "Lemon", Quantity = 2, Unit = "pieces", Category = "Fruit" }] });
        await database.SaveChangesAsync();
        return true;
    });
}
