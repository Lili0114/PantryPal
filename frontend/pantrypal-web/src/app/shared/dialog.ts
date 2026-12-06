import { Component, input, output } from '@angular/core';
import { A11yModule } from '@angular/cdk/a11y';
import { Icon } from './icon';

@Component({
  selector: 'pp-dialog', imports: [A11yModule, Icon],
  template: `<div class="modal-backdrop" (click)="closed.emit()"></div>
    <section class="modal" role="dialog" aria-modal="true" [attr.aria-label]="title()" cdkTrapFocus [cdkTrapFocusAutoCapture]="true" (keydown.escape)="closed.emit()">
      <div class="modal-heading"><div><span class="eyebrow">YOUR KITCHEN, YOUR WAY</span><h2>{{ title() }}</h2></div>
      <button type="button" class="icon-button" aria-label="Close dialog" (click)="closed.emit()"><pp-icon name="close" /></button></div>
      <ng-content />
    </section>`
})
export class Dialog { title = input.required<string>(); closed = output<void>(); }
