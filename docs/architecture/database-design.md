# Database design

The executable schema lives in `KitchenDbContext` and the initial EF migration. PostgreSQL, not an in-memory substitute, is used by integration tests.

```mermaid
erDiagram
    AppUser ||--|| UserPreferences : configures
    AppUser ||--o{ Ingredient : owns
    AppUser ||--o{ StorageLocation : owns
    AppUser ||--o{ PantryItem : owns
    Ingredient ||--o{ PantryItem : identifies
    StorageLocation ||--o{ PantryItem : stores
    PantryItem ||--o{ InventoryTransaction : audits
    AppUser ||--o{ Recipe : saves
    Recipe ||--|{ RecipeIngredient : requires
    Ingredient ||--o{ RecipeIngredient : references
    AppUser ||--o{ MealPlan : plans
    MealPlan ||--o{ MealPlanItem : contains
    Recipe ||--o{ MealPlanItem : schedules
    AppUser ||--o{ ShoppingList : shops
    ShoppingList ||--o{ ShoppingListItem : contains
    Ingredient o|--o{ ShoppingListItem : optionally_identifies
    AppUser ||--o{ ApiToken : authorizes
    AppUser ||--o{ AIConversation : discusses
    AIConversation ||--o{ AIConversationMessage : contains

    AppUser {
        uuid Id PK
        string Email
        string PasswordHash
        string DisplayName
    }
    UserPreferences {
        uuid Id PK
        uuid UserId FK
        int WarningDays
        string TimeZone
        string DietaryPreferences
        int DefaultServings
        decimal LowStockThreshold
    }
    Ingredient {
        uuid Id PK
        uuid UserId FK
        string Name
        string Category
        string DefaultUnit
        string Aliases
    }
    StorageLocation {
        uuid Id PK
        uuid UserId FK
        string Name
        string Type
    }
    PantryItem {
        uuid Id PK
        uuid UserId FK
        uuid IngredientId FK
        uuid StorageLocationId FK
        decimal Quantity
        string Unit
        date PurchaseDate
        date ExpirationDate
        string Notes
        timestamptz CreatedAt
        uuid Version
        bool IsDeleted
    }
    InventoryTransaction {
        uuid Id PK
        uuid UserId FK
        uuid PantryItemId FK
        decimal QuantityChange
        string Unit
        string Type
        string Reason
        timestamptz Timestamp
    }
    Recipe {
        uuid Id PK
        uuid UserId FK
        string Name
        string Description
        string Category
        int Servings
        int PreparationTimeMinutes
        string Instructions
        bool IsFavorite
    }
    RecipeIngredient {
        uuid Id PK
        uuid RecipeId FK
        uuid IngredientId FK
        decimal Quantity
        string Unit
        bool Optional
    }
    MealPlan {
        uuid Id PK
        uuid UserId FK
        string Name
        date StartDate
        date EndDate
    }
    MealPlanItem {
        uuid Id PK
        uuid MealPlanId FK
        uuid RecipeId FK
        date Date
        string MealType
        int Servings
    }
    ShoppingList {
        uuid Id PK
        uuid UserId FK
        string Name
        timestamptz CreatedAt
    }
    ShoppingListItem {
        uuid Id PK
        uuid ShoppingListId FK
        uuid IngredientId FK
        string Name
        string Category
        decimal Quantity
        string Unit
        bool IsChecked
        bool AddedToPantry
    }
    ApiToken {
        uuid Id PK
        uuid UserId FK
        string Name
        string Hash
        timestamptz ExpiresAt
    }
    AIConversation {
        uuid Id PK
        uuid UserId FK
        string Title
        string Provider
        string Model
        timestamptz CreatedAt
    }
    AIConversationMessage {
        uuid Id PK
        uuid ConversationId FK
        string Role
        string Content
        timestamptz Timestamp
    }
```

## Constraints and indexes

- User-owned tables have a `UserId` index and `(UserId, Id)` alternate key. All owned roots reference Identity users.
- Pantry-to-ingredient, pantry-to-location, and transaction-to-batch foreign keys include `UserId`, preventing cross-owner references at the database layer.
- Recipe/shopping child ingredient references are checked under the authenticated owner by application services; children are accessed only through owned roots. Their current database FK is by ingredient ID rather than a composite tenant key.
- Catalogue names and storage names are unique per user. Case-insensitive duplicate checks run under the user's write lock; PostgreSQL's current unique index is case-sensitive as a second boundary, not a substitute for validation.
- `Quantity >= 0` is enforced for pantry batches; recipe and shopping line quantities must be positive.
- `PantryItem.Version` is an optimistic concurrency token. GUID entity IDs are assigned by the application and configured `ValueGeneratedNever`.
- Indexes cover `(UserId, ExpirationDate)`, `(UserId, Timestamp)`, `(UserId, StartDate)`, foreign keys, and API-token hashes. Preferences are unique by user.
- Decimal amounts use `numeric(28,12)`. Calendar dates use `date`; audit/creation timestamps use UTC `timestamptz`.
- Expiration status is derived, never persisted. Timezone preference controls today's date.
- Removed batches remain with zero quantity and `IsDeleted=true`, preserving the audit relationship. Referenced ingredients and locations cannot be hard deleted.
- Recipe ingredients, meal-plan items, shopping-list items, and conversation messages cascade on removal of their owned root. Planned recipes cannot be deleted until removed from plans.

## Intentionally deferred schema

`UploadedFile`, extraction proposals, notification deliveries, receipt prices, and provider token/cost accounting are not empty placeholder tables. Add them with the corresponding reviewed workflows and migrations. Aliases are descriptive text in this release, not a normalized synonym/substitution graph.
