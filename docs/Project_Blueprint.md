# PantryPal --- Product & Technical Implementation Blueprint

> An AI-powered personal kitchen management and meal-planning
> application.
>
> PantryPal helps users manage groceries, track expiration dates,
> discover recipes based on available ingredients, plan meals, organize
> shopping, and interact with their kitchen through an AI assistant.

------------------------------------------------------------------------

## 1. Product vision

PantryPal is a practical application for everyday kitchen management.
Its primary goal is to reduce food waste, simplify meal decisions, and
make grocery shopping more organized.

It should be useful even without AI. Users must be able to manage their
pantry, recipes, meal plans, and shopping lists through ordinary
application features. AI should enhance these workflows rather than
become a dependency for basic functionality.

### Core user problems

-   People forget what food they already have.
-   Ingredients expire before they are used.
-   Deciding what to cook takes time.
-   Recipes often require ingredients that are not available at home.
-   Shopping lists are created separately from meal plans and pantry
    inventory.
-   Manually entering every grocery item is tedious.

### Product goals

1.  Keep an accurate inventory of food at home.
2.  Make expiration dates visible and actionable.
3.  Recommend meals based on actual inventory.
4.  Make it easy to plan meals for several days.
5.  Generate shopping lists based on meal plans and missing ingredients.
6.  Reduce manual data entry through barcode lookup, receipt scanning,
    and image recognition.
7.  Provide a natural-language kitchen assistant.
8.  Expose selected PantryPal capabilities to external AI clients
    through MCP.

### Product principles

-   **Useful without AI:** CRUD and core calculations must work
    independently.
-   **Backend is the source of truth:** AI never invents or directly
    changes inventory.
-   **Human confirmation for writes:** consequential actions require
    user approval.
-   **Provider independence:** OpenAI and Gemini can be swapped through
    a common abstraction.
-   **Mobile-friendly:** the web experience should work well on phones
    before a dedicated Android app is considered.
-   **Incremental delivery:** build a useful MVP before advanced AI and
    integrations.

------------------------------------------------------------------------

## 2. Main features

### 2.1 Dashboard

The dashboard should answer three questions immediately:

1.  What do I have?
2.  What needs attention?
3.  What can I cook?

Suggested widgets:

-   Items expiring soon.
-   Low-stock items.
-   Recently added groceries.
-   Recipe suggestions based on available ingredients.
-   Upcoming meal plan.
-   Incomplete shopping list.
-   Quick actions to add an item, scan a receipt, or ask the assistant.

### 2.2 Pantry and inventory management

Users can:

-   Add, edit, view, and delete pantry items.
-   Assign an item to a storage location: fridge, freezer, cupboard, or
    custom location.
-   Set quantity, unit, purchase date, and expiration date.
-   Track multiple batches of the same ingredient.
-   Record consumed, discarded, or adjusted quantities.
-   View inventory history.
-   Filter by category, location, expiration date, and availability.

**Important domain distinction: Ingredient vs PantryItem**

An `Ingredient` is a reusable catalogue entry, such as "Chicken breast".
A `PantryItem` is a specific batch the user owns.

Example:

``` text
Ingredient
---------
Id: 1
Name: Chicken breast
Category: Meat
DefaultUnit: g

PantryItem
----------
Id: 15
IngredientId: 1
Quantity: 500
Unit: g
Location: Freezer
ExpirationDate: 2026-12-10
```

A user may buy chicken twice, with different expiration dates. Those
purchases should be separate pantry batches linked to the same
ingredient.

### 2.3 Expiration tracking

-   Highlight items approaching expiration.
-   Provide configurable warning periods.
-   Sort items by expiration date.
-   Suggest recipes that use soon-to-expire ingredients.
-   Optionally notify users through email or push notifications later.

Use explicit statuses such as `Fresh`, `ExpiringSoon`, `Expired`, and
`Unknown`, calculated from dates and user settings rather than generated
by AI.

### 2.4 Recipe management and discovery

Users can:

-   Create and edit recipes.
-   Save recipes as favorites.
-   Define ingredients, quantities, units, servings, preparation time,
    and instructions.
-   Search recipes by name, category, preparation time, or ingredients.
-   Find recipes that match their current pantry.
-   See missing ingredients and quantities.
-   Scale a recipe for a different number of servings.

Recipe matching should be deterministic backend logic. AI can generate
or explain recipe ideas, but the backend should calculate ingredient
availability.

### 2.5 Meal planner

-   Weekly calendar view.
-   Assign recipes to breakfast, lunch, dinner, or other meal types.
-   Change servings.
-   Reuse saved recipes.
-   Generate meal-plan suggestions with AI.
-   Create a shopping list from planned meals.

### 2.6 Shopping lists

-   Create multiple lists.
-   Add, edit, remove, and check off items.
-   Add missing ingredients from a recipe.
-   Generate a list from a meal plan.
-   Compare required quantities with pantry stock.
-   Group items by category or store section.
-   Mark purchased items and optionally add them to inventory.

### 2.7 AI kitchen assistant

Example user questions:

-   "What can I cook tonight with what I have?"
-   "Which ingredients should I use before Friday?"
-   "Suggest three quick dinners under 30 minutes."
-   "What am I missing for this recipe?"
-   "Plan dinners for the next three days and prepare a shopping list."

The assistant should use backend tools to retrieve real pantry, recipe,
and meal-plan data. It should not assume the user owns ingredients that
are not in the database.

### 2.8 Receipt scanning

The user uploads a grocery receipt image. A multimodal model extracts
likely product names, quantities, and prices into structured data.

The application should:

