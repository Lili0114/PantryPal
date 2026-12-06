import { Component, effect, inject, signal } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { DatePipe } from '@angular/common';
import { Auth, errorMessage, KitchenStore } from './core/api';
import { Icon } from './shared/icon';

@Component({ selector: 'pp-root', imports: [RouterOutlet, RouterLink, RouterLinkActive, Icon, DatePipe], templateUrl: './app.html' })
export class App {
  auth = inject(Auth);
  store = inject(KitchenStore);
  mobileMenu = signal(false);
  date = new Date();
  nav = [
    { path: 'dashboard', label: 'Overview', icon: 'grid' }, { path: 'pantry', label: 'My pantry', icon: 'pantry' },
    { path: 'recipes', label: 'Recipes', icon: 'recipe' }, { path: 'meal-planner', label: 'Meal planner', icon: 'calendar' },
    { path: 'shopping-list', label: 'Shopping lists', icon: 'bag' }
  ];
  constructor() {
    effect(() => {
      const user = this.auth.user();
      if (user) void this.store.reload(); else this.store.reset();
    });
  }
  async logout(): Promise<void> {
    try { await this.auth.signOut(); this.mobileMenu.set(false); } catch (error) { this.store.error.set(errorMessage(error)); }
  }
}
