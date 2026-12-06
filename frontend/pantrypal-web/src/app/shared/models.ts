export interface User { id: string; email: string; displayName: string }
export interface Ingredient { id: string; name: string; category: string; defaultUnit: string; aliases: string }
export interface Location { id: string; name: string; type: string }
export interface PantryItem {
  id: string; ingredientId: string; name: string; category: string; storageLocationId: string; location: string;
  quantity: number; unit: string; purchaseDate: string; expirationDate: string | null; notes: string;
  version: string; createdAt: string; status: 'Fresh' | 'ExpiringSoon' | 'Expired' | 'Unknown';
}
export interface RecipeLine { ingredientId: string; quantity: number; unit: string; optional: boolean }
export interface Recipe {
  id: string; name: string; description: string; category: string; servings: number; preparationTimeMinutes: number;
  instructions: string; isFavorite: boolean; ingredients: RecipeLine[];
}
export interface RecipeMatch {
  recipe: Recipe;
  match: { availabilityPercentage: number; score: number; availableIngredients: number; totalIngredients: number; missingIngredients: RecipeLine[] };
}
export interface Meal { id?: string; recipeId: string; date: string; mealType: string; servings: number }
export interface MealPlan { id: string; name: string; startDate: string; endDate: string; items: Meal[] }
export interface ShoppingItem {
  id: string; ingredientId: string | null; name: string; category: string; quantity: number; unit: string;
  isChecked: boolean; addedToPantry: boolean;
}
export interface ShoppingList { id: string; name: string; createdAt: string; items: ShoppingItem[] }
export interface Preferences { warningDays: number; timeZone: string; dietaryPreferences: string; defaultServings: number; lowStockThreshold: number }
export interface Dashboard { today: string; totalBatches: number; expiringSoon: number; expired: number; lowStock: number; shoppingRemaining: number; recipeCount: number }
export interface Page<T> { items: T[]; total: number }
export interface Transaction { id: string; name: string; quantityChange: number; unit: string; type: string; reason: string; timestamp: string }
export interface AISettings { provider: string; model: string; enabled: boolean; externalDataTransfer: boolean; readOnlyTools: boolean }
export const UNITS = ['g', 'kg', 'ml', 'l', 'pieces', 'tsp', 'tbsp', 'cup', 'packages'];
export const CATEGORIES = ['Vegetables', 'Fruit', 'Dairy & eggs', 'Meat & fish', 'Grains & pasta', 'Canned & dry', 'Bakery', 'Oils & spices', 'Other'];
export function localDate(date = new Date()): string {
  return `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, '0')}-${String(date.getDate()).padStart(2, '0')}`;
}
export function addDays(date: string, days: number): string {
  const parsed = new Date(`${date}T12:00:00`);
  parsed.setDate(parsed.getDate() + days);
  return localDate(parsed);
}
export function foodEmoji(name: string, category = ''): string {
  const text = name.toLowerCase();
  if (text.includes('pasta') || text.includes('spaghetti')) return '🍝';
  if (text.includes('bowl') || text.includes('salad')) return '🥗';
  if (text.includes('toast')) return '🍞';
  const matches: [string[], string][] = [
    [['spinach', 'lettuce', 'kale'], '🥬'], [['tomato'], '🍅'], [['avocado'], '🥑'], [['egg'], '🥚'],
    [['yogurt', 'milk'], '🥛'], [['pasta', 'spaghetti'], '🍝'], [['bread', 'toast'], '🍞'], [['lemon'], '🍋'],
    [['feta', 'cheese'], '🧀'], [['garlic'], '🧄'], [['chickpea', 'bean'], '🫘'], [['oil'], '🫒'],
    [['apple'], '🍎'], [['carrot'], '🥕'], [['chicken'], '🍗'], [['rice'], '🍚'], [['banana'], '🍌'], [['bowl', 'salad'], '🥗']
  ];
  return matches.find(([words]) => words.some(word => text.includes(word)))?.[1]
    ?? ({ Vegetables: '🥦', Fruit: '🍐', 'Meat & fish': '🐟', Bakery: '🥐' } as Record<string, string>)[category] ?? '🫙';
}