1.  Validate the uploaded file.
2.  Send the image to the configured AI provider.
3.  Request structured extraction.
4.  Validate the returned schema and values.
5.  Show a review screen.
6.  Let the user correct uncertain fields.
7.  Add confirmed items to inventory.

Receipt extraction is inherently imperfect. Product names, weights,
discounts, and abbreviations may be ambiguous. User confirmation is
required.

### 2.9 Fridge or grocery image recognition

A user can upload a photo of their fridge or groceries. The model
identifies likely visible food items and returns suggestions with
confidence or uncertainty indicators.

This should be treated as an assisted entry workflow, not an
authoritative inventory scan. Images may hide products, obscure labels,
or make quantities impossible to determine.

### 2.10 Insights

Potential later features:

-   Food waste history.
-   Most frequently used ingredients.
-   Frequently purchased products.
-   Estimated grocery spending based on entered receipt data.
-   Items repeatedly discarded.
-   Meal-planning consistency.

Avoid implying nutritional or medical accuracy unless a separate,
validated data source and suitable scope are introduced.

------------------------------------------------------------------------

## 3. Recommended technology stack

The stack is intended to provide experience with modern full-stack
development, AI integrations, testing, containers, and deployment.

  -----------------------------------------------------------------------
  Layer                   Recommended technology  Purpose
  ----------------------- ----------------------- -----------------------
  Frontend                Angular + TypeScript    Web application

  UI                      Angular Material + SCSS Components and styling

  Reactive state          Angular Signals + RxJS  State and asynchronous
                                                  workflows

  Backend                 ASP.NET Core Web API,   REST API and business
                          .NET 10                 logic

  Language                C#                      Backend development

  ORM                     Entity Framework Core   Database access and
                                                  migrations

  Database                PostgreSQL              Relational application
                                                  data

  AI                      OpenAI API and Gemini   LLM, vision, structured
                          API                     output, tool calling

  MCP                     TypeScript + official   External AI-client
                          MCP SDK                 integration

  Containers              Docker + Docker Compose Local development and
                                                  deployment

  CI/CD                   GitHub Actions          Automated build and
                                                  test

  API docs                OpenAPI / Swagger       API exploration

  Logging                 Serilog                 Structured application
                                                  logging

  Testing                 xUnit, Angular testing  Unit, integration, and
                          tools, Playwright,      E2E testing
                          Vitest                  
  -----------------------------------------------------------------------

### Frontend

Angular is a good fit for a structured application with several feature
areas. Existing TypeScript knowledge transfers well.

Recommended Angular capabilities:

-   Standalone components.
-   Angular Router.
-   Signals for local and shared reactive state.
-   Reactive Forms and validation.
-   RxJS for asynchronous streams and API interactions.
-   Lazy-loaded feature routes.
-   Angular Material where useful.
-   SCSS for visual customization.

Suggested visual direction:

-   Warm cream or off-white background.
-   Dark green primary color.
-   Soft orange/yellow expiration warnings.
-   Rounded ingredient cards.
-   Food photography used sparingly.
-   Clear typography.
-   Responsive, mobile-first layouts.

Suggested navigation:

-   Dashboard
-   My pantry
-   Recipes
-   Meal planner
-   Shopping list
-   Scan groceries
-   AI kitchen assistant
-   Insights
-   Settings

### Backend

Use ASP.NET Core Web API with a modular monolith architecture.

Recommended packages and capabilities:

-   Entity Framework Core.
-   Npgsql PostgreSQL provider.
-   FluentValidation.
-   ASP.NET Core Identity or another suitable authentication solution.
-   OpenAPI/Swagger.
-   Serilog.
-   Background services for scheduled tasks and notifications.

Do not start with microservices. A modular monolith keeps the domain
organized without introducing distributed-system complexity.

### Database

PostgreSQL is suitable because the application has related entities:
users, ingredients, inventory batches, recipes, meal plans, and shopping
lists.

Use EF Core migrations and decimal types for quantities. Store dates
consistently and define the relevant timezone behavior for user-facing
expiration dates.

### MCP server

Create a separate Node.js/TypeScript project using the official
TypeScript MCP SDK. It should call PantryPal's authenticated backend
API, not access PostgreSQL directly.

### Deployment

Start locally with Docker Compose. Later deploy the web app, API,
database, and file storage to a suitable cloud provider. Keep
provider-specific deployment configuration outside core business logic.

------------------------------------------------------------------------

## 4. Backend architecture

Use a modular monolith with clear separation of concerns.

``` text
backend/
├── PantryPal.API/
│   ├── Controllers/
│   ├── Middleware/
│   ├── Authentication/
│   └── Configuration/
│
├── PantryPal.Application/
│   ├── Pantry/
│   ├── Recipes/
│   ├── MealPlanning/
│   ├── ShoppingLists/
│   ├── AI/
│   └── Common/
│
├── PantryPal.Domain/
│   ├── Entities/
│   ├── Enums/
│   ├── ValueObjects/
│   └── Interfaces/
│
├── PantryPal.Infrastructure/
│   ├── Persistence/
│   ├── Repositories/
│   ├── AI/
│   ├── Storage/
│   └── ExternalServices/
│
└── PantryPal.Tests/
    ├── UnitTests/
    └── IntegrationTests/
```

### Responsibilities

**Domain**

Contains core business concepts and rules:

-   Ingredient.
-   PantryItem.
-   InventoryTransaction.
-   Recipe.
-   RecipeIngredient.
-   MealPlan.
-   MealPlanItem.
-   ShoppingList.
-   ShoppingListItem.

The domain should not depend on OpenAI, Gemini, PostgreSQL, or Angular.

**Application**

Contains use cases and orchestration:

