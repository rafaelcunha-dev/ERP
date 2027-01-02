import {
  HttpClient,
  HttpErrorResponse,
  provideHttpClient,
  withInterceptors,
} from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { GERENCIADOR_DE_BLOQUEIOS } from '../sessao/bloqueio-entre-abas';
import { AcessoConcedido } from '../sessao/identidade-client';
import { Sessao } from '../sessao/sessao';
import { autenticacaoInterceptor } from './autenticacao-interceptor';

@Component({ template: '' })
class LoginDeTesteComponent {}

const AGORA = new Date('2027-01-01T12:00:00Z');

const PROBLEMA_401 = { title: 'Sessão encerrada. Entre novamente.', status: 401, erros: [] };

function acesso(token: string, segundosAteVencer: number): AcessoConcedido {
  return {
    tokenDeAcesso: token,
    tokenDeAcessoExpiraEm: new Date(AGORA.getTime() + segundosAteVencer * 1000).toISOString(),
    nomeDoUsuario: 'Ana Souza',
    razaoSocialDaEmpresa: 'Empresa Exemplo Ltda',
  };
}

describe('autenticacaoInterceptor', () => {
  let http: HttpClient;
  let api: HttpTestingController;
  let sessao: Sessao;
  let router: Router;
  let navegar: ReturnType<typeof vi.spyOn>;

  beforeEach(() => {
    vi.useFakeTimers({ toFake: ['Date'] });
    vi.setSystemTime(AGORA);
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([autenticacaoInterceptor])),
        provideHttpClientTesting(),
        provideRouter([{ path: 'login', component: LoginDeTesteComponent }]),
        { provide: GERENCIADOR_DE_BLOQUEIOS, useValue: undefined },
      ],
    });
    http = TestBed.inject(HttpClient);
    api = TestBed.inject(HttpTestingController);
    sessao = TestBed.inject(Sessao);
    router = TestBed.inject(Router);
    navegar = vi.spyOn(router, 'navigate').mockResolvedValue(true);
  });

  afterEach(() => {
    api.verify();
    vi.useRealTimers();
  });

  function entrarCom(resposta: AcessoConcedido): void {
    sessao.entrar('ana@empresa.com', 'senha-secreta').subscribe();
    api.expectOne('/api/identidade/login').flush(resposta);
  }

  // CA-E07-07 — Token só para a própria API, nunca a empresa
  it('anexa o token só às chamadas da própria API e não acrescenta mais nada', () => {
    entrarCom(acesso('token-1', 900));
    const corpo = { nome: 'Maria' };

    http.post('/api/pessoas', corpo).subscribe();
    http.post('/api/identidade/renovacao', null).subscribe();
    http.get('https://viacep.com.br/ws/01001000/json/').subscribe();
    http.get('api/pessoas').subscribe();

    const pessoas = api.expectOne('/api/pessoas');
    expect(pessoas.request.headers.keys()).toEqual(['Authorization']);
    expect(pessoas.request.headers.get('Authorization')).toBe('Bearer token-1');
    expect(pessoas.request.params.keys()).toEqual([]);
    expect(pessoas.request.body).toBe(corpo);

    for (const url of [
      '/api/identidade/renovacao',
      'https://viacep.com.br/ws/01001000/json/',
      'api/pessoas',
    ]) {
      const pedido = api.expectOne(url);
      expect(pedido.request.headers.keys()).toEqual([]);
      expect(pedido.request.params.keys()).toEqual([]);
      pedido.flush({});
    }
    pessoas.flush({});
  });

  // CA-E07-08 — renovação antes, quando o token vence em menos de 30 segundos
  it('renova antes de enviar quando o token vence em menos de 30 segundos', () => {
    entrarCom(acesso('token-1', 10));

    http.get('/api/pessoas').subscribe();
    api.expectOne('/api/identidade/renovacao').flush(acesso('token-2', 900));

    const pessoas = api.expectOne('/api/pessoas');
    expect(pessoas.request.headers.get('Authorization')).toBe('Bearer token-2');
    pessoas.flush([]);
  });

  // CA-E07-08 — depois de um 401, uma renovação e uma só repetição
  it('renova e repete uma vez depois de um 401, e devolve o segundo 401', () => {
    entrarCom(acesso('token-1', 900));
    let erro: HttpErrorResponse | undefined;

    http.get('/api/pessoas').subscribe({ error: (e: HttpErrorResponse) => (erro = e) });
    api.expectOne('/api/pessoas').flush(null, { status: 401, statusText: 'Unauthorized' });
    api.expectOne('/api/identidade/renovacao').flush(acesso('token-2', 900));

    const repeticao = api.expectOne('/api/pessoas');
    expect(repeticao.request.headers.get('Authorization')).toBe('Bearer token-2');
    repeticao.flush(null, { status: 401, statusText: 'Unauthorized' });

    api.expectNone('/api/identidade/renovacao');
    expect(erro?.status).toBe(401);
  });

  // CA-E07-09 — renovação recusada limpa a sessão e leva ao login com a mensagem
  // CA-E08-01 — a partir do início, o login vai sem o retorno
  it('vai para o login com a mensagem da API quando a renovação é recusada', () => {
    entrarCom(acesso('token-1', 10));
    let erro: HttpErrorResponse | undefined;

    http.get('/api/pessoas').subscribe({ error: (e: HttpErrorResponse) => (erro = e) });
    api
      .expectOne('/api/identidade/renovacao')
      .flush(PROBLEMA_401, { status: 401, statusText: 'Unauthorized' });

    api.expectNone('/api/pessoas');
    expect(sessao.ativa()).toBe(false);
    expect(navegar).toHaveBeenCalledWith(['/login'], {
      queryParams: {},
      state: { mensagem: 'Sessão encerrada. Entre novamente.' },
    });
    expect(erro?.status).toBe(401);
  });

  // CA-E08-01 — renovação recusada: login com a tela atual no retorno e a mensagem
  it('vai para o login com a tela atual no retorno quando a renovação é recusada', () => {
    vi.spyOn(router, 'url', 'get').mockReturnValue('/pessoas?busca=maria&pagina=2');
    entrarCom(acesso('token-1', 10));

    http.get('/api/pessoas').subscribe({ error: () => undefined });
    api
      .expectOne('/api/identidade/renovacao')
      .flush(PROBLEMA_401, { status: 401, statusText: 'Unauthorized' });

    expect(navegar).toHaveBeenCalledWith(['/login'], {
      queryParams: { retorno: '/pessoas?busca=maria&pagina=2' },
      state: { mensagem: 'Sessão encerrada. Entre novamente.' },
    });
  });

  // CA-E08-01 — já no login, nenhuma navegação nova; o erro chega a quem chamou
  it('não navega de novo quando a renovação é recusada já no login', () => {
    vi.spyOn(router, 'url', 'get').mockReturnValue('/login?retorno=%2Fpessoas');
    entrarCom(acesso('token-1', 10));
    let erro: HttpErrorResponse | undefined;

    http.get('/api/pessoas').subscribe({ error: (e: HttpErrorResponse) => (erro = e) });
    api
      .expectOne('/api/identidade/renovacao')
      .flush(PROBLEMA_401, { status: 401, statusText: 'Unauthorized' });

    expect(navegar).not.toHaveBeenCalled();
    expect(sessao.ativa()).toBe(false);
    expect(erro?.status).toBe(401);
  });

  // D7 (7.5) — com o servidor indisponível, não há navegação e a sessão fica
  it('não vai para o login quando o servidor está indisponível na renovação', () => {
    entrarCom(acesso('token-1', 10));
    let erro: HttpErrorResponse | undefined;

    http.get('/api/pessoas').subscribe({ error: (e: HttpErrorResponse) => (erro = e) });
    api.expectOne('/api/identidade/renovacao').error(new ProgressEvent('error'));

    api.expectNone('/api/pessoas');
    expect(navegar).not.toHaveBeenCalled();
    expect(sessao.ativa()).toBe(true);
    expect(erro?.status).toBe(0);
  });
});
