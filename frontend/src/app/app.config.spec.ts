import { CurrencyPipe, DatePipe, DecimalPipe } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { MatIconRegistry } from '@angular/material/icon';
import { appConfig } from './app.config';
import { Sessao } from './core/sessao/sessao';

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
    TestBed.configureTestingModule({
      providers: [...appConfig.providers, provideHttpClientTesting()],
    });
  });

  // D7 (7.5) — o HttpClient do aplicativo passa pelo interceptor do token
  it('registra o interceptor que anexa o token às chamadas da API', () => {
    const api = TestBed.inject(HttpTestingController);
    TestBed.inject(Sessao).entrar('ana@empresa.com', 'senha-secreta').subscribe();
    api.expectOne('/api/identidade/login').flush({
      tokenDeAcesso: 'token-1',
      tokenDeAcessoExpiraEm: new Date(Date.now() + 900_000).toISOString(),
      nomeDoUsuario: 'Ana Souza',
      razaoSocialDaEmpresa: 'Empresa Exemplo Ltda',
    });

    TestBed.inject(HttpClient).get('/api/pessoas').subscribe();

    const pessoas = api.expectOne('/api/pessoas');
    expect(pessoas.request.headers.get('Authorization')).toBe('Bearer token-1');
    pessoas.flush([]);
    api.verify();
  });

  // D3 (7.6) — o resolvedor dos ícones é registrado pelo appConfig
  it('registra o resolvedor dos ícones servidos pelo próprio ERP', () => {
    const api = TestBed.inject(HttpTestingController);

    TestBed.inject(MatIconRegistry).getNamedSvgIcon('home').subscribe();

    api.expectOne('icones/home.svg').flush('<svg xmlns="http://www.w3.org/2000/svg"></svg>');
    api.verify();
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