-   AddIngredient.
-   ConsumeIngredient.
-   FindMatchingRecipes.
-   GenerateShoppingList.
-   CreateMealPlan.
-   GenerateRecipeSuggestions.
-   ScanReceipt.
-   AskKitchenAssistant.

**Infrastructure**

Contains implementations:

-   Database access.
-   AI provider adapters.
-   File storage.
-   External product lookup.
-   Notification delivery.

**API**

Handles HTTP requests, authentication, authorization, validation,
serialization, and application-service invocation.

------------------------------------------------------------------------

## 5. Database design

### Core entities

  -----------------------------------------------------------------------
  Entity                              Important fields / responsibility
  ----------------------------------- -----------------------------------
  User                                Id, Email, authentication
                                      relationship

  UserPreferences                     UserId, dietary preferences,
                                      warning settings, defaults

  Ingredient                          Id, canonical name, category,
                                      default unit, aliases

  PantryItem                          Id, UserId, IngredientId, quantity,
                                      unit, location, expiration date,
                                      purchase date

  StorageLocation                     Id, UserId, name, location type

  InventoryTransaction                Id, PantryItemId, quantity change,
                                      unit, type, reason, timestamp

  Recipe                              Id, UserId or source, name,
                                      description, instructions,
                                      preparation time, servings

  RecipeIngredient                    RecipeId, IngredientId, quantity,
                                      unit, optional flag

  MealPlan                            Id, UserId, date range or plan
                                      metadata

  MealPlanItem                        MealPlanId, RecipeId, date, meal
                                      type, servings

  ShoppingList                        Id, UserId, name, created date,
                                      status

  ShoppingListItem                    ShoppingListId, IngredientId or
                                      free-text item, quantity, unit,
                                      checked status

  AIConversation                      Id, UserId, provider/model
                                      metadata, timestamps

  AIConversationMessage               ConversationId, role, content,
                                      metadata, timestamp

  UploadedFile                        Id, UserId, storage key, file type,
                                      size, upload timestamp
  -----------------------------------------------------------------------

### Relationships

-   A User has many PantryItems, Recipes, MealPlans, ShoppingLists, and
    AIConversations.
-   An Ingredient can be referenced by many PantryItems and
    RecipeIngredients.
-   A PantryItem belongs to one Ingredient and optionally one
    StorageLocation.
-   A PantryItem has many InventoryTransactions.
-   A Recipe has many RecipeIngredients.
-   A MealPlan has many MealPlanItems.
-   A MealPlanItem references a Recipe.
-   A ShoppingList has many ShoppingListItems.
-   An AIConversation has many AIConversationMessages.

### Important database considerations

**Multiple inventory batches**

Do not store only one aggregate quantity per ingredient. Keep separate
batches when expiration dates or purchase dates differ.

**Units**

Support units such as g, kg, ml, l, pieces, teaspoons, tablespoons,
cups, and packages. Build a unit-conversion service for compatible
units.

Examples:

-   1000 g = 1 kg.
-   1000 ml = 1 l.

Do not automatically convert mass to volume without ingredient-specific
density information.

**Decimal precision**

Use decimal types for quantities and prices rather than floating-point
types.

**Indexes**

Consider indexes on:

-   UserId for user-owned records.
-   IngredientId for inventory and recipe relationships.
-   ExpirationDate for expiring-item queries.
-   MealPlan date and UserId.
-   ShoppingListId for list items.
-   Canonical ingredient names and aliases for search.

**Data ownership**

Every user-owned query must enforce ownership in the backend. Never rely
only on frontend filtering.

------------------------------------------------------------------------

## 6. Inventory algorithms and business logic

### FEFO --- First Expired, First Out

When a user consumes an ingredient, consume the batch with the earliest
expiration date first.

Example:

  Batch         Quantity Expiration
  ----------- ---------- -------------
  Chicken A        300 g December 3
  Chicken B        500 g December 10

If a recipe consumes 400 g:

-   Consume 300 g from Chicken A.
-   Consume 100 g from Chicken B.

Use a database transaction so quantity updates and inventory-history
records either all succeed or all roll back.

### Inventory consumption rules

-   Reject consumption greater than the available quantity.
-   Validate compatible units.
-   Record the reason when possible.
-   Keep an audit trail.
-   Handle concurrent consumption safely.
-   Decide how expired and unknown-expiration batches are treated.

### Recipe matching

For each recipe:

1.  Retrieve required ingredients.
2.  Retrieve available inventory batches.
3.  Normalize compatible units.
4.  Calculate available quantity for each ingredient.
5.  Calculate missing quantities.
6.  Calculate availability percentage.
7.  Rank the recipe.

Example:

``` text
Recipe: Chicken pasta

Required:
- Chicken: 300 g
- Pasta: 200 g
- Cream: 100 ml
- Garlic: 2 pieces

Available:
- Chicken: 500 g
- Pasta: 200 g
- Cream: 50 ml
- Garlic: 3 pieces

Result:
- Chicken: available
- Pasta: available
- Cream: missing 50 ml
- Garlic: available

Ingredient availability: 3/4 = 75%
```

Possible response:

``` json
{
  "recipeId": "123",
  "availabilityPercentage": 75,
  "availableIngredients": 3,
  "totalIngredients": 4,
  "missingIngredients": [
    {
      "name": "Cream",
      "quantity": 50,
      "unit": "ml"
    }
  ]
}
```

### Recipe ranking

An initial heuristic could combine:

-   Ingredient availability: 40%.
-   Expiration urgency: 30%.
-   Cooking time preference: 15%.
-   User preference: 15%.

``` text
Score = 0.4 * Availability
      + 0.3 * ExpirationUrgency
      + 0.15 * TimePreference
      + 0.15 * UserPreference
```

