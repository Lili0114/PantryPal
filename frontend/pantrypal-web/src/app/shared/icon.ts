import { Component, input } from '@angular/core';

const paths: Record<string, string> = {
  leaf: 'M5 17C1 7 11 3 21 3c0 11-4 17-12 14M3 21 15 9',
  grid: 'M3 3h7v7H3zM14 3h7v7h-7zM3 14h7v7H3zM14 14h7v7h-7z',
  pantry: 'M4 4h16v17H4zM4 12h16M8 7v2M8 15v3M7 1v3M17 1v3',
  recipe: 'M4 3h13a3 3 0 0 1 3 3v15H7a3 3 0 0 1-3-3V3Zm0 14h16M8 7h8M8 11h5',
  calendar: 'M3 5h18v16H3zM7 2v6M17 2v6M3 10h18M7 14h2M15 14h2M7 17h2',
  bag: 'M5 7h14l2 14H3L5 7Zm3 0V5a4 4 0 0 1 8 0v2',
  scan: 'M8 3H3v5M16 3h5v5M3 16v5h5M21 16v5h-5M4 12h16M8 8v8M12 8v8M16 8v8',
  sparkle: 'm12 2 3 7 7 3-7 3-3 7-3-7-7-3 7-3 3-7ZM20 2v4M18 4h4',
  chart: 'M4 3v18h17M8 17v-4M13 17V8M18 17V4',
  settings: 'M9 3h6l1 3 3 1 2 5-2 5-3 1-1 3H9l-1-3-3-1-2-5 2-5 3-1 1-3Zm6 9a3 3 0 1 1-6 0 3 3 0 0 1 6 0',
  plus: 'M12 5v14M5 12h14', arrow: 'M5 12h14m-5-5 5 5-5 5', chevron: 'm9 5 7 7-7 7',
  search: 'M10 3a7 7 0 1 1 0 14 7 7 0 0 1 0-14Zm5 12 6 6',
  clock: 'M12 3a9 9 0 1 1 0 18 9 9 0 0 1 0-18Zm0 4v6l4 2',
  check: 'm5 12 4 4L19 6', close: 'm6 6 12 12M18 6 6 18',
  heart: 'M12 21 3 12C-3 4 8-1 12 6c4-7 15-2 9 6l-9 9Z',
  edit: 'm14 5 5 5M3 21l5-1L21 7l-4-4L4 16l-1 5Z',
  trash: 'M3 6h18M9 6V3h6v3M5 6l1 15h12l1-15M10 10v7M14 10v7',
  logout: 'M9 3H3v18h6M8 12h13m-5-5 5 5-5 5', menu: 'M3 6h18M3 12h18M3 18h18',
  warning: 'm12 3 10 18H2L12 3Zm0 6v5m0 3v1', users: 'M12 3a4 4 0 1 1 0 8 4 4 0 0 1 0-8ZM4 21v-3a8 8 0 0 1 16 0v3',
  lock: 'M5 10h14v11H5zM8 10V6a4 4 0 0 1 8 0v4m-4 5v2', history: 'M3 11a9 9 0 1 1 2 7M3 4v7h7M12 7v6l4 2',
  sun: 'M12 7a5 5 0 1 1 0 10 5 5 0 0 1 0-10ZM12 1v2m0 18v2M1 12h2m18 0h2M4 4l2 2m12 12 2 2M4 20l2-2M18 6l2-2'
};
@Component({ selector: 'pp-icon', template: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.65" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path [attr.d]="path()" /></svg>', styles: ':host{display:inline-flex;width:21px;height:21px;flex-shrink:0}svg{width:100%;height:100%}' })
export class Icon {
  name = input('leaf');
  path(): string { return paths[this.name()] ?? paths['leaf']; }
}
