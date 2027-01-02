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
import { MENSAGEM_SERVIDOR_INDISPONIVEL } from '../../core/http/recusa';
import { AcessoConcedido } from '../../core/sessao/identidade-client';
import { Login } from './login';

@Component({ template: '' })
class PaginaDeTesteComponent {}

const LOGIN = '/api/identidade/login';

const ACESSO: AcessoConcedido = {
  tokenDeAcesso: 'token-1',
  tokenDeAcessoExpiraEm: '2999-01-01T00:00:00Z',
  nomeDoUsuario: 'Ana Souza',
  razaoSocialDaEmpresa: 'Empresa Exemplo Ltda',
};

function problema(status: number, title: string) {
  return { body: { title, status, erros: [] }, opcoes: { status, statusText: 'Erro' } };
}

describe('Login', () => {
  let api: HttpTestingController;
  let router: Router;
  let harness: RouterTestingHarness;

  beforeEach(async () => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([
          { path: 'login', component: Login },
          { path: '', component: PaginaDeTesteComponent },
          { path: 'pessoas', component: PaginaDeTesteComponent },
        ]),
      ],
    });
    api = TestBed.inject(HttpTestingController);
    router = TestBed.inject(Router);
    harness = await RouterTestingHarness.create();
  });

  afterEach(() => {
    api.verify();
  });

  function tela(): HTMLElement {
    return harness.routeNativeElement as HTMLElement;
  }

  function botaoEntrar(): HTMLButtonElement {
    return tela().querySelector('button[type="submit"]') as HTMLButtonElement;
  }

  function mensagem(): string | undefined {
    return tela().querySelector('.recusa')?.textContent?.trim();
  }

  function digitar(seletor: string, valor: string): void {
    const campo = tela().querySelector(seletor) as HTMLInputElement;
    campo.value = valor;
    campo.dispatchEvent(new Event('input'));
  }

  /** Preenche, envia e devolve o pedido do login, com o Entrar já conferido como desabilitado. */
  async function enviar(email: string, senha: string): Promise<TestRequest> {
    digitar('input[formControlName="email"]', email);
    digitar('input[formControlName="senha"]', senha);
    botaoEntrar().click();
    await harness.fixture.whenStable();
    expect(botaoEntrar().disabled).toBe(true);
    return api.expectOne(LOGIN);
  }

  async function recusar(pedido: TestRequest, status: number, title: string): Promise<void> {
    const { body, opcoes } = problema(status, title);
    pedido.flush(body, opcoes);
    await harness.fixture.whenStable();
  }

  // CA-E07-12 e CA-E07-11 — envio, botão desabilitado e volta ao endereço pedido
  it('envia o e-mail e a senha e, aceito, volta ao endereço pedido', async () => {
    await harness.navigateByUrl('/login?retorno=%2Fpessoas%3Fpagina%3D2');

    const pedido = await enviar('ana@empresa.com', 'cavalo bateria grampo');
    expect(pedido.request.body).toEqual({
      email: 'ana@empresa.com',
      senha: 'cavalo bateria grampo',
    });
    pedido.flush(ACESSO);
    await harness.fixture.whenStable();

    expect(router.url).toBe('/pessoas?pagina=2');
  });

  // CA-E07-11 — endereço que não é rota interna, ou ausente, leva ao início
  it('vai para o início quando o retorno é de outro site ou não existe', async () => {
    for (const url of ['/login?retorno=%2F%2Fexemplo.com', '/login']) {
      await harness.navigateByUrl(url);

      (await enviar('ana@empresa.com', 'cavalo bateria grampo')).flush(ACESSO);
      await harness.fixture.whenStable();

      expect(router.url).toBe('/');
    }
  });

  // CA-E07-12 — a recusa mostra o title da API, e o Entrar volta a ficar habilitado
  it('mostra o title da recusa e habilita o Entrar de novo', async () => {
    await harness.navigateByUrl('/login');

    await recusar(await enviar('ana@empresa.com', 'errada'), 401, 'E-mail ou senha inválidos.');

    expect(mensagem()).toBe('E-mail ou senha inválidos.');
    expect(botaoEntrar().disabled).toBe(false);
    expect(router.url).toBe('/login');
  });

  // CA-E07-12 — inclusive no 429
  it('mostra o title da recusa por excesso de tentativas', async () => {
    await harness.navigateByUrl('/login');
    const titulo = 'Muitas tentativas. Aguarde um minuto e tente novamente.';

    await recusar(await enviar('ana@empresa.com', 'errada'), 429, titulo);

    expect(mensagem()).toBe(titulo);
  });

  // CA-E07-12 — a API fora do ar tem a mensagem própria
  it('mostra a mensagem de servidor indisponível quando a API não responde', async () => {
    await harness.navigateByUrl('/login');

    (await enviar('ana@empresa.com', 'senha')).error(new ProgressEvent('error'), {
      status: 0,
      statusText: 'Unknown Error',
    });
    await harness.fixture.whenStable();

    expect(mensagem()).toBe(MENSAGEM_SERVIDOR_INDISPONIVEL);
  });

  // CA-E07-12 — o frontend não aplica as regras da RF-ID-01
  it('envia o e-mail vazio e mostra a recusa da API', async () => {
    await harness.navigateByUrl('/login');

    const pedido = await enviar('', '');
    expect(pedido.request.body).toEqual({ email: '', senha: '' });
    await recusar(pedido, 400, 'O e-mail é obrigatório.');

    expect(mensagem()).toBe('O e-mail é obrigatório.');
  });

  // CA-E07-09 — a mensagem da renovação recusada chega pelo estado da navegação
  it('mostra a mensagem recebida no estado da navegação, só quando é texto', async () => {
    await harness.navigateByUrl('/');

    await router.navigateByUrl('/login', {
      state: { mensagem: 'Sessão encerrada. Entre novamente.' },
    });
    await harness.fixture.whenStable();
    expect(mensagem()).toBe('Sessão encerrada. Entre novamente.');

    await router.navigateByUrl('/');
    await router.navigateByUrl('/login', { state: { mensagem: { texto: 'falso' } } });
    await harness.fixture.whenStable();
    expect(mensagem()).toBeUndefined();
  });
});