Normalize each factor to 0--100. These weights are starting assumptions,
not scientifically optimized values. Keep the ranking deterministic and
explainable.

### Shopping-list generation

1.  Collect required ingredients from planned recipes.
2.  Scale quantities based on servings.
3.  Group canonical ingredient IDs.
4.  Normalize compatible units.
5.  Check existing inventory.
6.  Deduct available quantities.
7.  Aggregate remaining quantities.
8.  Create shopping-list entries.

Do not automatically equate similar but distinct ingredients. For
example, tomato, cherry tomato, and tomato sauce should not be treated
as interchangeable without an explicit substitution rule.

------------------------------------------------------------------------

## 7. AI architecture: OpenAI and Gemini

### Design goal

Support both OpenAI and Gemini without coupling application services to
either provider's SDK.

Integrate through the providers' APIs. The OpenAI API is separate from
the ChatGPT consumer application, and the Gemini API is separate from
the Gemini consumer application.

### Provider abstraction

A conceptual interface:

``` csharp
public interface IAIProvider
{
    Task<AIResponse> GenerateResponseAsync(
        AIRequest request,
        CancellationToken cancellationToken
    );

    Task<T> GenerateStructuredResponseAsync<T>(
        AIRequest request,
        CancellationToken cancellationToken
    );
}
```

Provider implementations:

``` text
AI/
├── Abstractions/
│   ├── IAIProvider.cs
│   ├── AIRequest.cs
│   └── AIResponse.cs
│
├── Providers/
│   ├── OpenAIProvider.cs
│   └── GeminiProvider.cs
│
├── Services/
│   ├── KitchenAssistantService.cs
│   ├── RecipeGenerationService.cs
│   ├── IngredientRecognitionService.cs
│   └── ReceiptExtractionService.cs
│
└── Configuration/
    └── AISettings.cs
```

The application layer depends on `IAIProvider`, not on a specific
provider SDK.

### Provider configuration

Example configuration (model names are placeholders and should be
replaced with currently supported models):

``` json
{
  "AI": {
    "Provider": "Gemini",
    "Model": "configured-model-name",
    "Temperature": 0.4,
    "MaxOutputTokens": 2000
  }
}
```

Keep API keys in environment variables or a secrets manager. Never
commit secrets or expose provider credentials to Angular.

### AI methodologies

#### 7.1 Function calling / tool calling

The model can request operations exposed by the backend.

Example:

User: "What can I cook with the ingredients I have?"

The model may request:

-   `search_inventory()`
-   `find_matching_recipes()`

The backend executes the requested tools, validates arguments, retrieves
real data, and returns results to the model.

The model does not directly execute SQL or access the database.

#### 7.2 Structured outputs

Require the model to return data matching a defined schema instead of
arbitrary prose.

Example recipe output:

``` json
{
  "name": "Creamy chicken pasta",
  "preparationTimeMinutes": 25,
  "servings": 2,
  "ingredients": [
    {
      "name": "Chicken breast",
      "quantity": 250,
      "unit": "g"
    },
    {
      "name": "Pasta",
      "quantity": 200,
      "unit": "g"
    }
  ],
  "instructions": [
    "Cook the pasta.",
    "Prepare the chicken.",
    "Combine with the sauce."
  ]
}
```

Validate schema, ingredient identity, units, quantities, and business
rules before storing or presenting the result.

#### 7.3 Multimodal AI / vision

Use image-capable models for:

-   Grocery receipt extraction.
-   Fridge-image ingredient suggestions.
-   Food/product recognition.

Return structured results and uncertainty information. Always provide a
user review step before adding extracted items to inventory.

#### 7.4 RAG --- Retrieval-Augmented Generation

RAG retrieves relevant information before the model generates an answer.

Potential uses:

-   Searching a large personal recipe collection.
-   Retrieving saved cooking instructions.
-   Searching imported recipe documents.
-   Answering questions grounded in trusted cooking references.

Do not add vector search prematurely. Inventory and other structured
application data should be queried using SQL. Consider PostgreSQL with
pgvector when there is enough unstructured content to justify semantic
retrieval.

#### 7.5 Controlled agent orchestration

A multi-step workflow can coordinate tools.

Example: "Plan dinners for the next three days using food that is about
to expire, and prepare a shopping list."

Possible workflow:

1.  Retrieve inventory.
2.  Identify expiring ingredients.
3.  Search matching recipes.
4.  Rank recipes.
5.  Calculate missing ingredients.
6.  Generate a proposed meal plan.
7.  Generate a proposed shopping list.
8.  Ask the user to confirm changes.

Implement a controlled orchestration loop with limits, validation, and
permissions rather than an unrestricted autonomous agent.

### Example application tools

  ---------------------------------------------------------------------------------
  Tool                              Parameters              Purpose
  --------------------------------- ----------------------- -----------------------
  `search_inventory`                query, location         Search available
                                                            ingredients

  `get_expiring_items`              daysAhead               Find expiring products

  `find_recipes`                    ingredients, maxTime    Find matching recipes

  `get_recipe_details`              recipeId                Retrieve recipe details

  `calculate_missing_ingredients`   recipeId, servings      Calculate missing
                                                            quantities

  `get_meal_plan`                   startDate, endDate      Retrieve planned meals

  `suggest_substitutions`           ingredientId            Suggest alternatives

  `create_shopping_list`            items                   Propose a shopping list

  `consume_ingredients`             items                   Record ingredient
                                                            consumption
  ---------------------------------------------------------------------------------

Write operations should require explicit user confirmation.

### AI assistant flow

