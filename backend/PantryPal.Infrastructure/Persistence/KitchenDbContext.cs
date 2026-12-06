using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using PantryPal.Application.Common;
using PantryPal.Domain.Entities;

namespace PantryPal.Infrastructure.Persistence;

public sealed class AppUser : IdentityUser<Guid>
{
    public string DisplayName { get; set; } = "Home cook";
}

public sealed class KitchenDbContext(DbContextOptions<KitchenDbContext> options)
    : IdentityDbContext<AppUser, IdentityRole<Guid>, Guid>(options), IKitchenDatabase
{
    public DbSet<Ingredient> Ingredients => Set<Ingredient>();
    public DbSet<StorageLocation> Locations => Set<StorageLocation>();
    public DbSet<UserPreferences> Preferences => Set<UserPreferences>();
    public DbSet<PantryItem> PantryItems => Set<PantryItem>();
    public DbSet<InventoryTransaction> Transactions => Set<InventoryTransaction>();
    public DbSet<Recipe> Recipes => Set<Recipe>();
    public DbSet<MealPlan> MealPlans => Set<MealPlan>();
    public DbSet<ShoppingList> ShoppingLists => Set<ShoppingList>();
    public DbSet<AIConversation> Conversations => Set<AIConversation>();
    public DbSet<ApiToken> ApiTokens => Set<ApiToken>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        foreach (var type in new[] { typeof(Ingredient), typeof(StorageLocation), typeof(UserPreferences), typeof(PantryItem),
            typeof(InventoryTransaction), typeof(Recipe), typeof(MealPlan), typeof(ShoppingList), typeof(AIConversation), typeof(ApiToken) })
        {
            builder.Entity(type).HasKey(nameof(OwnedEntity.Id));
            builder.Entity(type).Property(nameof(OwnedEntity.Id)).ValueGeneratedNever();
            builder.Entity(type).HasIndex(nameof(OwnedEntity.UserId));
            builder.Entity(type).HasAlternateKey(nameof(OwnedEntity.UserId), nameof(OwnedEntity.Id));
            builder.Entity(type).HasOne(typeof(AppUser)).WithMany().HasForeignKey(nameof(OwnedEntity.UserId)).OnDelete(DeleteBehavior.Cascade);
        }
        builder.Entity<Ingredient>().HasIndex(item => new { item.UserId, item.Name }).IsUnique();
        builder.Entity<Ingredient>().Property(item => item.Name).HasMaxLength(120);
        builder.Entity<StorageLocation>().HasIndex(item => new { item.UserId, item.Name }).IsUnique();
        builder.Entity<UserPreferences>().HasIndex(item => item.UserId).IsUnique();
        builder.Entity<PantryItem>().HasOne<Ingredient>().WithMany()
            .HasForeignKey(item => new { item.UserId, item.IngredientId }).HasPrincipalKey(item => new { item.UserId, item.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<PantryItem>().HasOne<StorageLocation>().WithMany()
            .HasForeignKey(item => new { item.UserId, item.StorageLocationId }).HasPrincipalKey(item => new { item.UserId, item.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<PantryItem>().HasIndex(item => new { item.UserId, item.ExpirationDate });
        builder.Entity<PantryItem>().Property(item => item.Version).IsConcurrencyToken();
        builder.Entity<PantryItem>().ToTable(table => table.HasCheckConstraint("CK_Pantry_Quantity", "\"Quantity\" >= 0"));
        builder.Entity<InventoryTransaction>().HasOne<PantryItem>().WithMany()
            .HasForeignKey(item => new { item.UserId, item.PantryItemId }).HasPrincipalKey(item => new { item.UserId, item.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<InventoryTransaction>().HasIndex(item => new { item.UserId, item.Timestamp });
        builder.Entity<Recipe>().HasMany(recipe => recipe.Ingredients).WithOne().HasForeignKey(item => item.RecipeId).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<RecipeIngredient>().HasOne<Ingredient>().WithMany().HasForeignKey(item => item.IngredientId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<RecipeIngredient>().ToTable(table => table.HasCheckConstraint("CK_RecipeIngredient_Quantity", "\"Quantity\" > 0"));
        builder.Entity<MealPlan>().HasMany(plan => plan.Items).WithOne().HasForeignKey(item => item.MealPlanId).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<MealPlan>().HasIndex(plan => new { plan.UserId, plan.StartDate });
        builder.Entity<MealPlanItem>().HasOne<Recipe>().WithMany().HasForeignKey(item => item.RecipeId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ShoppingList>().HasMany(list => list.Items).WithOne().HasForeignKey(item => item.ShoppingListId).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<ShoppingListItem>().HasOne<Ingredient>().WithMany().HasForeignKey(item => item.IngredientId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ShoppingListItem>().ToTable(table => table.HasCheckConstraint("CK_ShoppingItem_Quantity", "\"Quantity\" > 0"));
        builder.Entity<AIConversation>().HasMany(conversation => conversation.Messages).WithOne().HasForeignKey(message => message.ConversationId).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<ApiToken>().HasIndex(token => token.Hash).IsUnique();
        builder.Entity<RecipeIngredient>().Property(item => item.Id).ValueGeneratedNever();
        builder.Entity<MealPlanItem>().Property(item => item.Id).ValueGeneratedNever();
        builder.Entity<ShoppingListItem>().Property(item => item.Id).ValueGeneratedNever();
        builder.Entity<AIConversationMessage>().Property(item => item.Id).ValueGeneratedNever();
        foreach (var property in builder.Model.GetEntityTypes().SelectMany(entity => entity.GetProperties()).Where(property => property.ClrType == typeof(decimal)))
        {
            property.SetPrecision(28);
            property.SetScale(12);
        }
    }

    public async Task<T> Write<T>(Guid userId, Func<Task<T>> operation, CancellationToken cancellationToken = default)
    {
        await using var transaction = await Database.BeginTransactionAsync(cancellationToken);
        var lockKey = BitConverter.ToInt64(userId.ToByteArray(), 0);
        await Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({lockKey})", cancellationToken);
        var result = await operation();
        await transaction.CommitAsync(cancellationToken);
        return result;
    }
}
