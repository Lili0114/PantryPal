import { Component, computed, inject, signal } from '@angular/core';
import { DecimalPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { KitchenStore } from '../../core/api';
import { Dialog } from '../../shared/dialog';
import { Icon } from '../../shared/icon';
import { CATEGORIES, ShoppingItem, UNITS } from '../../shared/models';

@Component({ imports: [DecimalPipe, FormsModule, Dialog, Icon], templateUrl: './shopping-list.html' })
export class ShoppingPage {
  store = inject(KitchenStore);
  selectedId = signal('');
  selected = computed(() => this.store.lists().find(list => list.id === this.selectedId()) ?? this.store.lists()[0]);
  groups = computed(() => [...new Set(this.selected()?.items.map(item => item.category) ?? [])].sort());
  completed = computed(() => this.selected()?.items.filter(item => item.isChecked).length ?? 0);
  modal = signal<'list' | 'item' | 'purchase' | null>(null);
  name = '';
  draft = this.emptyItem();
  editingId: string | null = null;
  purchasing: ShoppingItem | null = null;
  locationId = '';
  expiry = '';
  addToPantry = true;
  categories = CATEGORIES;
  units = UNITS;
  emptyItem() { return { ingredientId: '', name: '', category: 'Other', quantity: 1, unit: 'pieces', isChecked: false }; }
  items(category: string): ShoppingItem[] { return this.selected()?.items.filter(item => item.category === category) ?? []; }
  async createList(): Promise<void> {
    if (await this.store.act(async () => { const result = await this.store.api.post<{ id: string }>('/shopping-lists', { name: this.name }); this.selectedId.set(result.id); }, 'A fresh shopping list.')) this.modal.set(null);
  }
  open(item?: ShoppingItem): void { this.store.error.set(''); this.editingId = item?.id ?? null; this.draft = item ? { ...item, ingredientId: item.ingredientId ?? '' } : this.emptyItem(); this.modal.set('item'); }
  ingredientChanged(): void {
    const ingredient = this.store.ingredients().find(ingredient => ingredient.id === this.draft.ingredientId);
    if (ingredient) { this.draft.name = ingredient.name; this.draft.unit = ingredient.defaultUnit; this.draft.category = ingredient.category; }
  }
  async save(): Promise<void> {
    const base = `/shopping-lists/${this.selected()!.id}/items`;
    const body = { ...this.draft, ingredientId: this.draft.ingredientId || null };
    if (await this.store.act(() => this.editingId ? this.store.api.put(`${base}/${this.editingId}`, body) : this.store.api.post(base, body), 'Shopping list updated.')) this.modal.set(null);
  }
  check(item: ShoppingItem): void {
    void this.store.act(() => this.store.api.put(`/shopping-lists/${this.selected()!.id}/items/${item.id}`, { ...item, isChecked: !item.isChecked }), item.isChecked ? 'Back on the list.' : 'One less thing to pick up.');
  }
  remove(item: ShoppingItem): void {
    if (confirm(`Remove ${item.name} from this shopping list?`)) void this.store.act(() => this.store.api.delete(`/shopping-lists/${this.selected()!.id}/items/${item.id}`), 'Item removed.');
  }
  purchase(item: ShoppingItem): void {
    this.store.error.set(''); this.purchasing = item; this.locationId = this.store.locations()[0]?.id ?? ''; this.expiry = ''; this.addToPantry = !!item.ingredientId; this.modal.set('purchase');
  }
  async confirmPurchase(): Promise<void> {
    if (await this.store.act(() => this.store.api.post(`/shopping-lists/${this.selected()!.id}/items/${this.purchasing!.id}/purchase`,
      { addToPantry: this.addToPantry, storageLocationId: this.locationId || null, expirationDate: this.expiry || null }), this.addToPantry ? 'Purchased and added to your pantry. No duplicate batches.' : 'Marked as purchased.')) this.modal.set(null);
  }
  deleteList(): void {
    if (confirm(`Delete “${this.selected()!.name}” and its shopping items? Inventory will not change.`)) void this.store.act(() => this.store.api.delete(`/shopping-lists/${this.selected()!.id}`), 'Shopping list deleted.');
  }
}
