import { Component, computed, inject } from '@angular/core';
import { DatePipe, DecimalPipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { Auth, KitchenStore } from '../../core/api';
import { Icon } from '../../shared/icon';
import { foodEmoji } from '../../shared/models';

@Component({ imports: [RouterLink, Icon, DatePipe, DecimalPipe], templateUrl: './dashboard.html' })
export class DashboardPage {
  auth = inject(Auth);
  store = inject(KitchenStore);
  emoji = foodEmoji;
  attention = computed(() => this.store.pantry().filter(item => item.quantity > 0 && ['ExpiringSoon', 'Expired'].includes(item.status)).slice(0, 4));
  upcoming = computed(() => this.store.plans().flatMap(plan => plan.items).filter(meal => meal.date >= (this.store.dashboard()?.today ?? ''))
    .sort((first, second) => first.date.localeCompare(second.date)).slice(0, 3));
  shopping = computed(() => this.store.lists().flatMap(list => list.items).filter(item => !item.isChecked).slice(0, 4));
  seed(): void {
    if (confirm('Add a clearly fictional sample kitchen with 12 groceries, 3 recipes, a meal plan, and a shopping list?'))
      void this.store.act(() => this.store.api.post('/users/sample-data'), 'Your sample kitchen is ready to explore.');
  }
}