``` text
User
  |
  v
KitchenAssistantService
  |
  v
AI Provider (OpenAI or Gemini)
  |
  |-- requests a tool
  v
Backend tool execution layer
  |
  |-- validates identity, permissions, and arguments
  |-- calls application services
  v
PostgreSQL / application data
  |
  v
Tool result returned to AI provider
  |
  v
Final assistant response
  |
  v
User
```

### AI reliability

-   Validate all model-generated structured output.
-   Treat model output as untrusted input.
-   Enforce authorization independently of model instructions.
-   Limit tool-call count and execution time.
-   Handle timeouts, rate limits, and provider outages.
-   Log provider, model, latency, and error metadata without
    unnecessarily storing sensitive prompts.
-   Keep core application features usable if AI is unavailable.
-   Use deterministic backend calculations for quantities, inventory,
    and permissions.

------------------------------------------------------------------------

## 8. MCP integration

MCP (Model Context Protocol) allows compatible AI hosts to connect to
external systems through a standardized protocol.

PantryPal should expose a separate MCP server that communicates with the
PantryPal backend API.

### Why MCP and function calling are different

-   Function calling is a model capability used to request application
    functions.
-   MCP is a protocol through which an AI host discovers and uses tools
    and context from an external server.

Use function calling for PantryPal's own assistant. Use MCP to expose
PantryPal to external AI clients.

### Suggested MCP project

``` text
mcp-server/
├── src/
│   ├── server.ts
│   ├── config/
│   ├── tools/
│   │   ├── inventory.ts
│   │   ├── recipes.ts
│   │   ├── meal-plans.ts
│   │   └── shopping-lists.ts
│   ├── resources/
│   │   ├── pantry.ts
│   │   └── preferences.ts
│   └── prompts/
│       ├── meal-planning.ts
│       └── food-waste.ts
├── tests/
└── package.json
```

### Suggested MCP tools

  Tool                          Description
  ----------------------------- --------------------------
  `pantry_get_inventory`        Retrieve pantry contents
  `pantry_get_expiring`         Get expiring products
  `pantry_search_recipes`       Search matching recipes
  `pantry_get_meal_plan`        Retrieve meal plan
  `pantry_add_shopping_item`    Add a shopping item
  `pantry_consume_ingredient`   Record ingredient usage

Potential resources:

-   Current pantry snapshot.
-   User cooking preferences.
-   Saved recipe collection.

Potential prompts:

-   Meal planning.
-   Reducing food waste.
-   Finding recipes for expiring ingredients.

### MCP security

-   Authenticate every request.
-   Enforce user-specific data access.
-   Use least-privilege scopes.
-   Validate all tool arguments.
-   Require confirmation for consequential write operations.
-   Do not let the MCP server access the database directly.
-   Document the supported transport and deployment approach.

The MCP server should reuse the backend's business logic through its API
rather than duplicating it.

------------------------------------------------------------------------

## 9. Frontend project structure

Suggested Angular structure:

``` text
frontend/
└── pantrypal-web/
    ├── src/
    │   └── app/
    │       ├── core/
    │       │   ├── auth/
    │       │   ├── guards/
    │       │   ├── interceptors/
    │       │   └── services/
    │       │
    │       ├── shared/
    │       │   ├── components/
    │       │   ├── pipes/
    │       │   └── models/
    │       │
    │       ├── features/
    │       │   ├── dashboard/
    │       │   ├── pantry/
    │       │   ├── recipes/
    │       │   ├── meal-planner/
    │       │   ├── shopping-list/
    │       │   ├── ai-assistant/
    │       │   ├── scanner/
    │       │   └── insights/
    │       │
    │       ├── app.config.ts
    │       └── app.routes.ts
    │
    └── package.json
```

Suggested routes:

  Route              Page
  ------------------ ---------------
  `/dashboard`       Dashboard
  `/pantry`          Inventory
  `/recipes`         Recipes
  `/meal-planner`    Meal planner
  `/shopping-list`   Shopping list
  `/assistant`       AI assistant
  `/settings`        Settings

Lazy-load feature areas where appropriate. Keep reusable UI components
in `shared`, and application-wide services and authentication in `core`.

------------------------------------------------------------------------

## 10. API design

Use REST endpoints with consistent validation, pagination, filtering,
and error responses.

### Authentication

  Method   Endpoint               Purpose
  -------- ---------------------- -----------------
  POST     `/api/auth/register`   Register
  POST     `/api/auth/login`      Login
  POST     `/api/auth/refresh`    Refresh session
  POST     `/api/auth/logout`     Logout
  GET      `/api/users/me`        Current user

### Pantry

  Method   Endpoint                           Purpose
  -------- ---------------------------------- --------------------
  GET      `/api/pantry/items`                Get inventory
  POST     `/api/pantry/items`                Add item
  GET      `/api/pantry/items/{id}`           Get item
  PUT      `/api/pantry/items/{id}`           Update item
  DELETE   `/api/pantry/items/{id}`           Delete item
  POST     `/api/pantry/items/{id}/consume`   Consume quantity
  GET      `/api/pantry/expiring`             Get expiring items
  GET      `/api/pantry/transactions`         Inventory history

Example query:

``` http
GET /api/pantry/items?location=fridge&category=vegetables&page=1&pageSize=20
```

Example consume request:

``` json
{
  "quantity": 200,
  "unit": "g",
  "reason": "Used for dinner"
}
```

### Recipes

  Method   Endpoint                       Purpose
  -------- ------------------------------ --------------------------
  GET      `/api/recipes`                 Get recipes
  POST     `/api/recipes`                 Create recipe
  GET      `/api/recipes/{id}`            Recipe details
  PUT      `/api/recipes/{id}`            Update recipe
  DELETE   `/api/recipes/{id}`            Delete recipe
  POST     `/api/recipes/match`           Find matching recipes
  POST     `/api/recipes/generate`        Generate recipe using AI
  POST     `/api/recipes/{id}/favorite`   Favorite recipe

