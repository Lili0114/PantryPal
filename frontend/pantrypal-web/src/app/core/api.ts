import { inject, Injectable, signal } from '@angular/core';
import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';
import { Router } from '@angular/router';
import { AISettings, Dashboard, Ingredient, Location, MealPlan, Page, PantryItem, Preferences, RecipeMatch, ShoppingList, User } from '../shared/models';

@Injectable({ providedIn: 'root' })
export class Api {
  private http = inject(HttpClient);
  get<T>(path: string): Promise<T> { return firstValueFrom(this.http.get<T>(`/api${path}`)); }
  post<T>(path: string, body: unknown = {}): Promise<T> { return firstValueFrom(this.http.post<T>(`/api${path}`, body)); }
  put<T>(path: string, body: unknown): Promise<T> { return firstValueFrom(this.http.put<T>(`/api${path}`, body)); }
  delete<T>(path: string): Promise<T> { return firstValueFrom(this.http.delete<T>(`/api${path}`)); }
}

export function errorMessage(error: unknown): string {
  if (error instanceof HttpErrorResponse) {
    if (error.status === 0 || error.status === 502 || error.status === 503 || error.status === 504) return error.error?.detail ?? 'The local API is not reachable. Start PantryPal with Docker Compose or scripts/dev.sh, wait for it to be ready, and try again.';
    if (error.status === 429) return 'A few too many requests. Please wait a minute and try again.';
    return error.error?.detail ?? error.error?.title ?? `Request failed (${error.status}). Please try again.`;
  }
  return error instanceof Error ? error.message : 'Something went wrong. Please try again.';
}

@Injectable({ providedIn: 'root' })
export class Auth {
  private api = inject(Api);
  private router = inject(Router);
  user = signal<User | null>(null);
  connectionError = signal('');
  async init(): Promise<void> {
    try {
      await this.api.get('/auth/csrf');
      this.user.set(await this.api.get<User>('/users/me'));
    } catch (error) {
      if (!(error instanceof HttpErrorResponse) || error.status !== 401) this.connectionError.set(errorMessage(error));
    }
  }
  async signIn(mode: 'login' | 'register', body: unknown): Promise<void> {
    await this.api.get('/auth/csrf');
    const user = await this.api.post<User>(`/auth/${mode}`, body);
    await this.api.get('/auth/csrf');
    this.user.set(user);
    this.connectionError.set('');
    await this.router.navigateByUrl('/dashboard');
  }
  async signOut(): Promise<void> {
    await this.api.post('/auth/logout');
    this.user.set(null);
    await this.api.get('/auth/csrf');
    await this.router.navigateByUrl('/login');
  }
}

@Injectable({ providedIn: 'root' })
export class KitchenStore {
  api = inject(Api);
  loading = signal(false);
  saving = signal(false);
  error = signal('');
  notice = signal('');
  ingredients = signal<Ingredient[]>([]);
  locations = signal<Location[]>([]);
  pantry = signal<PantryItem[]>([]);
  matches = signal<RecipeMatch[]>([]);
  plans = signal<MealPlan[]>([]);
  lists = signal<ShoppingList[]>([]);
  preferences = signal<Preferences | null>(null);
  dashboard = signal<Dashboard | null>(null);
  ai = signal<AISettings | null>(null);
  private noticeTimer?: ReturnType<typeof setTimeout>;
  private generation = 0;

  reset(): void {
    this.generation++;
    this.ingredients.set([]); this.locations.set([]); this.pantry.set([]); this.matches.set([]);
    this.plans.set([]); this.lists.set([]); this.preferences.set(null); this.dashboard.set(null); this.ai.set(null);
    this.error.set(''); this.notice.set(''); this.loading.set(false);
  }
  async reload(): Promise<void> {
    const generation = ++this.generation;
    this.loading.set(true);
    this.error.set('');
    try {
      const [ingredients, locations, firstPage, matches, plans, lists, preferences, dashboard, ai] = await Promise.all([
        this.api.get<Ingredient[]>('/ingredients'), this.api.get<Location[]>('/locations'), this.api.get<Page<PantryItem>>('/pantry/items?pageSize=200'),
        this.api.get<RecipeMatch[]>('/recipes/matches'), this.api.get<MealPlan[]>('/meal-plans'), this.api.get<ShoppingList[]>('/shopping-lists'),
        this.api.get<Preferences>('/users/preferences'), this.api.get<Dashboard>('/dashboard'), this.api.get<AISettings>('/ai/settings')
      ]);
      const inventory = [...firstPage.items];
      for (let page = 2; inventory.length < firstPage.total; page++) {
        const next = await this.api.get<Page<PantryItem>>(`/pantry/items?pageSize=200&page=${page}`);
        if (!next.items.length) break;
        inventory.push(...next.items);
      }
      if (generation !== this.generation) return;
      this.ingredients.set(ingredients); this.locations.set(locations); this.pantry.set(inventory); this.matches.set(matches);
      this.plans.set(plans); this.lists.set(lists); this.preferences.set(preferences); this.dashboard.set(dashboard); this.ai.set(ai);
    } catch (error) {
      if (generation === this.generation) this.error.set(errorMessage(error));
    } finally {
      if (generation === this.generation) this.loading.set(false);
    }
  }
  async act(operation: () => Promise<unknown>, success: string): Promise<boolean> {
    if (this.saving()) return false;
    this.saving.set(true);
    this.error.set('');
    try {
      await operation();
      await this.reload();
      this.toast(success);
      return true;
    } catch (error) { this.error.set(errorMessage(error)); return false; }
    finally { this.saving.set(false); }
  }
  toast(message: string): void {
    clearTimeout(this.noticeTimer);
    this.notice.set(message);
    this.noticeTimer = setTimeout(() => this.notice.set(''), 4500);
  }
  ingredientName(id: string): string { return this.ingredients().find(ingredient => ingredient.id === id)?.name ?? 'Unknown ingredient'; }
  recipeName(id: string): string { return this.matches().find(match => match.recipe.id === id)?.recipe.name ?? 'Recipe'; }
}
