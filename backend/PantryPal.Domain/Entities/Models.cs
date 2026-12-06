namespace PantryPal.Domain.Entities;

public abstract class OwnedEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
}

public sealed class Ingredient : OwnedEntity
{
    public string Name { get; set; } = "";
    public string Category { get; set; } = "Other";
    public string DefaultUnit { get; set; } = "g";
    public string Aliases { get; set; } = "";
}

public sealed class StorageLocation : OwnedEntity
{
    public string Name { get; set; } = "";
    public string Type { get; set; } = "Cupboard";
}

public sealed class UserPreferences : OwnedEntity
{
    public int WarningDays { get; set; } = 3;
    public string TimeZone { get; set; } = "UTC";
    public string DietaryPreferences { get; set; } = "";
    public int DefaultServings { get; set; } = 2;
    public decimal LowStockThreshold { get; set; } = 1;
}

public sealed class PantryItem : OwnedEntity
{
    public Guid IngredientId { get; set; }
    public Guid StorageLocationId { get; set; }
    public decimal Quantity { get; set; }
    public string Unit { get; set; } = "g";
    public DateOnly PurchaseDate { get; set; }
    public DateOnly? ExpirationDate { get; set; }
    public string Notes { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public Guid Version { get; set; } = Guid.NewGuid();
    public bool IsDeleted { get; set; }
}

public sealed class InventoryTransaction : OwnedEntity
{
    public Guid PantryItemId { get; set; }
    public decimal QuantityChange { get; set; }
    public string Unit { get; set; } = "g";
    public string Type { get; set; } = "Added";
    public string Reason { get; set; } = "";
    public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class Recipe : OwnedEntity
{
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string Category { get; set; } = "Dinner";
    public int Servings { get; set; } = 2;
    public int PreparationTimeMinutes { get; set; } = 20;
    public string Instructions { get; set; } = "";
    public bool IsFavorite { get; set; }
    public List<RecipeIngredient> Ingredients { get; set; } = [];
}

public sealed class RecipeIngredient
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid RecipeId { get; set; }
    public Guid IngredientId { get; set; }
    public decimal Quantity { get; set; }
    public string Unit { get; set; } = "g";
    public bool Optional { get; set; }
}

public sealed class MealPlan : OwnedEntity
{
    public string Name { get; set; } = "My week";
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public List<MealPlanItem> Items { get; set; } = [];
}

public sealed class MealPlanItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid MealPlanId { get; set; }
    public Guid RecipeId { get; set; }
    public DateOnly Date { get; set; }
    public string MealType { get; set; } = "Dinner";
    public int Servings { get; set; } = 2;
}

public sealed class ShoppingList : OwnedEntity
{
    public string Name { get; set; } = "Weekly groceries";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public List<ShoppingListItem> Items { get; set; } = [];
}

public sealed class ShoppingListItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ShoppingListId { get; set; }
    public Guid? IngredientId { get; set; }
    public string Name { get; set; } = "";
    public string Category { get; set; } = "Other";
    public decimal Quantity { get; set; }
    public string Unit { get; set; } = "pieces";
    public bool IsChecked { get; set; }
    public bool AddedToPantry { get; set; }
}

public sealed class ApiToken : OwnedEntity
{
    public string Name { get; set; } = "Local MCP";
    public string Hash { get; set; } = "";
    public DateTimeOffset ExpiresAt { get; set; }
}

public sealed class AIConversation : OwnedEntity
{
    public string Title { get; set; } = "Kitchen conversation";
    public string Provider { get; set; } = "Disabled";
    public string Model { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public List<AIConversationMessage> Messages { get; set; } = [];
}

public sealed class AIConversationMessage
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ConversationId { get; set; }
    public string Role { get; set; } = "user";
    public string Content { get; set; } = "";
    public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.UtcNow;
}
