import { Component, computed, inject, signal } from '@angular/core';
import { DatePipe, DecimalPipe } from '@angular/common';
import { FormBuilder, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { KitchenStore } from '../../core/api';
import { Dialog } from '../../shared/dialog';
import { Icon } from '../../shared/icon';
import { CATEGORIES, foodEmoji, Ingredient, localDate, Page, PantryItem, Transaction, UNITS } from '../../shared/models';

@Component({ imports: [DatePipe, DecimalPipe, FormsModule, ReactiveFormsModule, Dialog, Icon], templateUrl: './pantry.html' })
export class PantryPage {
  store = inject(KitchenStore);
  private route = inject(ActivatedRoute);
  private builder = inject(FormBuilder);
  query = signal(this.route.snapshot.queryParamMap.get('query') ?? '');
  status = signal(this.route.snapshot.queryParamMap.get('status') ?? 'all');
  location = signal('all');
  category = signal('all');
  modal = signal<'batch' | 'consume' | 'discard' | 'history' | null>(this.route.snapshot.queryParamMap.has('add') ? 'batch' : null);
  editing = signal<PantryItem | null>(null);
  selected = signal<PantryItem | null>(null);
  history = signal<Transaction[]>([]);
  historyPage = 1;
  historyTotal = signal(0);
  amount = 1;
  reason = 'Used for cooking';
  newIngredient = false;
  ingredientName = '';
  ingredientCategory = 'Vegetables';
  units = UNITS;
  categories = CATEGORIES;
  emoji = foodEmoji;
  form = this.builder.nonNullable.group({ ingredientId: ['', Validators.required], storageLocationId: ['', Validators.required],
    quantity: [1, [Validators.required, Validators.min(.000001)]], unit: ['g', Validators.required],
    purchaseDate: [localDate(), Validators.required], expirationDate: [''], notes: [''] });
  filtered = computed(() => this.store.pantry().filter(item =>
    item.name.toLowerCase().includes(this.query().toLowerCase()) && (this.location() === 'all' || item.storageLocationId === this.location())
    && (this.category() === 'all' || item.category === this.category())
    && (this.status() === 'all' || (this.status() === 'attention' ? ['ExpiringSoon', 'Expired'].includes(item.status) && item.quantity > 0 : item.status === this.status()))));

  open(item?: PantryItem): void {
    this.store.error.set(''); this.editing.set(item ?? null); this.newIngredient = false;
    this.form.reset({ ingredientId: item?.ingredientId ?? '', storageLocationId: item?.storageLocationId ?? this.store.locations()[0]?.id ?? '',
      quantity: item?.quantity ?? 1, unit: item?.unit ?? 'g', purchaseDate: item?.purchaseDate ?? this.store.dashboard()?.today ?? localDate(),
      expirationDate: item?.expirationDate ?? '', notes: item?.notes ?? '' });
    if (item) { this.form.controls.ingredientId.disable(); this.form.controls.unit.disable(); }
    else { this.form.controls.ingredientId.enable(); this.form.controls.unit.enable(); }
    this.modal.set('batch');
  }
  ingredientChanged(): void {
    const ingredient = this.store.ingredients().find(ingredient => ingredient.id === this.form.controls.ingredientId.value);
    if (ingredient) this.form.controls.unit.setValue(ingredient.defaultUnit);
  }
  async createIngredient(): Promise<void> {
    let created: Ingredient | undefined;
    if (await this.store.act(async () => { created = await this.store.api.post<Ingredient>('/ingredients', { name: this.ingredientName, category: this.ingredientCategory, defaultUnit: this.form.controls.unit.value, aliases: '' }); }, 'Ingredient added to your catalogue.')) {
      this.form.controls.ingredientId.setValue(created!.id); this.newIngredient = false; this.ingredientName = '';
    }
  }
  async save(): Promise<void> {
    if (this.form.invalid) { this.form.markAllAsTouched(); return; }
    const value = this.form.getRawValue();
    const item = this.editing();
    const body = { ...value, expirationDate: value.expirationDate || null, version: item?.version ?? null };
    if (await this.store.act(() => item ? this.store.api.put(`/pantry/items/${item.id}`, body) : this.store.api.post('/pantry/items', body), item ? 'Batch updated.' : 'A fresh addition to your pantry.')) this.modal.set(null);
  }
  action(item: PantryItem, type: 'consume' | 'discard'): void {
    this.store.error.set(''); this.selected.set(item); this.amount = item.quantity; this.reason = type === 'consume' ? 'Used for cooking' : 'Expired or spoiled'; this.modal.set(type);
  }
  async submitAction(): Promise<void> {
    const item = this.selected()!;
    if (await this.store.act(() => this.store.api.post(`/pantry/items/${item.id}/${this.modal()}`, { quantity: this.amount, unit: item.unit, reason: this.reason }), 'Inventory and history updated.')) this.modal.set(null);
  }
  remove(item: PantryItem): void {
    if (confirm(`Remove ${item.name}, ${item.quantity} ${item.unit}? Its history will be retained.`)) void this.store.act(() => this.store.api.delete(`/pantry/items/${item.id}`), 'Batch removed. History preserved.');
  }
  async showHistory(more = false): Promise<void> {
    if (!more) { this.historyPage = 0; this.history.set([]); }
    await this.store.act(async () => {
      const result = await this.store.api.get<Page<Transaction>>(`/pantry/transactions?page=${++this.historyPage}&pageSize=50`);
      this.history.update(history => [...history, ...result.items]); this.historyTotal.set(result.total); this.modal.set('history');
    }, 'Inventory history loaded.');
  }
}
