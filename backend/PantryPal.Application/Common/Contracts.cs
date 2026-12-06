using Microsoft.EntityFrameworkCore;
using PantryPal.Domain.Entities;

namespace PantryPal.Application.Common;

public interface ICurrentUser { Guid Id { get; } }

public interface IKitchenDatabase
{
    DbSet<Ingredient> Ingredients { get; }
    DbSet<StorageLocation> Locations { get; }
    DbSet<UserPreferences> Preferences { get; }
    DbSet<PantryItem> PantryItems { get; }
    DbSet<InventoryTransaction> Transactions { get; }
    DbSet<Recipe> Recipes { get; }
    DbSet<MealPlan> MealPlans { get; }
    DbSet<ShoppingList> ShoppingLists { get; }
    DbSet<AIConversation> Conversations { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    Task<T> Write<T>(Guid userId, Func<Task<T>> operation, CancellationToken cancellationToken = default);
}

public record IngredientInput(string Name, string Category, string DefaultUnit, string Aliases = "");
public record PantryInput(Guid IngredientId, Guid StorageLocationId, decimal Quantity, string Unit,
    DateOnly PurchaseDate, DateOnly? ExpirationDate, string Notes = "", Guid? Version = null);
public record ConsumeInput(decimal Quantity, string Unit, string Reason = "Used for cooking");
public record AdjustmentInput(decimal Quantity, string Reason);
public record RecipeLineInput(Guid IngredientId, decimal Quantity, string Unit, bool Optional = false);
public record RecipeInput(string Name, string Description, string Category, int Servings, int PreparationTimeMinutes,
    string Instructions, List<RecipeLineInput> Ingredients);
public record MealInput(Guid RecipeId, DateOnly Date, string MealType, int Servings);
public record MealPlanInput(string Name, DateOnly StartDate, DateOnly EndDate, List<MealInput> Items);
public record ShoppingInput(Guid? IngredientId, string Name, decimal Quantity, string Unit, string Category = "Other", bool IsChecked = false);
public record PurchaseInput(bool AddToPantry, Guid? StorageLocationId, DateOnly? ExpirationDate);
public record GenerateShoppingInput(Guid? MealPlanId, Guid? RecipeId, int? Servings, string Name = "Weekly groceries");
public record PreferencesInput(int WarningDays, string TimeZone, string DietaryPreferences, int DefaultServings, decimal LowStockThreshold);
public record NamedInput(string Name);
public record LocationInput(string Name, string Type);