### Meal planner

  Method   Endpoint                     Purpose
  -------- ---------------------------- ----------------------
  GET      `/api/meal-plans`            Get plans
  POST     `/api/meal-plans`            Create plan
  PUT      `/api/meal-plans/{id}`       Update plan
  DELETE   `/api/meal-plans/{id}`       Delete plan
  POST     `/api/meal-plans/generate`   Suggest AI meal plan

### Shopping lists

  ----------------------------------------------------------------------------------------------------
  Method                  Endpoint                                             Purpose
  ----------------------- ---------------------------------------------------- -----------------------
  GET                     `/api/shopping-lists`                                Get lists

  POST                    `/api/shopping-lists`                                Create list

  POST                    `/api/shopping-lists/{id}/items`                     Add item

  PUT                     `/api/shopping-lists/{id}/items/{itemId}`            Update item

  DELETE                  `/api/shopping-lists/{id}/items/{itemId}`            Remove item

  POST                    `/api/shopping-lists/{id}/items/{itemId}/purchase`   Mark purchased

  POST                    `/api/shopping-lists/generate`                       Generate from meal plan
  ----------------------------------------------------------------------------------------------------

### AI assistant

  Method   Endpoint                       Purpose
  -------- ------------------------------ ----------------------------
  POST     `/api/ai/chat`                 Send a message
  GET      `/api/ai/conversations`        Get conversations
  GET      `/api/ai/conversations/{id}`   Get conversation
  DELETE   `/api/ai/conversations/{id}`   Delete conversation
  POST     `/api/ai/scan/receipt`         Analyze receipt
  POST     `/api/ai/scan/fridge`          Analyze fridge image
  GET      `/api/ai/settings`             Get provider configuration

Protect every endpoint with authentication and enforce ownership at the
application or data-access boundary.

------------------------------------------------------------------------

## 11. External integrations

  Integration                Purpose                            Priority
  -------------------------- ---------------------------------- ----------
  OpenAI API                 AI assistant, extraction, vision   High
  Gemini API                 Alternative AI provider            High
  Open Food Facts            Product and barcode lookup         Medium
  Firebase Cloud Messaging   Push notifications                 Medium
  Azure Blob Storage         Receipt and image storage          Medium
  Barcode scanning library   Product identification             Medium
  External recipe API        Recipe discovery                   Low

### Open Food Facts

Open Food Facts can provide product information such as names, brands,
categories, and other available product metadata.

A barcode workflow could:

1.  Scan a barcode.
2.  Query the product catalogue.
3.  Populate product details.
4.  Ask the user to confirm quantity, purchase date, and expiration
    date.
5.  Add the confirmed product to inventory.

Barcode data will not necessarily include purchase quantity or
expiration date, so the user must supply or confirm those details.

------------------------------------------------------------------------

## 12. Testing strategy

Testing should be part of the project from the beginning.

  -----------------------------------------------------------------------
  Layer                   Suggested technology    What to test
  ----------------------- ----------------------- -----------------------
  Angular                 Angular testing tools / Components, services,
                          Jest or Vitest          state

  Backend unit tests      xUnit                   Business logic and
                                                  calculations

  Backend integration     xUnit +                 API and database
                          WebApplicationFactory   

  Database                PostgreSQL test         Migrations and
                          container               transactions

  UI E2E                  Playwright              Complete user journeys

  MCP                     Vitest                  Tool schemas and
                                                  responses

  AI                      Custom evaluation tests Output quality and tool
                                                  selection
  -----------------------------------------------------------------------

### Important test cases

**Inventory**

-   Cannot consume more than the available quantity.
-   FEFO consumes the earliest-expiring batch first.
-   Unit conversions are correct.
-   Inventory history remains consistent.
-   Concurrent updates do not cause negative inventory.

**Recipes**

-   Matching percentage is correct.
-   Missing ingredients are identified correctly.
-   Serving scaling is correct.
-   Duplicate canonical ingredients are aggregated correctly.
-   Incompatible units are not silently converted.

**AI**

-   Invalid structured output is rejected.
-   Unknown ingredients are flagged.
-   AI cannot modify inventory without confirmation.
-   Both provider implementations satisfy the same application contract.
-   Provider errors and timeouts are handled gracefully.
-   Tool arguments are validated and authorized.

**Security**

-   One user cannot access another user's inventory.
-   Uploaded files are validated.
-   AI tools cannot execute operations outside the authenticated user's
    permissions.
-   Rate limits apply to expensive AI operations.

### AI evaluation dataset

A strong portfolio addition would be a set of 30--50 predefined prompts
with expected behavior.

Evaluate:

-   Correct tool selection.
-   Correct interpretation of pantry data.
-   Structured-output validity.
-   Correct missing-ingredient calculations.
-   Whether the assistant asks for clarification when information is
    insufficient.
-   Whether it avoids claiming an action succeeded before backend
    confirmation.

Run the evaluation set after changing prompts, provider configuration,
or models.

------------------------------------------------------------------------

## 13. Security and reliability

Important requirements:

-   Secure password hashing if managing credentials directly.
-   Secure authentication and authorization.
-   Enforce user ownership in the backend.
-   Never expose AI API keys to the frontend.
-   Validate uploaded file types, sizes, and content.
-   Use signed, time-limited URLs for private images.
-   Rate-limit expensive AI operations.
-   Keep an audit trail for inventory modifications.
-   Treat receipt text and uploaded documents as untrusted input.
-   Protect against prompt injection in uploaded content.
-   Require explicit confirmation for destructive or consequential
    operations.
