import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  TestRequest,
  provideHttpClientTesting,
} from '@angular/common/http/testing';
import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { MENSAGEM_SERVIDOR_INDISPONIVEL } from '../http/recusa';
import { GERENCIADOR_DE_BLOQUEIOS } from '../sessao/bloqueio-entre-abas';
import { AcessoConcedido } from '../sessao/identidade-client';
import { Sessao } from '../sessao/sessao';
import { sessaoExigidaGuard } from './sessao-exigida-guard';

@Component({ template: '' })
class PaginaDeTesteComponent {}

const RENOVACAO = '/api/identidade/renovacao';

const ACESSO: AcessoConcedido = {
  tokenDeAcesso: 'token-1',
  tokenDeAcessoExpiraEm: '2999-01-01T00:00:00Z',
  nomeDoUsuario: 'Ana Souza',
  razaoSocialDaEmpresa: 'Empresa Exemplo Ltda',
};

const PROBLEMA_401 = { title: 'Sessão encerrada. Entre novamente.', status: 401, erros: [] };

const PROBLEMA_403 = { title: 'O acesso da empresa está suspenso.', status: 403, erros: [] };

describe('sessaoExigidaGuard', () => {
  let api: HttpTestingController;
  let router: Router;
  let sessao: Sessao;

  beforeEach(async () => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([
          { path: 'login', component: PaginaDeTesteComponent },
          { path: '', component: PaginaDeTesteComponent, canActivate: [sessaoExigidaGuard] },
          { path: 'pessoas', component: PaginaDeTesteComponent, canActivate: [sessaoExigidaGuard] },
        ]),
        { provide: GERENCIADOR_DE_BLOQUEIOS, useValue: undefined },
      ],
    });
    api = TestBed.inject(HttpTestingController);
    router = TestBed.inject(Router);
    sessao = TestBed.inject(Sessao);
    await RouterTestingHarness.create();
  });

  afterEach(() => {
    api.verify();
  });

  /** Navega e responde a renovação que o guard pede. */
  async function navegarComRenovacao(url: string, responder: (pedido: TestRequest) => void) {
    const navegacao = router.navigateByUrl(url);
    responder(await vi.waitFor(() => api.expectOne(RENOVACAO)));
    await navegacao;
  }

  function estadoDaNavegacao(): unknown {
    return router.lastSuccessfulNavigation()?.extras.state;
  }

  // CA-E07-11 — com sessão na memória, a rota abre sem chamar a API
  it('abre a rota com sessão na memória, sem renovar', async () => {
    sessao.entrar('ana@empresa.com', 'senha-secreta').subscribe();
    api.expectOne('/api/identidade/login').flush(ACESSO);

    await router.navigateByUrl('/pessoas');

    expect(router.url).toBe('/pessoas');
  });

  // CA-E07-11 — sem sessão, restaurada pelo cookie, a rota abre
  it('restaura a sessão pelo cookie e abre a rota pedida', async () => {
    await navegarComRenovacao('/pessoas?pagina=2', (pedido) => pedido.flush(ACESSO));

    expect(router.url).toBe('/pessoas?pagina=2');
    expect(sessao.ativa()).toBe(true);
  });

  // CA-E07-11 — renovação recusada: login com o endereço pedido, sem mensagem
  it('vai para o login com o endereço pedido quando a API recusa a renovação', async () => {
    await navegarComRenovacao('/pessoas?pagina=2', (pedido) =>
      pedido.flush(PROBLEMA_401, { status: 401, statusText: 'Unauthorized' }),
    );

    expect(router.url).toBe('/login?retorno=%2Fpessoas%3Fpagina%3D2');
    expect(estadoDaNavegacao()).toBeUndefined();
  });

  // CA-E07-11 — pedido no início: login sem o retorno
  it('vai para o login sem o retorno quando o pedido é o início', async () => {
    await navegarComRenovacao('/', (pedido) =>
      pedido.flush(PROBLEMA_401, { status: 401, statusText: 'Unauthorized' }),
    );

    expect(router.url).toBe('/login');
  });

  // CA-E07-11 — acesso impedido (403): login com o retorno e a mensagem da API
  it('vai para o login com a mensagem da API quando o acesso está impedido', async () => {
    await navegarComRenovacao('/pessoas', (pedido) =>
      pedido.flush(PROBLEMA_403, { status: 403, statusText: 'Forbidden' }),
    );

    expect(router.url).toBe('/login?retorno=%2Fpessoas');
    expect(estadoDaNavegacao()).toEqual({ mensagem: 'O acesso da empresa está suspenso.' });
  });

  // CA-E07-11 — servidor indisponível: login com o retorno e a mensagem fora do endereço
  it('vai para o login com a mensagem de indisponível quando o servidor não responde', async () => {
    await navegarComRenovacao('/pessoas', (pedido) =>
      pedido.error(new ProgressEvent('error'), { status: 0, statusText: 'Unknown Error' }),
    );

    expect(router.url).toBe('/login?retorno=%2Fpessoas');
    expect(estadoDaNavegacao()).toEqual({ mensagem: MENSAGEM_SERVIDOR_INDISPONIVEL });
  });
});
