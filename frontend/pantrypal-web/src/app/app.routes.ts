import { inject } from '@angular/core';
import { CanActivateFn, Router, Routes } from '@angular/router';
import { Auth } from './core/api';

const authenticated: CanActivateFn = () => inject(Auth).user() ? true : inject(Router).createUrlTree(['/login']);
const guest: CanActivateFn = () => inject(Auth).user() ? inject(Router).createUrlTree(['/dashboard']) : true;
export const routes: Routes = [
  { path: 'login', canActivate: [guest], loadComponent: () => import('./features/auth/auth').then(module => module.AuthPage) },
  { path: 'dashboard', canActivate: [authenticated], loadComponent: () => import('./features/dashboard/dashboard').then(module => module.DashboardPage) },
  { path: 'pantry', canActivate: [authenticated], loadComponent: () => import('./features/pantry/pantry').then(module => module.PantryPage) },
  { path: 'recipes', canActivate: [authenticated], loadComponent: () => import('./features/recipes/recipes').then(module => module.RecipesPage) },
  { path: 'meal-planner', canActivate: [authenticated], loadComponent: () => import('./features/meal-planner/meal-planner').then(module => module.MealPlannerPage) },
  { path: 'shopping-list', canActivate: [authenticated], loadComponent: () => import('./features/shopping-list/shopping-list').then(module => module.ShoppingPage) },
  { path: 'assistant', canActivate: [authenticated], loadComponent: () => import('./features/assistant/assistant').then(module => module.AssistantPage) },
  { path: 'scan', canActivate: [authenticated], loadComponent: () => import('./features/scanner/scanner').then(module => module.ScannerPage) },
  { path: 'insights', canActivate: [authenticated], loadComponent: () => import('./features/insights/insights').then(module => module.InsightsPage) },
  { path: 'settings', canActivate: [authenticated], loadComponent: () => import('./features/settings/settings').then(module => module.SettingsPage) },
  { path: '', pathMatch: 'full', redirectTo: 'dashboard' },
  { path: '**', redirectTo: 'dashboard' }
];