-   Handle provider timeouts, outages, and rate limits.
-   Keep non-AI features functional when providers are unavailable.

The AI is an enhancement, not a single point of failure.

------------------------------------------------------------------------

## 14. Complete repository structure

Use a monorepo containing the web app, backend, MCP server,
infrastructure, and documentation.

``` text
PantryPal/
│
├── frontend/
│   └── pantrypal-web/
│
├── backend/
│   ├── PantryPal.API/
│   ├── PantryPal.Application/
│   ├── PantryPal.Domain/
│   ├── PantryPal.Infrastructure/
│   └── PantryPal.Tests/
│
├── mcp-server/
│   ├── src/
│   ├── tests/
│   └── package.json
│
├── infrastructure/
│   ├── docker/
│   ├── database/
│   └── deployment/
│
├── docs/
│   ├── architecture/
│   │   ├── system-overview.md
│   │   ├── database-design.md
│   │   └── ai-architecture.md
│   ├── api/
│   ├── decisions/
│   └── screenshots/
│
├── .github/
│   └── workflows/
│       ├── backend-ci.yml
│       ├── frontend-ci.yml
│       └── mcp-ci.yml
│
├── docker-compose.yml
├── .gitignore
├── README.md
└── LICENSE
```

A future Android application could be added under
`mobile/pantrypal-mobile/`. First make the web app responsive and
validate the product workflows.

------------------------------------------------------------------------

## 15. Development roadmap

A reasonable first target is a working MVP in approximately 6--8 weeks
of part-time development. This is an estimate; scope and available time
will affect it.

### Phase 1 --- Project foundation (Week 1)

-   Create GitHub repository.
-   Initialize Angular application.
-   Initialize ASP.NET Core solution.
-   Configure PostgreSQL.
-   Set up Docker Compose.
-   Implement database migrations.
-   Configure CI pipelines.
-   Add a health endpoint and connect frontend to backend.

**Deliverable:** Frontend, backend, and database start locally and
communicate.

### Phase 2 --- Authentication and pantry (Weeks 2--3)

-   User registration and login.
-   User preferences.
-   Ingredient catalogue.
-   Storage locations.
-   Pantry inventory CRUD.
-   Quantity management.
-   Inventory transactions.
-   Expiration tracking.

**Deliverable:** A user can register, add groceries, and manage their
pantry.

### Phase 3 --- Recipes and shopping lists (Week 4)

-   Recipe CRUD.
-   Recipe ingredients.
-   Ingredient matching algorithm.
-   Favorites.
-   Shopping lists.
-   Missing-ingredient calculations.

**Deliverable:** A user can find recipes based on inventory and create
shopping lists.

### Phase 4 --- AI integration (Weeks 5--6)

-   Implement `IAIProvider`.
-   Integrate one provider first.
-   Implement structured outputs.
-   Implement function calling.
-   Build the AI kitchen assistant.
-   Add recipe generation.
-   Add AI suggestions.

**Deliverable:** A user can query their actual pantry in natural
language.

### Phase 5 --- Meal planner and automation (Week 7)

-   Weekly calendar.
-   Assign recipes to days.
-   Generate shopping lists from meal plans.
-   Expiration-aware recommendations.
-   Background expiration notifications.

**Deliverable:** An end-to-end kitchen management workflow.

### Phase 6 --- Portfolio polish (Week 8)

-   Integration and E2E tests.
-   Responsive UI.
-   Docker deployment.
-   README and architecture diagrams.
-   Screenshots and demo.
-   Public deployment.

**Deliverable:** A deployed, presentable portfolio project.

### Phase 7 --- Advanced features (after MVP)

-   Receipt scanning.
-   Fridge image recognition.
-   MCP server.
-   Second AI provider.
-   RAG and vector search where useful.
-   Android application.
-   Advanced meal planning and insights.

------------------------------------------------------------------------

## 16. MVP scope checklist

The following defines the first useful release.

### Application foundation

-   [ ] Angular application with responsive layout.
-   [ ] ASP.NET Core backend.
-   [ ] PostgreSQL database.
-   [ ] User registration and authentication.

### Pantry management

-   [ ] Add, edit, and delete ingredients.
-   [ ] Manage fridge, freezer, and pantry locations.
-   [ ] Set quantities and expiration dates.
-   [ ] Inventory transaction history.
-   [ ] Expiration dashboard.

### Recipes and shopping

-   [ ] Create and save recipes.
-   [ ] Define recipe ingredients and quantities.
-   [ ] Match recipes against available inventory.
-   [ ] Calculate missing ingredients.
-   [ ] Create and manage shopping lists.

### AI features

-   [ ] Gemini or OpenAI integration.
-   [ ] AI recipe suggestions.
-   [ ] Natural-language pantry queries.
-   [ ] Structured recipe generation.
-   [ ] Confirmation before inventory changes.

### Portfolio quality

-   [ ] Unit and integration tests.
-   [ ] Docker Compose setup.
-   [ ] GitHub Actions pipeline.
-   [ ] README and architecture documentation.

Postpone Android, MCP, receipt scanning, fridge image recognition,
vector search, and advanced agents until the MVP works reliably.

------------------------------------------------------------------------

## 17. GitHub presentation

### Repository name

`PantryPal`

### Short description

> An AI-powered personal kitchen management and meal-planning
> application. Manage your pantry, track expiration dates, discover
> recipes based on available ingredients, organize grocery shopping, and
> interact with your kitchen through an intelligent AI assistant.
>
> Built with Angular, ASP.NET Core, PostgreSQL, and support for OpenAI
> and Google Gemini.

