import { HttpErrorResponse, provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { AcessoConcedido, IdentidadeClient } from './identidade-client';

const ACESSO: AcessoConcedido = {
  tokenDeAcesso: 'token-de-acesso',
  tokenDeAcessoExpiraEm: '2027-01-01T12:15:00+00:00',
  nomeDoUsuario: 'Ana Souza',
  razaoSocialDaEmpresa: 'Empresa Exemplo Ltda',
};

describe('IdentidadeClient', () => {
  let client: IdentidadeClient;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    client = TestBed.inject(IdentidadeClient);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  // D4 (7.5) — login com e-mail e senha, sem o cabeçalho próprio
  it('entra com POST /api/identidade/login e devolve o corpo como veio', () => {
    let recebido: AcessoConcedido | undefined;
    client.entrar('ana@empresa.com', 'senha-secreta').subscribe((acesso) => (recebido = acesso));

    const pedido = http.expectOne('/api/identidade/login');
    expect(pedido.request.method).toBe('POST');
    expect(pedido.request.body).toEqual({ email: 'ana@empresa.com', senha: 'senha-secreta' });
    expect(pedido.request.headers.has('X-ERP-Sessao')).toBe(false);
    pedido.flush(ACESSO);

    expect(recebido).toEqual(ACESSO);
  });

  // ADR 0009, seções 2 e 3 — renovação sem corpo, com o cabeçalho próprio
  it('renova com POST /api/identidade/renovacao, sem corpo e com X-ERP-Sessao: 1', () => {
    let recebido: AcessoConcedido | undefined;
    client.renovar().subscribe((acesso) => (recebido = acesso));

    const pedido = http.expectOne('/api/identidade/renovacao');
    expect(pedido.request.method).toBe('POST');
    expect(pedido.request.body).toBeNull();
    expect(pedido.request.headers.get('X-ERP-Sessao')).toBe('1');
    pedido.flush(ACESSO);

    expect(recebido).toEqual(ACESSO);
  });

  // ADR 0009, seções 2 e 3 — saída sem corpo, com o cabeçalho próprio
  it('sai com POST /api/identidade/saida, sem corpo e com X-ERP-Sessao: 1', () => {
    let concluida = false;
    client.sair().subscribe({ complete: () => (concluida = true) });

    const pedido = http.expectOne('/api/identidade/saida');
    expect(pedido.request.method).toBe('POST');
    expect(pedido.request.body).toBeNull();
    expect(pedido.request.headers.get('X-ERP-Sessao')).toBe('1');
    pedido.flush(null, { status: 204, statusText: 'No Content' });

    expect(concluida).toBe(true);
  });

  // D4 (7.5) — a recusa chega a quem chamou, com o corpo intacto
  it('repassa a recusa como HttpErrorResponse, com o ProblemDetails', () => {
    const problema = { title: 'Sessão encerrada. Entre novamente.', status: 401, erros: [] };
    let erro: HttpErrorResponse | undefined;
    client.renovar().subscribe({ error: (e: HttpErrorResponse) => (erro = e) });

    http
      .expectOne('/api/identidade/renovacao')
      .flush(problema, { status: 401, statusText: 'Unauthorized' });

    expect(erro?.status).toBe(401);
    expect(erro?.error).toEqual(problema);
  });
});
