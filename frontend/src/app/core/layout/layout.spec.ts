import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  TestRequest,
  provideHttpClientTesting,
} from '@angular/common/http/testing';
import { Component } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MatIconTestingModule } from '@angular/material/icon/testing';
import { Router, provideRouter } from '@angular/router';
import { GERENCIADOR_DE_BLOQUEIOS } from '../sessao/bloqueio-entre-abas';
import { Sessao } from '../sessao/sessao';
import { Layout } from './layout';

@Component({ template: '' })
class PaginaDeTesteComponent {}

const SAIDA = '/api/identidade/saida';

describe('Layout', () => {
  let api: HttpTestingController;
  let sessao: Sessao;
  let router: Router;
  let fixture: ComponentFixture<Layout>;
  let elemento: HTMLElement;

  beforeEach(async () => {
    TestBed.configureTestingModule({
      imports: [Layout, MatIconTestingModule],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([{ path: 'login', component: PaginaDeTesteComponent }]),
        { provide: GERENCIADOR_DE_BLOQUEIOS, useValue: undefined },
      ],
    });
    api = TestBed.inject(HttpTestingController);
    sessao = TestBed.inject(Sessao);
    router = TestBed.inject(Router);

    sessao.entrar('ana@empresa.com', 'senha-secreta').subscribe();
    api.expectOne('/api/identidade/login').flush({
      tokenDeAcesso: 'token-1',
      tokenDeAcessoExpiraEm: '2999-01-01T00:00:00Z',
      nomeDoUsuario: 'Ana Souza',
      razaoSocialDaEmpresa: 'Empresa Exemplo Ltda',
    });

    fixture = TestBed.createComponent(Layout);
    elemento = fixture.nativeElement as HTMLElement;
    await fixture.whenStable();
  });

  afterEach(() => {
    api.verify();
  });

  function botaoSair(): HTMLButtonElement {
    return elemento.querySelector('button.sair') as HTMLButtonElement;
  }

  async function sair(responder: (pedido: TestRequest) => void) {
    botaoSair().click();
    await fixture.whenStable();
    expect(botaoSair().disabled).toBe(true);

    const pedido = api.expectOne(SAIDA);
    expect(pedido.request.method).toBe('POST');
    responder(pedido);
    await fixture.whenStable();
  }

  // CA-E07-13 — a barra e o menu lateral
  it('mostra o usuário, a empresa, o Sair e o item Início do menu', () => {
    expect(elemento.querySelector('.usuario')?.textContent).toBe('Ana Souza');
    expect(elemento.querySelector('.empresa')?.textContent).toBe('Empresa Exemplo Ltda');
    expect(botaoSair().textContent?.trim()).toBe('Sair');

    const itens = [...elemento.querySelectorAll('mat-nav-list a')];
    expect(itens.map((item) => item.textContent?.trim())).toEqual(['Início']);
    expect(itens[0].getAttribute('href')).toBe('/');
  });

  // CA-E07-13 — o Sair encerra na API, limpa a memória e vai para o login
  it('sai pela API, com o botão desabilitado até a resposta, e vai para o login', async () => {
    await sair((pedido) => pedido.flush(null, { status: 204, statusText: 'No Content' }));

    expect(sessao.ativa()).toBe(false);
    expect(router.url).toBe('/login');
  });

  // CA-E07-13 — também quando a chamada falha
  it('limpa a memória e vai para o login também quando a saída falha', async () => {
    await sair((pedido) =>
      pedido.flush(null, { status: 500, statusText: 'Internal Server Error' }),
    );

    expect(sessao.ativa()).toBe(false);
    expect(router.url).toBe('/login');
  });

  // CA-E07-13 — também com o servidor indisponível
  it('limpa a memória e vai para o login também com o servidor indisponível', async () => {
    await sair((pedido) =>
      pedido.error(new ProgressEvent('error'), { status: 0, statusText: 'Unknown Error' }),
    );

    expect(sessao.ativa()).toBe(false);
    expect(router.url).toBe('/login');
  });
});