### README outline

``` markdown
# PantryPal

AI-powered personal kitchen management.

## Overview

## Features
- Pantry inventory management
- Expiration tracking
- Recipe discovery
- Weekly meal planning
- Smart shopping lists
- AI kitchen assistant
- Receipt and fridge scanning

## Architecture

## Technology Stack

## AI Architecture
- OpenAI integration
- Gemini integration
- Function calling
- Structured outputs
- Multimodal AI
- MCP integration

## Database Design

## Project Structure

## Getting Started

## Configuration

## Running with Docker

## Testing

## Screenshots

## Roadmap

## License
```

### Architecture Decision Records

Add `docs/decisions/` with documents explaining why decisions were made:

-   `ADR-001-modular-monolith.md`
-   `ADR-002-ai-provider-abstraction.md`
-   `ADR-003-inventory-batch-management.md`
-   `ADR-004-postgresql.md`
-   `ADR-005-mcp-integration.md`

These demonstrate engineering reasoning, not just technology usage.

------------------------------------------------------------------------

## 18. First development sprint

Start with the foundation rather than generating the entire application
with an AI coding assistant.

### Task 1 --- Initialize the repository

-   Create `PantryPal` on GitHub.
-   Add README and `.gitignore`.
-   Create the top-level folder structure.
-   Add an initial architecture diagram.

### Task 2 --- Initialize the frontend

-   Create an Angular application.
-   Configure routing.
-   Create the main layout.
-   Add navigation.
-   Create empty feature pages.

### Task 3 --- Initialize the backend

-   Create the ASP.NET Core solution.
-   Create the four main projects.
-   Configure dependency injection.
-   Add Swagger/OpenAPI.
-   Implement a health endpoint.

### Task 4 --- Set up the database

-   Configure PostgreSQL.
-   Add Entity Framework Core.
-   Create the initial database context.
-   Implement the first migration.
-   Add `Ingredient` and `PantryItem` entities.

### Task 5 --- Connect everything

-   Run the application through Docker Compose.
-   Connect Angular to the backend.
-   Test the first API call.
-   Add a GitHub Actions build pipeline.

------------------------------------------------------------------------

## 19. Key architectural decisions

  Decision           Recommendation
  ------------------ ------------------------------------------------
  Architecture       Modular monolith
  Frontend           Angular
  Backend            ASP.NET Core
  Database           PostgreSQL
  ORM                Entity Framework Core
  Authentication     ASP.NET Core Identity or suitable managed auth
  AI providers       OpenAI and Gemini adapters
  AI orchestration   Custom service initially
  MCP                Separate TypeScript server
  File storage       Azure Blob Storage later
  Deployment         Docker and a suitable cloud provider
  Mobile             Consider after responsive web MVP

Additional recommendations:

1.  Start with one AI provider. Build the abstraction before adding the
    second.
2.  Avoid LangChain or LangGraph initially. Direct API integration and a
    small tool-calling orchestration service are sufficient for the
    first workflows.
3.  Do not introduce vector search just because the project uses AI. Use
    SQL for structured inventory data.
4.  Keep AI credentials on the backend.
5.  Keep the backend as the single source of truth for web, mobile, and
    MCP clients.
6.  Make AI-generated writes proposals that require confirmation.

------------------------------------------------------------------------

## 20. Official resources

Use official documentation as the primary source while implementing.
Check current API versions, SDK versions, model availability, pricing,
and deployment support before making implementation-specific choices.

### Angular

-   https://angular.dev/

### ASP.NET Core

-   https://learn.microsoft.com/en-us/aspnet/core/

### Entity Framework Core

-   https://learn.microsoft.com/en-us/ef/core/

### PostgreSQL

-   https://www.postgresql.org/docs/

### OpenAI API

-   https://developers.openai.com/api/docs/
-   https://developers.openai.com/api/docs/guides/function-calling
-   https://developers.openai.com/api/docs/guides/structured-outputs

### Gemini API

-   https://ai.google.dev/gemini-api/docs
-   https://ai.google.dev/gemini-api/docs/function-calling
-   https://ai.google.dev/gemini-api/docs/structured-output

### Model Context Protocol

-   https://modelcontextprotocol.io/
-   https://ts.sdk.modelcontextprotocol.io/

### Docker

-   https://docs.docker.com/

### Open Food Facts

-   https://world.openfoodfacts.org/

### GitHub Actions

-   https://docs.github.com/en/actions

------------------------------------------------------------------------

## 21. Final product direction

Build PantryPal as a serious full-stack product with a gradual AI
implementation.

The project can demonstrate:

-   Frontend architecture using Angular and TypeScript.
-   Backend architecture using ASP.NET Core and C#.
-   Relational database design and transaction handling.
-   REST API design.
-   Authentication and authorization.
-   AI provider abstraction.
-   LLM function calling and structured outputs.
-   Multimodal AI.
-   RAG and MCP.
-   Automated testing and CI/CD.
-   Deployment and containerization.

Most importantly, PantryPal should be useful in everyday life.

Keep one central architectural distinction:

-   PantryPal's own assistant uses application tools exposed by the
    backend.
-   The separate MCP server exposes those same backend capabilities to
    external AI clients.
-   Both reuse the same business logic rather than duplicating it.

The best next implementation artifacts are:

1.  A detailed ER diagram with entities, fields, relationships,
    constraints, and indexes.
2.  A backend class and project structure, including initial domain
    models and interfaces.
3.  An Angular component and routing structure.
4.  A Docker Compose development environment.
5.  A prioritized GitHub Issues backlog with implementation tasks and
    acceptance criteria.
