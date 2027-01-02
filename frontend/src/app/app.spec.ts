import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MatIconTestingModule } from '@angular/material/icon/testing';
import { Router, provideRouter } from '@angular/router';
import { App } from './app';
import { routes } from './app.routes';
import { GERENCIADOR_DE_BLOQUEIOS } from './core/sessao/bloqueio-entre-abas';
import { AcessoConcedido } from './core/sessao/identidade-client';

const RENOVACAO = '/api/identidade/renovacao';

const ACESSO: AcessoConcedido = {
  tokenDeAcesso: 'token-1',
  tokenDeAcessoExpiraEm: '2999-01-01T00:00:00Z',
  nomeDoUsuario: 'Ana Souza',
  razaoSocialDaEmpresa: 'Empresa Exemplo Ltda',
};

const PROBLEMA_401 = { title: 'Sessão encerrada. Entre novamente.', status: 401, erros: [] };

describe('App', () => {
  let api: HttpTestingController;
  let router: Router;
  let fixture: ComponentFixture<App>;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [App, MatIconTestingModule],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter(routes),
        { provide: GERENCIADOR_DE_BLOQUEIOS, useValue: undefined },
      ],
    });
    api = TestBed.inject(HttpTestingController);
    router = TestBed.inject(Router);
    fixture = TestBed.createComponent(App);
  });

  afterEach(() => {
    api.verify();
  });

  function tela(): HTMLElement {
    return fixture.nativeElement as HTMLElement;
  }

  /** Navega, responde a renovação que o guard da sessão pede e espera a tela. */
  async function abrirComRenovacao(url: string, aceita: boolean): Promise<void> {
    const navegacao = router.navigateByUrl(url);
    const pedido = await vi.waitFor(() => api.expectOne(RENOVACAO));
    if (aceita) {
      pedido.flush(ACESSO);
    } else {
      pedido.flush(PROBLEMA_401, { status: 401, statusText: 'Unauthorized' });
    }
    await navegacao;
    await fixture.whenStable();
  }

  // CA-E07-11 — sem sessão, a rota do layout leva ao login
  it('mostra a tela de login quando não há sessão', async () => {
    await abrirComRenovacao('/', false);

    expect(router.url).toBe('/login');
    expect(tela().querySelector('app-login form')).not.toBeNull();
    expect(tela().querySelector('app-layout')).toBeNull();
  });

  // CA-E07-11 e CA-E07-13 — restaurada a sessão, o layout abre com a página inicial
  it('mostra o layout e a página inicial com a sessão restaurada pelo cookie', async () => {
    await abrirComRenovacao('/', true);

    expect(router.url).toBe('/');
    expect(tela().querySelector('app-layout .usuario')?.textContent).toBe('Ana Souza');
    expect(tela().querySelector('app-layout main h1')?.textContent).toBe('Início');
  });

  // CA-E07-11 e D6 — com sessão, o login e um endereço que não existe vão para o início
  it('leva ao início quem tem sessão e abre o login ou um endereço que não existe', async () => {
    await abrirComRenovacao('/', true);

    for (const url of ['/login', '/nao-existe']) {
      await router.navigateByUrl(url);
      await fixture.whenStable();

      expect(router.url).toBe('/');
      expect(tela().querySelector('app-layout main h1')?.textContent).toBe('Início');
    }
  });
});
