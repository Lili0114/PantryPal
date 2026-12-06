import { Component, inject, signal } from '@angular/core';
import { DecimalPipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { KitchenStore, errorMessage } from '../../core/api';
import { Icon } from '../../shared/icon';

interface Insights { totalActions: number; consumed: number; discarded: number; byUnit: { type: string; unit: string; quantity: number }[] }
@Component({ imports: [DecimalPipe, RouterLink, Icon], template: `<div class="page-heading"><div><span class="eyebrow">LITTLE HABITS, A BIGGER PICTURE</span><h1>A more mindful kitchen<span class="heading-dot">.</span></h1><p>Real activity, not made-up savings or nutritional claims.</p></div><a class="button secondary" routerLink="/pantry"><pp-icon name="history" />View pantry history</a></div><div class="stats-grid insights-stats"><article class="stat-card"><span class="stat-icon sage"><pp-icon name="history" /></span><div><span>Recorded inventory actions</span><strong>{{ data()?.totalActions ?? 0 }}</strong></div></article><article class="stat-card"><span class="stat-icon sage"><pp-icon name="leaf" /></span><div><span>Consumption records</span><strong>{{ data()?.consumed ?? 0 }}</strong></div></article><article class="stat-card"><span class="stat-icon amber"><pp-icon name="warning" /></span><div><span>Discard records</span><strong>{{ data()?.discarded ?? 0 }}</strong></div></article></div><section class="panel"><div class="section-heading"><div><h2>Where your ingredients went</h2><p>Quantities stay in compatible units. We never add grams to pieces.</p></div><pp-icon name="chart" /></div>@for (entry of data()?.byUnit ?? []; track $index) { <div class="insight-row"><span class="stat-icon" [class.sage]="entry.type === 'Consumed'" [class.amber]="entry.type === 'Discarded'"><pp-icon [name]="entry.type === 'Consumed' ? 'leaf' : 'warning'" /></span><strong>{{ entry.type }}</strong><span>{{ entry.quantity | number:'1.0-3' }} {{ entry.unit }}</span></div> } @empty { <div class="empty-state compact"><span class="empty-emoji">🌱</span><h3>Every small habit counts.</h3><p>Record ingredient use or food waste in your pantry to start seeing your story here.</p></div> }</section><div class="tip-strip"><pp-icon name="leaf" /><p><strong>A note on these numbers.</strong> A consumption record represents a batch, not a meal. Removing a batch is tracked separately from discarding food. These are all-time local records, not environmental impact estimates.</p></div>` })
export class InsightsPage {
  store = inject(KitchenStore);
  data = signal<Insights | null>(null);
  constructor() { void this.load(); }
  async load(): Promise<void> {
    try { this.data.set(await this.store.api.get<Insights>('/insights')); }
    catch (error) { this.store.error.set(errorMessage(error)); }
  }
}
