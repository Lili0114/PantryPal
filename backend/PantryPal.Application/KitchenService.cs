using Microsoft.EntityFrameworkCore;
using PantryPal.Application.Common;
using PantryPal.Domain.Entities;
using PantryPal.Domain.Rules;

namespace PantryPal.Application;

public sealed class KitchenService(IKitchenDatabase database, ICurrentUser currentUser, TimeProvider clock)
{
    public Guid UserId => currentUser.Id;
    private IQueryable<T> Mine<T>(DbSet<T> set) where T : OwnedEntity => set.Where(entity => entity.UserId == UserId);
    private async Task<T> Find<T>(DbSet<T> set, Guid id) where T : OwnedEntity =>
        await Mine(set).FirstOrDefaultAsync(entity => entity.Id == id) ?? throw new KeyNotFoundException("Not found.");
    private Task<T> Write<T>(Func<Task<T>> operation) => database.Write(UserId, operation);

    public static string Text(string? value, string field, int max = 120)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Trim().Length > max)
            throw new DomainException($"{field} is required and must be at most {max} characters.");
        return value.Trim();
    }
    public static void Quantity(decimal quantity, string unit, bool allowZero = false)
    {
        if (quantity < 0 || (!allowZero && quantity == 0) || quantity > 1_000_000 || decimal.Round(quantity, 6) != quantity)
            throw new DomainException("Quantity must be positive, at most 1,000,000, with at most six decimal places.");
        if (!Units.IsValid(unit)) throw new DomainException("Unsupported unit.");
    }
    private static string OptionalText(string? text, int max = 2000)
    {
        if (text?.Length > max) throw new DomainException($"Text must not exceed {max} characters.");
        return text?.Trim() ?? "";
    }

    public async Task<UserPreferences> GetPreferences() => await Mine(database.Preferences).AsNoTracking().SingleAsync();
    public async Task<DateOnly> Today()
    {
        var preferences = await GetPreferences();
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(clock.GetUtcNow(), TimeZoneInfo.FindSystemTimeZoneById(preferences.TimeZone)).DateTime);
    }
    public Task<UserPreferences> SavePreferences(PreferencesInput input) => Write(async () =>
    {
        if (input.WarningDays is < 0 or > 30 || input.DefaultServings is < 1 or > 100 || input.LowStockThreshold is < 0 or > 1000)
            throw new DomainException("Invalid preference values.");
        var timeZone = Text(input.TimeZone, "Time zone", 100);
        try { _ = TimeZoneInfo.FindSystemTimeZoneById(timeZone); }
        catch (TimeZoneNotFoundException) { throw new DomainException("Unknown time zone."); }
        var preferences = await Mine(database.Preferences).SingleAsync();
        preferences.WarningDays = input.WarningDays;
        preferences.TimeZone = timeZone;
        preferences.DefaultServings = input.DefaultServings;
        preferences.DietaryPreferences = OptionalText(input.DietaryPreferences, 500);
        preferences.LowStockThreshold = input.LowStockThreshold;
        await database.SaveChangesAsync();
        return preferences;
    });

    public Task<List<Ingredient>> Ingredients() => Mine(database.Ingredients).AsNoTracking().OrderBy(item => item.Name).ToListAsync();
    public Task<Ingredient> SaveIngredient(IngredientInput input, Guid? id = null) => Write(async () =>
    {
        var name = Text(input.Name, "Ingredient name");
        if (await Mine(database.Ingredients).AnyAsync(item => item.Name.ToLower() == name.ToLower() && item.Id != id))
            throw new DomainException("An ingredient with that name already exists.");
        if (!Units.IsValid(input.DefaultUnit)) throw new DomainException("Unsupported unit.");
        var ingredient = id.HasValue ? await Find(database.Ingredients, id.Value) : new Ingredient { UserId = UserId };
        ingredient.Name = name;
        ingredient.Category = Text(input.Category, "Category", 60);
        ingredient.DefaultUnit = input.DefaultUnit;
        ingredient.Aliases = OptionalText(input.Aliases, 500);
        if (!id.HasValue) database.Ingredients.Add(ingredient);
        await database.SaveChangesAsync();
        return ingredient;
    });
    public Task<bool> DeleteIngredient(Guid id) => Write(async () =>
    {
        var ingredient = await Find(database.Ingredients, id);
        if (await Mine(database.PantryItems).AnyAsync(item => item.IngredientId == id)
            || await Mine(database.Recipes).AnyAsync(recipe => recipe.Ingredients.Any(line => line.IngredientId == id))
            || await Mine(database.ShoppingLists).AnyAsync(list => list.Items.Any(item => item.IngredientId == id)))
            throw new DomainException("This ingredient is referenced by inventory, history, recipes, or shopping lists.");
        database.Ingredients.Remove(ingredient);
        await database.SaveChangesAsync();
        return true;
    });
    public Task<List<StorageLocation>> Locations() => Mine(database.Locations).AsNoTracking().OrderBy(location => location.Name).ToListAsync();
    public Task<StorageLocation> SaveLocation(LocationInput input, Guid? id = null) => Write(async () =>
    {
        var name = Text(input.Name, "Location name", 60);
        if (await Mine(database.Locations).AnyAsync(location => location.Name.ToLower() == name.ToLower() && location.Id != id))
            throw new DomainException("That location already exists.");
        if (!new[] { "Fridge", "Freezer", "Cupboard", "Custom" }.Contains(input.Type)) throw new DomainException("Invalid location type.");
        var location = id.HasValue ? await Find(database.Locations, id.Value) : new StorageLocation { UserId = UserId };
        location.Name = name;
        location.Type = input.Type;
        if (!id.HasValue) database.Locations.Add(location);
        await database.SaveChangesAsync();
        return location;
    });
    public Task<bool> DeleteLocation(Guid id) => Write(async () =>
    {
        var location = await Find(database.Locations, id);
        if (await Mine(database.PantryItems).AnyAsync(item => item.StorageLocationId == id))
            throw new DomainException("Move inventory batches before deleting this location. Historical locations are retained.");
        database.Locations.Remove(location);
        await database.SaveChangesAsync();
        return true;
    });

    public Task<List<PantryItem>> Inventory() => Mine(database.PantryItems).AsNoTracking().Where(item => !item.IsDeleted).ToListAsync();
    public async Task<object> Pantry(string? query = null, string? category = null, Guid? location = null,
        string? status = null, bool availableOnly = false, int page = 1, int pageSize = 100)
    {
        if (page is < 1 or > 10000 || pageSize is < 1 or > 200) throw new DomainException("Page must be 1–10,000; pageSize must be 1–200.");
        var preferences = await GetPreferences();
        var today = await Today();
        var ingredients = (await Ingredients()).ToDictionary(item => item.Id);
        var locations = (await Locations()).ToDictionary(item => item.Id);
        var rows = (await Inventory()).Select(item => new
        {
            item.Id, item.IngredientId, Name = ingredients[item.IngredientId].Name, Category = ingredients[item.IngredientId].Category,
            item.StorageLocationId, Location = locations[item.StorageLocationId].Name, item.Quantity, item.Unit,
            item.PurchaseDate, item.ExpirationDate, item.Notes, item.Version, item.CreatedAt,
            Status = KitchenRules.ExpirationStatus(item.ExpirationDate, today, preferences.WarningDays)
        }).Where(item => (string.IsNullOrWhiteSpace(query) || item.Name.Contains(query, StringComparison.OrdinalIgnoreCase))
            && (string.IsNullOrWhiteSpace(category) || item.Category.Equals(category, StringComparison.OrdinalIgnoreCase))
            && (location == null || item.StorageLocationId == location)
            && (string.IsNullOrWhiteSpace(status) || item.Status == status)
            && (!availableOnly || item.Quantity > 0)).OrderBy(item => item.ExpirationDate ?? DateOnly.MaxValue).ThenBy(item => item.Name).ToList();
        return new { Items = rows.Skip((page - 1) * pageSize).Take(pageSize), Total = rows.Count, Page = page, PageSize = pageSize };
    }
    public async Task<object> Expiring(int daysAhead = 3)
    {
        if (daysAhead is < 0 or > 365) throw new DomainException("Days ahead must be between 0 and 365.");
        var today = await Today();
        var ingredients = (await Ingredients()).ToDictionary(item => item.Id);
        return (await Inventory()).Where(item => item.Quantity > 0 && item.ExpirationDate != null && item.ExpirationDate <= today.AddDays(daysAhead))
            .OrderBy(item => item.ExpirationDate).Select(item => new { item.Id, Name = ingredients[item.IngredientId].Name,
                item.Quantity, item.Unit, item.ExpirationDate, Status = KitchenRules.ExpirationStatus(item.ExpirationDate, today, daysAhead) });
    }
    public async Task<PantryItem> GetPantryItem(Guid id) => await Mine(database.PantryItems).AsNoTracking()
        .FirstOrDefaultAsync(item => item.Id == id && !item.IsDeleted) ?? throw new KeyNotFoundException("Not found.");

    private void Audit(PantryItem item, decimal change, string type, string reason)
    {
        item.Version = Guid.NewGuid();
        database.Transactions.Add(new InventoryTransaction { UserId = UserId, PantryItemId = item.Id,
            QuantityChange = change, Unit = item.Unit, Type = type, Reason = reason, Timestamp = clock.GetUtcNow() });
    }
    private async Task<PantryItem> AddBatch(PantryInput input)
    {
        Quantity(input.Quantity, input.Unit);
        await Find(database.Ingredients, input.IngredientId);
        await Find(database.Locations, input.StorageLocationId);
        var item = new PantryItem { UserId = UserId, IngredientId = input.IngredientId, StorageLocationId = input.StorageLocationId,
            Quantity = input.Quantity, Unit = input.Unit, PurchaseDate = input.PurchaseDate,
            ExpirationDate = input.ExpirationDate, Notes = OptionalText(input.Notes), CreatedAt = clock.GetUtcNow() };
        database.PantryItems.Add(item);
        Audit(item, item.Quantity, "Added", "Added to pantry");
        return item;
    }
    public Task<PantryItem> SavePantryItem(PantryInput input, Guid? id = null) => Write(async () =>
    {
        PantryItem item;
        if (!id.HasValue) item = await AddBatch(input);
        else
        {
            item = await Find(database.PantryItems, id.Value);
            if (item.IsDeleted) throw new KeyNotFoundException("Not found.");
            if (input.Version != item.Version) throw new DbUpdateConcurrencyException("This batch changed. Reload before editing.");
            Quantity(input.Quantity, input.Unit, true);
            await Find(database.Locations, input.StorageLocationId);
            if (input.IngredientId != item.IngredientId || input.Unit != item.Unit)
                throw new DomainException("A batch's ingredient and unit cannot change. Create a new batch instead.");
            var difference = input.Quantity - item.Quantity;
            item.Quantity = input.Quantity;
            item.StorageLocationId = input.StorageLocationId;
            item.PurchaseDate = input.PurchaseDate;
            item.ExpirationDate = input.ExpirationDate;
            item.Notes = OptionalText(input.Notes);
            Audit(item, difference, "Adjusted", "Batch edited");
        }
        await database.SaveChangesAsync();
        return item;
    });
    public Task<bool> DeletePantryItem(Guid id) => Write(async () =>
    {
        var item = await Find(database.PantryItems, id);
        if (item.IsDeleted) throw new KeyNotFoundException("Not found.");
        Audit(item, -item.Quantity, "Removed", "Batch removed by user");
        item.Quantity = 0;
        item.IsDeleted = true;
        await database.SaveChangesAsync();
        return true;
    });
    public Task<object> Consume(Guid ingredientId, ConsumeInput input) => Write<object>(async () =>
    {
        Quantity(input.Quantity, input.Unit);
        await Find(database.Ingredients, ingredientId);
        var batches = await Mine(database.PantryItems).Where(item => !item.IsDeleted && item.IngredientId == ingredientId).ToListAsync();
        var plan = KitchenRules.PlanConsumption(batches, ingredientId, input.Quantity, input.Unit, await Today());
        foreach (var use in plan)
        {
            var batch = batches.Single(item => item.Id == use.PantryItemId);
            batch.Quantity -= use.Quantity;
            Audit(batch, -use.Quantity, "Consumed", OptionalText(input.Reason));
        }
        await database.SaveChangesAsync();
        return new { Consumed = plan };
    });
    public async Task<object> ConsumeBatchIngredient(Guid id, ConsumeInput input)
    {
        var item = await GetPantryItem(id);
        return await Consume(item.IngredientId, input);
    }
    public Task<PantryItem> Discard(Guid id, AdjustmentInput input) => Write(async () =>
    {
        var item = await Find(database.PantryItems, id);
        if (item.IsDeleted) throw new KeyNotFoundException("Not found.");
        Quantity(input.Quantity, item.Unit);
        if (input.Quantity > item.Quantity) throw new DomainException("Cannot discard more than the batch contains.");
        item.Quantity -= input.Quantity;
        Audit(item, -input.Quantity, "Discarded", Text(input.Reason, "Reason", 2000));
        await database.SaveChangesAsync();
        return item;
    });
    public async Task<object> History(int page = 1, int pageSize = 50)
    {
        if (page is < 1 or > 10000 || pageSize is < 1 or > 200) throw new DomainException("Invalid pagination.");
        var rows = from transaction in Mine(database.Transactions).AsNoTracking()
                   join batch in Mine(database.PantryItems) on transaction.PantryItemId equals batch.Id
                   join ingredient in Mine(database.Ingredients) on batch.IngredientId equals ingredient.Id
                   orderby transaction.Timestamp descending
                   select new { transaction.Id, transaction.PantryItemId, ingredient.Name, transaction.QuantityChange,
                       transaction.Unit, transaction.Type, transaction.Reason, transaction.Timestamp };
        return new { Items = await rows.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(), Total = await rows.CountAsync() };
    }

    public Task<List<Recipe>> Recipes() => Mine(database.Recipes).AsNoTracking().Include(recipe => recipe.Ingredients).OrderBy(recipe => recipe.Name).ToListAsync();
    public async Task<Recipe> GetRecipe(Guid id) => await Mine(database.Recipes).AsNoTracking().Include(recipe => recipe.Ingredients)
        .FirstOrDefaultAsync(recipe => recipe.Id == id) ?? throw new KeyNotFoundException("Not found.");
    public async Task<object> Matches(int? servings = null, int? maxTime = null)
    {
        if (servings is < 1 or > 100 || maxTime is < 1 or > 1440) throw new DomainException("Invalid servings or preparation time.");
        var inventory = await Inventory();
        var today = await Today();
        var preferences = await GetPreferences();
        return (await Recipes()).Where(recipe => maxTime == null || recipe.PreparationTimeMinutes <= maxTime)
            .Select(recipe => new { Recipe = recipe, Match = KitchenRules.Match(recipe, servings ?? recipe.Servings, inventory, today, preferences.WarningDays) })
            .OrderByDescending(result => result.Match.Score);
    }
    public Task<Recipe> SaveRecipe(RecipeInput input, Guid? id = null) => Write(async () =>
    {
        if (input.Servings is < 1 or > 100 || input.PreparationTimeMinutes is < 1 or > 1440 || input.Ingredients is not { Count: > 0 and <= 100 })
            throw new DomainException("Provide 1–100 servings, 1–1440 minutes, and 1–100 ingredients.");
        foreach (var line in input.Ingredients)
        {
            if (line is null) throw new DomainException("Recipe ingredients cannot contain empty entries.");
            Quantity(line.Quantity, line.Unit);
            await Find(database.Ingredients, line.IngredientId);
        }
        var recipe = id.HasValue ? await Mine(database.Recipes).Include(recipe => recipe.Ingredients).FirstOrDefaultAsync(recipe => recipe.Id == id)
            ?? throw new KeyNotFoundException("Not found.") : new Recipe { UserId = UserId };
        recipe.Name = Text(input.Name, "Recipe name");
        recipe.Description = OptionalText(input.Description);
        recipe.Category = Text(input.Category, "Category", 60);
        recipe.Servings = input.Servings;
        recipe.PreparationTimeMinutes = input.PreparationTimeMinutes;
        recipe.Instructions = Text(input.Instructions, "Instructions", 20000);
        recipe.Ingredients.Clear();
        recipe.Ingredients.AddRange(input.Ingredients.Select(line => new RecipeIngredient
            { IngredientId = line.IngredientId, Quantity = line.Quantity, Unit = line.Unit, Optional = line.Optional }));
        if (!id.HasValue) database.Recipes.Add(recipe);
        await database.SaveChangesAsync();
        return recipe;
    });
    public Task<bool> DeleteRecipe(Guid id) => Write(async () =>
    {
        var recipe = await Find(database.Recipes, id);
        if (await Mine(database.MealPlans).AnyAsync(plan => plan.Items.Any(item => item.RecipeId == id)))
            throw new DomainException("Remove this recipe from meal plans before deleting it.");
        database.Recipes.Remove(recipe);
        await database.SaveChangesAsync();
        return true;
    });
    public Task<Recipe> Favorite(Guid id) => Write(async () =>
    {
        var recipe = await Find(database.Recipes, id);
        recipe.IsFavorite = !recipe.IsFavorite;
        await database.SaveChangesAsync();
        return recipe;
    });

    public Task<List<MealPlan>> MealPlans() => Mine(database.MealPlans).AsNoTracking().Include(plan => plan.Items).OrderBy(plan => plan.StartDate).ToListAsync();
    public Task<MealPlan> SaveMealPlan(MealPlanInput input, Guid? id = null) => Write(async () =>
    {
        if (input.EndDate < input.StartDate || input.EndDate.DayNumber - input.StartDate.DayNumber > 31 || input.Items is not { Count: <= 120 })
            throw new DomainException("Plans can span at most 32 days and include at most 120 meals.");
        foreach (var meal in input.Items)
        {
            if (meal is null) throw new DomainException("Meal plans cannot contain empty entries.");
            await Find(database.Recipes, meal.RecipeId);
            if (meal.Date < input.StartDate || meal.Date > input.EndDate || meal.Servings is < 1 or > 100
                || !new[] { "Breakfast", "Lunch", "Dinner", "Other" }.Contains(meal.MealType))
                throw new DomainException("Invalid meal date, type, or servings.");
        }
        var plan = id.HasValue ? await Mine(database.MealPlans).Include(plan => plan.Items).FirstOrDefaultAsync(plan => plan.Id == id)
            ?? throw new KeyNotFoundException("Not found.") : new MealPlan { UserId = UserId };
        plan.Name = Text(input.Name, "Plan name");
        plan.StartDate = input.StartDate;
        plan.EndDate = input.EndDate;
        plan.Items.Clear();
        plan.Items.AddRange(input.Items.Select(meal => new MealPlanItem
            { RecipeId = meal.RecipeId, Date = meal.Date, MealType = meal.MealType, Servings = meal.Servings }));
        if (!id.HasValue) database.MealPlans.Add(plan);
        await database.SaveChangesAsync();
        return plan;
    });
    public Task<bool> DeleteMealPlan(Guid id) => Write(async () =>
    {
        database.MealPlans.Remove(await Find(database.MealPlans, id));
        await database.SaveChangesAsync();
        return true;
    });

    public Task<List<ShoppingList>> ShoppingLists() => Mine(database.ShoppingLists).AsNoTracking().Include(list => list.Items).OrderByDescending(list => list.CreatedAt).ToListAsync();
    private async Task<ShoppingList> GetList(Guid id) => await Mine(database.ShoppingLists).Include(list => list.Items)
        .FirstOrDefaultAsync(list => list.Id == id) ?? throw new KeyNotFoundException("Not found.");
    public Task<ShoppingList> CreateShoppingList(string name) => Write(async () =>
    {
        var list = new ShoppingList { UserId = UserId, Name = Text(name, "List name") };
        database.ShoppingLists.Add(list);
        await database.SaveChangesAsync();
        return list;
    });
    public Task<ShoppingListItem> SaveShoppingItem(Guid listId, ShoppingInput input, Guid? itemId = null) => Write(async () =>
    {
        var list = await GetList(listId);
        Quantity(input.Quantity, input.Unit);
        var ingredient = input.IngredientId.HasValue ? await Find(database.Ingredients, input.IngredientId.Value) : null;
        var item = itemId.HasValue ? list.Items.FirstOrDefault(item => item.Id == itemId) ?? throw new KeyNotFoundException("Not found.") : new ShoppingListItem();
        if (item.AddedToPantry) throw new DomainException("Purchased inventory entries are locked. Add a new item instead.");
        item.IngredientId = ingredient?.Id;
        item.Name = ingredient?.Name ?? Text(input.Name, "Item name");
        item.Category = ingredient?.Category ?? Text(input.Category, "Category", 60);
        item.Quantity = input.Quantity;
        item.Unit = input.Unit;
        item.IsChecked = input.IsChecked;
        if (!itemId.HasValue) list.Items.Add(item);
        await database.SaveChangesAsync();
        return item;
    });
    public Task<bool> DeleteShoppingItem(Guid listId, Guid itemId) => Write(async () =>
    {
        var list = await GetList(listId);
        var item = list.Items.FirstOrDefault(item => item.Id == itemId) ?? throw new KeyNotFoundException("Not found.");
        list.Items.Remove(item);
        await database.SaveChangesAsync();
        return true;
    });
    public Task<bool> DeleteShoppingList(Guid id) => Write(async () =>
    {
        database.ShoppingLists.Remove(await Find(database.ShoppingLists, id));
        await database.SaveChangesAsync();
        return true;
    });
    public Task<ShoppingListItem> Purchase(Guid listId, Guid itemId, PurchaseInput input) => Write(async () =>
    {
        var list = await GetList(listId);
        var item = list.Items.FirstOrDefault(item => item.Id == itemId) ?? throw new KeyNotFoundException("Not found.");
        if (input.AddToPantry && !item.AddedToPantry)
        {
            if (item.IngredientId == null || input.StorageLocationId == null)
                throw new DomainException("Choose a catalogue ingredient and storage location before adding to inventory.");
            await AddBatch(new(item.IngredientId.Value, input.StorageLocationId.Value, item.Quantity, item.Unit,
                await Today(), input.ExpirationDate, "Purchased from shopping list"));
            item.AddedToPantry = true;
        }
        item.IsChecked = true;
        await database.SaveChangesAsync();
        return item;
    });
    public Task<ShoppingList> GenerateShopping(GenerateShoppingInput input) => Write(async () =>
    {
        if (input.MealPlanId.HasValue == input.RecipeId.HasValue) throw new DomainException("Choose exactly one recipe or meal plan.");
        var requirements = new List<Requirement>();
        if (input.RecipeId.HasValue)
        {
            var recipe = await GetRecipe(input.RecipeId.Value);
            requirements.AddRange(KitchenRules.Requirements(recipe, input.Servings ?? recipe.Servings));
        }
        else
        {
            var plan = await Mine(database.MealPlans).AsNoTracking().Include(plan => plan.Items)
                .FirstOrDefaultAsync(plan => plan.Id == input.MealPlanId) ?? throw new KeyNotFoundException("Not found.");
            foreach (var meal in plan.Items) requirements.AddRange(KitchenRules.Requirements(await GetRecipe(meal.RecipeId), meal.Servings));
        }
        var missing = KitchenRules.Missing(requirements, await Inventory(), await Today());
        var ingredients = (await Ingredients()).ToDictionary(ingredient => ingredient.Id);
        var list = new ShoppingList { UserId = UserId, Name = Text(input.Name, "List name"),
            Items = missing.Select(item => new ShoppingListItem { IngredientId = item.IngredientId,
                Name = ingredients[item.IngredientId].Name, Category = ingredients[item.IngredientId].Category,
                Quantity = decimal.Ceiling(item.Quantity * 1_000_000m) / 1_000_000m, Unit = item.Unit }).ToList() };
        database.ShoppingLists.Add(list);
        await database.SaveChangesAsync();
        return list;
    });

    public async Task<object> Dashboard()
    {
        var items = await Inventory();
        var today = await Today();
        var preferences = await GetPreferences();
        var shopping = await ShoppingLists();
        return new { Today = today, TotalBatches = items.Count(item => item.Quantity > 0),
            ExpiringSoon = items.Count(item => item.Quantity > 0 && KitchenRules.ExpirationStatus(item.ExpirationDate, today, preferences.WarningDays) == "ExpiringSoon"),
            Expired = items.Count(item => item.Quantity > 0 && item.ExpirationDate < today),
            LowStock = items.GroupBy(item => (item.IngredientId, Unit: Units.Base(item.Unit)))
                .Count(group => group.Where(item => KitchenRules.Usable(item, today)).Sum(item => Units.Convert(item.Quantity, item.Unit, group.Key.Unit)) <= preferences.LowStockThreshold),
            ShoppingRemaining = shopping.Sum(list => list.Items.Count(item => !item.IsChecked)),
            RecipeCount = await Mine(database.Recipes).CountAsync() };
    }
    public async Task<object> Insights()
    {
        var transactions = await Mine(database.Transactions).AsNoTracking().ToListAsync();
        return new { TotalActions = transactions.Count,
            Consumed = transactions.Count(transaction => transaction.Type == "Consumed"),
            Discarded = transactions.Count(transaction => transaction.Type == "Discarded"),
            ByUnit = transactions.Where(transaction => transaction.Type is "Consumed" or "Discarded")
                .GroupBy(transaction => new { transaction.Type, Unit = Units.Base(transaction.Unit) })
                .Select(group => new { group.Key.Type, group.Key.Unit, Quantity = -group.Sum(transaction => Units.Convert(transaction.QuantityChange, transaction.Unit, group.Key.Unit)) }) };
    }
}
