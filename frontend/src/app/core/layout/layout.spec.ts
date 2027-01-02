import { BreakpointObserver, BreakpointState } from '@angular/cdk/layout';
import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  TestRequest,
  provideHttpClientTesting,
} from '@angular/common/http/testing';
import { Component } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MatIconTestingModule } from '@angular/material/icon/testing';
import { MatSidenav } from '@angular/material/sidenav';
import { By } from '@angular/platform-browser';
import { Router, provideRouter } from '@angular/router';
import { BehaviorSubject, map } from 'rxjs';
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
  let telaEstreita: BehaviorSubject<boolean>;

  beforeEach(async () => {
    telaEstreita = new BehaviorSubject(false);
    TestBed.configureTestingModule({
      imports: [Layout, MatIconTestingModule],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([
          { path: '', component: PaginaDeTesteComponent },
          { path: 'login', component: PaginaDeTesteComponent },
        ]),
        { provide: GERENCIADOR_DE_BLOQUEIOS, useValue: undefined },
        {
          provide: BreakpointObserver,
          useValue: {
            observe: () =>
              telaEstreita.pipe(map((matches): BreakpointState => ({ matches, breakpoints: {} }))),
          },
        },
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

  function menu(): MatSidenav {
    return fixture.debugElement.query(By.directive(MatSidenav)).injector.get(MatSidenav);
  }

  function botaoAbrirMenu(): HTMLButtonElement | null {
    return elemento.querySelector('button.abrir-menu');
  }

  function itemInicio(): HTMLAnchorElement {
    return elemento.querySelector('mat-nav-list a') as HTMLAnchorElement;
  }

  /** Muda a largura que o `BreakpointObserver` falso informa e espera a tela. */
  async function mudarLargura(estreita: boolean): Promise<void> {
    telaEstreita.next(estreita);
    await fixture.whenStable();
  }

  async function clicar(elementoClicado: HTMLElement | null): Promise<void> {
    elementoClicado?.click();
    await fixture.whenStable();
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

  // CA-E08-03 — com 960 px ou mais, o menu fica fixo e aberto, sem o botão
  it('deixa o menu fixo e aberto na tela larga, sem o botão e com a empresa', () => {
    expect(menu().mode).toBe('side');
    expect(menu().opened).toBe(true);
    expect(botaoAbrirMenu()).toBeNull();
    expect(elemento.querySelector('.empresa')).not.toBeNull();
  });

  // CA-E08-03 — abaixo de 960 px, o menu fica fechado, por cima do conteúdo, e a empresa some
  it('recolhe o menu na tela estreita, mostra o botão e esconde a empresa', async () => {
    await mudarLargura(true);

    expect(menu().mode).toBe('over');
    expect(menu().opened).toBe(false);
    expect(botaoAbrirMenu()?.getAttribute('aria-label')).toBe('Abrir menu');
    expect(botaoAbrirMenu()?.getAttribute('aria-expanded')).toBe('false');
    expect(elemento.querySelector('.empresa')).toBeNull();
    expect(elemento.querySelector('.usuario')?.textContent).toBe('Ana Souza');
    expect(botaoSair()).not.toBeNull();
  });

  // CA-E08-03 e D2 — o botão abre e fecha o menu, com o aria-expanded
  it('abre e fecha o menu pelo botão da barra', async () => {
    await mudarLargura(true);

    await clicar(botaoAbrirMenu());
    expect(menu().opened).toBe(true);
    expect(botaoAbrirMenu()?.getAttribute('aria-expanded')).toBe('true');

    await clicar(botaoAbrirMenu());
    expect(menu().opened).toBe(false);
    expect(botaoAbrirMenu()?.getAttribute('aria-expanded')).toBe('false');
  });

  // CA-E08-03 — escolher um item fecha o menu na tela estreita, e não na larga
  it('fecha o menu ao escolher um item só na tela estreita', async () => {
    await clicar(itemInicio());
    expect(menu().opened).toBe(true);

    await mudarLargura(true);
    await clicar(botaoAbrirMenu());
    await clicar(itemInicio());
    expect(menu().opened).toBe(false);
  });

  // CA-E08-03 — a passagem de uma largura para a outra
  it('fecha o menu ao passar para a tela estreita e abre ao voltar para a larga', async () => {
    await mudarLargura(true);
    expect(menu().opened).toBe(false);

    await mudarLargura(false);
    expect(menu().mode).toBe('side');
    expect(menu().opened).toBe(true);
    expect(botaoAbrirMenu()).toBeNull();
    expect(elemento.querySelector('.empresa')).not.toBeNull();
  });
});
