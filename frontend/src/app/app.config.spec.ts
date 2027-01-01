import { CurrencyPipe, DatePipe, DecimalPipe } from '@angular/common';
import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { appConfig } from './app.config';

@Component({
  imports: [DatePipe, DecimalPipe, CurrencyPipe],
  template: `<span id="data">{{ data | date: 'shortDate' }}</span>
    <span id="numero">{{ numero | number: '1.2-2' }}</span>
    <span id="moeda">{{ numero | currency }}</span>`,
})
class FormatosComponent {
  protected readonly data = new Date(2026, 11, 31);
  protected readonly numero = 1234.56;
}

describe('appConfig', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({ providers: appConfig.providers });
  });

  // CA-E07-14 — Textos e formatos em português
  it('formata data, número e moeda pelos pipes no padrão pt-BR', async () => {
    const fixture = TestBed.createComponent(FormatosComponent);
    await fixture.whenStable();
    const elemento = fixture.nativeElement as HTMLElement;

    expect(elemento.querySelector('#data')?.textContent).toBe('31/12/2026');
    expect(elemento.querySelector('#numero')?.textContent).toBe('1.234,56');
    expect(elemento.querySelector('#moeda')?.textContent).toBe('R$ 1.234,56');
  });
});
