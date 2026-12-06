import { Component, computed, effect, inject, signal } from '@angular/core';
import { DecimalPipe } from '@angular/common';
import { FormBuilder, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { KitchenStore, errorMessage } from '../../core/api';
import { Dialog } from '../../shared/dialog';
import { Icon } from '../../shared/icon';
import { foodEmoji, Recipe, RecipeLine, RecipeMatch, UNITS } from '../../shared/models';

@Component({ imports: [DecimalPipe, FormsModule, ReactiveFormsModule, Dialog, Icon, RouterLink], templateUrl: './recipes.html' })
export class RecipesPage {
  store = inject(KitchenStore);
  private builder = inject(FormBuilder);
  private router = inject(Router);
  private route = inject(ActivatedRoute);
  query = signal('');
  filter = signal('all');
  modal = signal<'view' | 'edit' | 'generate' | null>(null);
  editingId = signal<string | null>(null);
  selectedId = signal<string | null>(this.route.snapshot.queryParamMap.get('recipe'));
  selected = computed(() => this.store.matches().find(entry => entry.recipe.id === this.selectedId()) ?? null);
  scaledMatch = signal<RecipeMatch | null>(null);
  detail = computed(() => this.scaledMatch() ?? this.selected());
  servings = 2;
  prompt = 'A quick dinner using ingredients that will expire soon.';
  generating = signal(false);
  units = UNITS;
  emoji = foodEmoji;
  form = this.builder.nonNullable.group({ name: ['', Validators.required], description: [''], category: ['Dinner'], servings: [2, [Validators.required, Validators.min(1), Validators.max(100)]],
    preparationTimeMinutes: [20, [Validators.required, Validators.min(1)]], instructions: ['', Validators.required], ingredients: this.builder.array([this.line()]) });
  filtered = computed(() => this.store.matches().filter(entry => entry.recipe.name.toLowerCase().includes(this.query().toLowerCase())
    && (this.filter() === 'all' || this.filter() === 'ready' && entry.match.availabilityPercentage === 100 || this.filter() === 'favorites' && entry.recipe.isFavorite || this.filter() === 'quick' && entry.recipe.preparationTimeMinutes <= 30)));

  constructor() {
    if (this.selectedId()) this.modal.set('view');
    effect(() => { const selected = this.selected(); if (selected && !this.scaledMatch()) this.servings = selected.recipe.servings; });
  }
  line(value?: RecipeLine) { return this.builder.nonNullable.group({ ingredientId: [value?.ingredientId ?? '', Validators.required], quantity: [value?.quantity ?? 1, [Validators.required, Validators.min(.000001)]], unit: [value?.unit ?? 'g'], optional: [value?.optional ?? false] }); }
  view(entry: RecipeMatch): void { this.selectedId.set(entry.recipe.id); this.scaledMatch.set(null); this.servings = entry.recipe.servings; this.modal.set('view'); }
  edit(recipe?: Recipe): void {
    this.store.error.set(''); this.editingId.set(recipe?.id ?? null);
    this.form.patchValue({ name: recipe?.name ?? '', description: recipe?.description ?? '', category: recipe?.category ?? 'Dinner', servings: recipe?.servings ?? 2,
      preparationTimeMinutes: recipe?.preparationTimeMinutes ?? 20, instructions: recipe?.instructions ?? '' });
    this.form.controls.ingredients.clear();
    for (const line of recipe?.ingredients ?? [undefined]) this.form.controls.ingredients.push(this.line(line));
    this.modal.set('edit');
  }
  async save(): Promise<void> {
    if (this.form.invalid) return;
    const id = this.editingId();
    if (await this.store.act(() => id ? this.store.api.put(`/recipes/${id}`, this.form.getRawValue()) : this.store.api.post('/recipes', this.form.getRawValue()), 'Recipe saved. A new favorite in the making.')) this.modal.set(null);
  }
  favorite(recipe: Recipe): void { void this.store.act(() => this.store.api.post(`/recipes/${recipe.id}/favorite`), recipe.isFavorite ? 'Removed from favorites.' : 'Saved to favorites.'); }
  remove(recipe: Recipe): void {
    if (confirm(`Delete “${recipe.name}”? This cannot be undone.`)) void this.store.act(() => this.store.api.delete(`/recipes/${recipe.id}`), 'Recipe deleted.').then(success => { if (success) this.modal.set(null); });
  }
  async scale(): Promise<void> {
    if (this.servings < 1 || this.servings > 100) return;
    try {
      const matches = await this.store.api.get<RecipeMatch[]>(`/recipes/matches?servings=${this.servings}`);
      this.scaledMatch.set(matches.find(entry => entry.recipe.id === this.selectedId()) ?? null);
    } catch (error) { this.store.error.set(errorMessage(error)); }
  }
  async shopping(): Promise<void> {
    const recipe = this.selected()!.recipe;
    if (await this.store.act(() => this.store.api.post('/shopping-lists/generate', { recipeId: recipe.id, servings: this.servings, name: `For ${recipe.name}` }), 'Shopping list created from the missing ingredients.')) {
      this.modal.set(null); await this.router.navigateByUrl('/shopping-list');
    }
  }
  async generate(): Promise<void> {
    this.generating.set(true); this.store.error.set('');
    try {
      const proposal = await this.store.api.post<Recipe>('/recipes/generate', { prompt: this.prompt });
      this.edit({ ...proposal, id: '', isFavorite: false }); this.editingId.set(null);
      this.store.toast('AI draft only. Review every ingredient before saving.');
    } catch (error) { this.store.error.set(errorMessage(error)); }
    finally { this.generating.set(false); }
  }
}
