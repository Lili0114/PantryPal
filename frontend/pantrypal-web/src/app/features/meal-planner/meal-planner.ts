import { Component, computed, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { KitchenStore } from '../../core/api';
import { Dialog } from '../../shared/dialog';
import { Icon } from '../../shared/icon';
import { addDays, foodEmoji, localDate, Meal } from '../../shared/models';

@Component({ imports: [DatePipe, FormsModule, Dialog, Icon], templateUrl: './meal-planner.html' })
export class MealPlannerPage {
  store = inject(KitchenStore);
  private router = inject(Router);
  private now = new Date();
  week = signal(addDays(localDate(), -((this.now.getDay() + 6) % 7)));
  days = computed(() => Array.from({ length: 7 }, (_, index) => addDays(this.week(), index)));
  plan = computed(() => this.store.plans().find(plan => plan.startDate === this.week()));
  modal = signal(false);
  mealTypes = ['Breakfast', 'Lunch', 'Dinner', 'Other'];
  emoji = foodEmoji;
  draft: Meal = { recipeId: '', date: localDate(), mealType: 'Dinner', servings: 2 };
  editingIndex: number | null = null;
  meals(date: string): Meal[] { return this.plan()?.items.filter(meal => meal.date === date) ?? []; }
  move(direction: number): void { this.week.update(date => addDays(date, direction * 7)); }
  open(date: string, meal?: Meal): void {
    this.store.error.set(''); this.editingIndex = meal ? this.plan()!.items.indexOf(meal) : null;
    this.draft = meal ? { ...meal } : { recipeId: this.store.matches()[0]?.recipe.id ?? '', date, mealType: 'Dinner', servings: this.store.preferences()?.defaultServings ?? 2 };
    this.modal.set(true);
  }
  async save(): Promise<void> {
    const items = [...(this.plan()?.items ?? [])];
    if (this.editingIndex !== null) items[this.editingIndex] = this.draft; else items.push(this.draft);
    if (await this.persist(items, 'A good meal to look forward to.')) this.modal.set(false);
  }
  persist(items: Meal[], message: string): Promise<boolean> {
    const plan = this.plan();
    const body = { name: plan?.name ?? `Week of ${this.week()}`, startDate: this.week(), endDate: addDays(this.week(), 6), items };
    return this.store.act(() => plan ? this.store.api.put(`/meal-plans/${plan.id}`, body) : this.store.api.post('/meal-plans', body), message);
  }
  remove(meal: Meal): void {
    if (confirm('Remove this meal from your plan? Your recipe will stay saved.')) void this.persist(this.plan()!.items.filter(item => item !== meal), 'Meal removed from the plan.');
  }
  async shopping(): Promise<void> {
    if (!this.plan()) return;
    if (await this.store.act(() => this.store.api.post('/shopping-lists/generate', { mealPlanId: this.plan()!.id, name: `Week of ${this.week()}` }), 'One list for the whole week. Pantry stock deducted once.')) await this.router.navigateByUrl('/shopping-list');
  }
  clear(): void {
    if (this.plan() && confirm('Delete this entire week’s plan? Recipes and shopping lists will remain.')) void this.store.act(() => this.store.api.delete(`/meal-plans/${this.plan()!.id}`), 'Weekly plan deleted.');
  }
}
