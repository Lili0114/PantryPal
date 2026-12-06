import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Auth, errorMessage } from '../../core/api';
import { Icon } from '../../shared/icon';

@Component({
  imports: [ReactiveFormsModule, Icon],
  template: `<div class="auth-page"><section class="auth-story"><a class="brand"><span class="brand-mark"><pp-icon name="leaf" /></span>Pantry<span>Pal</span>.</a><span class="eyebrow">GOOD FOOD. LESS WASTE. MORE JOY.</span><h1>Make yourself<br>at home.</h1><p>Your groceries, your favorite recipes, your week.<br>One happy little kitchen.</p><div class="auth-food" aria-hidden="true"><span>🥬</span><span>🍋</span><span>🥑</span><span>🍅</span></div><div class="auth-promise"><pp-icon name="lock" />Stored on this computer. No cloud account required.</div></section>
      <section class="auth-panel"><div class="auth-form"><span class="eyebrow">WELCOME TO YOUR KITCHEN</span><h2>{{ mode() === 'register' ? 'A fresh start.' : 'Good to have you back.' }}</h2><p class="muted">{{ mode() === 'register' ? 'Create your local account and let’s get organized.' : 'Sign in and see what’s cooking.' }}</p>
      @if (error() || auth.connectionError()) { <div class="alert error" role="alert">{{ error() || auth.connectionError() }}</div> }
      <form [formGroup]="form" (ngSubmit)="submit()">
        @if (mode() === 'register') { <label>Your name<input formControlName="displayName" autocomplete="name" placeholder="What should we call you?" maxlength="80"></label> }
        <label>Email address<input type="email" formControlName="email" autocomplete="email" placeholder="you@example.com" required></label>
        <label>Password<input type="password" formControlName="password" [autocomplete]="mode() === 'register' ? 'new-password' : 'current-password'" placeholder="At least 10 characters" required minlength="10" maxlength="128"></label>
        @if (mode() === 'register') { <p class="field-help">Use 10+ characters with an uppercase letter, a lowercase letter, and a number. This account exists only in your local database.</p> }
        <button class="button primary full-width" [disabled]="busy() || form.invalid">{{ busy() ? 'Opening your kitchen…' : mode() === 'register' ? 'Create my kitchen' : 'Sign in' }}<pp-icon name="arrow" /></button>
      </form><p class="auth-switch">{{ mode() === 'register' ? 'Already have a kitchen?' : 'New around here?' }} <button class="text-button" (click)="toggle()">{{ mode() === 'register' ? 'Sign in' : 'Create an account' }}</button></p><div class="local-note"><pp-icon name="leaf" /><span>No subscriptions. No automatic AI calls.<br>Just a little more order in your day.</span></div></div></section></div>`
})
export class AuthPage {
  auth = inject(Auth);
  private builder = inject(FormBuilder);
  mode = signal<'login' | 'register'>('register');
  busy = signal(false);
  error = signal('');
  form = this.builder.nonNullable.group({ displayName: [''], email: ['', [Validators.required, Validators.email]], password: ['', [Validators.required, Validators.minLength(10)]] });
  toggle(): void { this.mode.update(mode => mode === 'register' ? 'login' : 'register'); this.error.set(''); }
  async submit(): Promise<void> {
    if (this.form.invalid || this.busy()) return;
    if (this.mode() === 'register' && !this.form.controls.displayName.value.trim()) { this.error.set('Please enter your name.'); return; }
    this.busy.set(true); this.error.set('');
    try { await this.auth.signIn(this.mode(), this.form.getRawValue()); }
    catch (error) { this.error.set(errorMessage(error)); }
    finally { this.busy.set(false); }
  }
}
