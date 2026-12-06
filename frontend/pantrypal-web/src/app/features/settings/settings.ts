import { Component, effect, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormBuilder, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { Auth, KitchenStore, errorMessage } from '../../core/api';
import { Dialog } from '../../shared/dialog';
import { Icon } from '../../shared/icon';
import { CATEGORIES, Ingredient, Location, UNITS } from '../../shared/models';

interface Token { id: string; name: string; expiresAt: string }
@Component({ imports: [DatePipe, FormsModule, ReactiveFormsModule, Dialog, Icon], templateUrl: './settings.html' })
export class SettingsPage {
  store = inject(KitchenStore);
  auth = inject(Auth);
  private builder = inject(FormBuilder);
  modal = signal<'ingredient' | 'location' | null>(null);
  editId: string | null = null;
  ingredient = { name: '', category: 'Vegetables', defaultUnit: 'g', aliases: '' };
  location = { name: '', type: 'Custom' };
  categories = CATEGORIES;
  units = UNITS;
  tokens = signal<Token[]>([]);
  revealedToken = signal('');
  tokenName = 'Local MCP client';
  form = this.builder.nonNullable.group({ warningDays: [3, [Validators.required, Validators.min(0), Validators.max(30)]], timeZone: ['UTC', Validators.required],
    dietaryPreferences: [''], defaultServings: [2, [Validators.required, Validators.min(1), Validators.max(100)]], lowStockThreshold: [1, [Validators.min(0), Validators.max(1000)]] });
  constructor() {
    effect(() => { const preferences = this.store.preferences(); if (preferences) this.form.patchValue(preferences); });
    void this.loadTokens();
  }
  savePreferences(): void { if (this.form.valid) void this.store.act(() => this.store.api.put('/users/preferences', this.form.getRawValue()), 'Your kitchen preferences are saved.'); }
  browserZone(): void { this.form.controls.timeZone.setValue(Intl.DateTimeFormat().resolvedOptions().timeZone); }
  editIngredient(item?: Ingredient): void { this.editId = item?.id ?? null; this.ingredient = item ? { ...item } : { name: '', category: 'Vegetables', defaultUnit: 'g', aliases: '' }; this.store.error.set(''); this.modal.set('ingredient'); }
  editLocation(item?: Location): void { this.editId = item?.id ?? null; this.location = item ? { ...item } : { name: '', type: 'Custom' }; this.store.error.set(''); this.modal.set('location'); }
  async saveEntity(): Promise<void> {
    const path = this.modal() === 'ingredient' ? '/ingredients' : '/locations';
    const body = this.modal() === 'ingredient' ? this.ingredient : this.location;
    if (await this.store.act(() => this.editId ? this.store.api.put(`${path}/${this.editId}`, body) : this.store.api.post(path, body), 'Saved to your kitchen.')) this.modal.set(null);
  }
  remove(path: string, id: string, name: string): void {
    if (confirm(`Delete ${name}? Referenced catalogue entries and historical locations cannot be deleted.`)) void this.store.act(() => this.store.api.delete(`${path}/${id}`), 'Entry removed.');
  }
  async loadTokens(): Promise<void> {
    try { this.tokens.set(await this.store.api.get<Token[]>('/auth/tokens')); }
    catch (error) { this.store.error.set(errorMessage(error)); }
  }
  async createToken(): Promise<void> {
    if (!confirm('Create a read-only token? Anyone holding it can read your kitchen through the local API for 30 days, until you revoke it.')) return;
    await this.store.act(async () => {
      const result = await this.store.api.post<{ token: string }>('/auth/tokens', { name: this.tokenName }); this.revealedToken.set(result.token); await this.loadTokens();
    }, 'Read-only token created. Copy it now; it is shown only once.');
  }
  async revoke(token: Token): Promise<void> {
    if (confirm(`Revoke “${token.name}” immediately?`)) await this.store.act(async () => { await this.store.api.delete(`/auth/tokens/${token.id}`); this.revealedToken.set(''); await this.loadTokens(); }, 'Token revoked.');
  }
}
