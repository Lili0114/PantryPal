import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { KitchenStore, errorMessage } from '../../core/api';
import { Icon } from '../../shared/icon';

interface Message { role: string; content: string }
interface ConversationSummary { id: string; title: string }
@Component({
  imports: [FormsModule, RouterLink, Icon, MatProgressSpinnerModule],
  template: `<div class="page-heading"><div><span class="eyebrow">A HELPING HAND, NOT A REPLACEMENT FOR YOURS</span><h1>Your kitchen companion<span class="heading-dot">.</span></h1><p>A little inspiration, grounded in what you really have.</p></div><span class="pill" [class.fresh]="store.ai()?.enabled"><pp-icon name="sparkle" />{{ store.ai()?.enabled ? store.ai()?.provider : 'AI is off' }}</span></div>
    @if (!store.ai()?.enabled) {
      <section class="assistant-welcome panel"><span class="assistant-orb"><pp-icon name="sparkle" /></span><h2>A good kitchen doesn't need AI.</h2><p>Your assistant is switched off, so your kitchen data stays here.<br>Recipe matching, shopping-list calculations, and meal planning still work, entirely locally.</p><div class="suggestion-grid"><a routerLink="/recipes"><pp-icon name="recipe" /><strong>What can I cook?</strong><span>Find recipes using your real pantry.</span><pp-icon name="arrow" /></a><a routerLink="/pantry" [queryParams]="{status: 'attention'}"><pp-icon name="clock" /><strong>What should I use first?</strong><span>See what needs a little attention.</span><pp-icon name="arrow" /></a><a routerLink="/meal-planner"><pp-icon name="calendar" /><strong>Make a plan for the week</strong><span>Turn saved recipes into a shopping list.</span><pp-icon name="arrow" /></a></div><p class="field-help">Optional OpenAI and Gemini adapters are included. Enabling one requires backend configuration and explicitly sends requests and selected kitchen data to that provider. See Settings and the local README.</p></section>
    } @else {
      <div class="alert info"><pp-icon name="lock" /><span>Messages and requested kitchen data are sent to {{ store.ai()?.provider }}. Tools are read-only; the assistant cannot change your inventory.</span></div><div class="chat-toolbar"><select aria-label="Saved conversation" [ngModel]="conversationId()" (ngModelChange)="open($event)"><option value="">New conversation</option>@for (conversation of conversations(); track conversation.id) { <option [value]="conversation.id">{{ conversation.title }}</option> }</select><button class="button secondary" (click)="newChat()">New conversation</button>@if (conversationId()) { <button class="icon-button" aria-label="Delete conversation" (click)="remove()"><pp-icon name="trash" /></button> }</div><section class="panel chat-panel"><div class="chat-messages" aria-live="polite">@for (message of messages(); track $index) { <div class="chat-message" [class.user-message]="message.role === 'user'"><span class="eyebrow">{{ message.role === 'user' ? 'YOU' : 'PANTRYPAL' }}</span><p>{{ message.content }}</p></div> } @empty { <div class="chat-empty"><pp-icon name="sparkle" /><h2>What's on your mind?</h2><p>Try “What can I cook with ingredients I should use soon?”</p></div> }@if (busy()) { <div class="assistant-thinking"><mat-spinner diameter="22" />Checking your kitchen…</div> }</div><form class="chat-input" (ngSubmit)="send()"><textarea name="message" [(ngModel)]="message" rows="2" maxlength="4000" placeholder="Ask about your pantry, recipes, or plans…" aria-label="Message to kitchen assistant"></textarea><button class="button primary" [disabled]="busy() || !message.trim()"><pp-icon name="arrow" />Send</button></form></section>
    }`
})
export class AssistantPage {
  store = inject(KitchenStore);
  messages = signal<Message[]>([]);
  conversations = signal<ConversationSummary[]>([]);
  conversationId = signal('');
  busy = signal(false);
  message = '';
  constructor() { void this.load(); }
  async load(): Promise<void> {
    try { this.conversations.set(await this.store.api.get<ConversationSummary[]>('/ai/conversations')); }
    catch (error) { this.store.error.set(errorMessage(error)); }
  }
  newChat(): void { this.conversationId.set(''); this.messages.set([]); }
  async open(id: string): Promise<void> {
    if (!id) { this.newChat(); return; }
    try { const conversation = await this.store.api.get<{ messages: Message[] }>(`/ai/conversations/${id}`); this.messages.set(conversation.messages); this.conversationId.set(id); }
    catch (error) { this.store.error.set(errorMessage(error)); }
  }
  async send(): Promise<void> {
    if (this.busy() || !this.message.trim()) return;
    this.busy.set(true); this.store.error.set('');
    const text = this.message;
    try {
      const result = await this.store.api.post<{ text: string; conversationId: string }>('/ai/chat', { message: text, conversationId: this.conversationId() || null });
      this.messages.update(messages => [...messages, { role: 'user', content: text }, { role: 'assistant', content: result.text }]);
      this.conversationId.set(result.conversationId); this.message = ''; await this.load();
    } catch (error) { this.store.error.set(errorMessage(error)); }
    finally { this.busy.set(false); }
  }
  async remove(): Promise<void> {
    if (confirm('Delete this conversation from the local database? Provider-side retention is controlled by the provider.')) {
      if (await this.store.act(() => this.store.api.delete(`/ai/conversations/${this.conversationId()}`), 'Local conversation deleted.')) { this.newChat(); await this.load(); }
    }
  }
}
