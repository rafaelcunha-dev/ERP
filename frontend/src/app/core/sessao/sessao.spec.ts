import { HttpErrorResponse, provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Observable, Subscription, finalize } from 'rxjs';
import { BloqueioEntreAbas } from './bloqueio-entre-abas';
import { AcessoConcedido } from './identidade-client';
import { Sessao } from './sessao';

const AGORA = new Date('2027-01-01T12:00:00Z');

function acesso(token: string, segundosAteVencer: number): AcessoConcedido {
  return {
    tokenDeAcesso: token,
    tokenDeAcessoExpiraEm: new Date(AGORA.getTime() + segundosAteVencer * 1000).toISOString(),
    nomeDoUsuario: 'Ana Souza',
    razaoSocialDaEmpresa: 'Empresa Exemplo Ltda',
  };
}

const PROBLEMA_401 = { title: 'Sessão encerrada. Entre novamente.', status: 401, erros: [] };

/** Imita o bloqueio entre abas: uma tarefa de cada vez, na ordem dos pedidos; conta as execuções. */
class BloqueioFalso {
  execucoes = 0;
  private ocupado = false;
  private readonly fila: (() => void)[] = [];

  executar<T>(tarefa: () => Observable<T>): Observable<T> {
    return new Observable<T>((assinante) => {
      let inscricao: Subscription | undefined;
      const rodar = () => {
        this.ocupado = true;
        this.execucoes++;
        inscricao = tarefa()
          .pipe(finalize(() => this.liberar()))
          .subscribe(assinante);
      };

      if (this.ocupado) {
        this.fila.push(rodar);
      } else {
        rodar();
      }

      return () => inscricao?.unsubscribe();
    });
  }

  private liberar(): void {
    this.ocupado = false;
    this.fila.shift()?.();
  }
}

describe('Sessao', () => {
  let sessao: Sessao;
  let http: HttpTestingController;
  let bloqueio: BloqueioFalso;

  beforeEach(() => {
    vi.useFakeTimers({ toFake: ['Date'] });
    vi.setSystemTime(AGORA);
    sessionStorage.clear();
    localStorage.clear();
    bloqueio = new BloqueioFalso();
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: BloqueioEntreAbas, useValue: bloqueio },
      ],
    });
    sessao = TestBed.inject(Sessao);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.verify();
    vi.useRealTimers();
    vi.restoreAllMocks();
  });

  function entrarCom(resposta: AcessoConcedido, dataDoServidor?: string): void {
    sessao.entrar('ana@empresa.com', 'senha-secreta').subscribe();
    http
      .expectOne('/api/identidade/login')
      .flush(resposta, { headers: dataDoServidor === undefined ? {} : { Date: dataDoServidor } });
  }

  // ADR 0009, seção 1 — o token de acesso fica só na memória
  it('grava o usuário, a empresa e o token só na memória ao entrar', () => {
    entrarCom(acesso('token-1', 900));

    expect(sessao.ativa()).toBe(true);
    expect(sessao.nomeDoUsuario()).toBe('Ana Souza');
    expect(sessao.razaoSocialDaEmpresa()).toBe('Empresa Exemplo Ltda');
    expect(sessao.tokenDeAcesso()).toBe('token-1');
    expect(sessionStorage.length).toBe(0);
    expect(localStorage.length).toBe(0);
    expect(document.cookie).toBe('');
  });

  // D6 (7.5) — o login recusado chega a quem chamou, sem mudar a sessão
  it('repassa a recusa do login e continua sem sessão', () => {
    let erro: HttpErrorResponse | undefined;
    sessao
      .entrar('ana@empresa.com', 'errada')
      .subscribe({ error: (e: HttpErrorResponse) => (erro = e) });
    http
      .expectOne('/api/identidade/login')
      .flush(PROBLEMA_401, { status: 401, statusText: 'Unauthorized' });

    expect(erro?.status).toBe(401);
    expect(sessao.ativa()).toBe(false);
  });

  // CA-E07-08 — renovar quando o token vence em menos de 30 segundos
  it('precisa renovar sem sessão e com o token vencendo em menos de 30 segundos', () => {
    expect(sessao.precisaRenovar()).toBe(true);

    entrarCom(acesso('token-1', 31));
    expect(sessao.precisaRenovar()).toBe(false);

    entrarCom(acesso('token-2', 29));
    expect(sessao.precisaRenovar()).toBe(true);
  });

  // CA-E08-02 — relógio da máquina adiantado: o prazo vem do Date da resposta
  it('conta o prazo pelo Date da resposta, com o relógio da máquina adiantado', () => {
    const agora = vi.spyOn(performance, 'now').mockReturnValue(1_000);
    vi.setSystemTime(AGORA.getTime() + 20 * 60_000);

    entrarCom(acesso('token-1', 900), AGORA.toUTCString());
    expect(sessao.precisaRenovar()).toBe(false);

    agora.mockReturnValue(1_000 + (900 - 31) * 1_000);
    expect(sessao.precisaRenovar()).toBe(false);

    agora.mockReturnValue(1_000 + (900 - 29) * 1_000);
    expect(sessao.precisaRenovar()).toBe(true);
  });

  // CA-E08-02 — sem o Date, ou com ele ilegível, vale o relógio da máquina
  it('conta o prazo pelo relógio da máquina sem o Date ou com ele ilegível', () => {
    vi.setSystemTime(AGORA.getTime() + 20 * 60_000);

    for (const dataDoServidor of [undefined, 'ilegivel']) {
      entrarCom(acesso('token-1', 900), dataDoServidor);
      expect(sessao.precisaRenovar()).toBe(true);
    }
  });

  // CA-E07-10 e D6 (7.5) — a renovação passa pelo bloqueio entre abas e troca o token
  it('renova pelo bloqueio entre abas e troca o token', () => {
    entrarCom(acesso('token-1', 10));

    sessao.renovar().subscribe();
    http.expectOne('/api/identidade/renovacao').flush(acesso('token-2', 900));

    expect(bloqueio.execucoes).toBe(1);
    expect(sessao.tokenDeAcesso()).toBe('token-2');
  });

  // D6 (7.5) — na mesma aba, as renovações pedidas juntas são uma só
  it('faz uma só renovação quando duas são pedidas ao mesmo tempo', () => {
    entrarCom(acesso('token-1', 10));
    let concluidas = 0;

    sessao.renovar().subscribe({ complete: () => concluidas++ });
    sessao.renovar().subscribe({ complete: () => concluidas++ });
    http.expectOne('/api/identidade/renovacao').flush(acesso('token-2', 900));

    expect(concluidas).toBe(2);
    expect(bloqueio.execucoes).toBe(1);
  });

  // CA-E07-09 — a renovação recusada limpa a sessão da memória
  it('limpa a sessão e repassa o erro quando a API recusa a renovação', () => {
    entrarCom(acesso('token-1', 10));
    let erro: HttpErrorResponse | undefined;

    sessao.renovar().subscribe({ error: (e: HttpErrorResponse) => (erro = e) });
    http
      .expectOne('/api/identidade/renovacao')
      .flush(PROBLEMA_401, { status: 401, statusText: 'Unauthorized' });

    expect(erro?.status).toBe(401);
    expect(sessao.ativa()).toBe(false);
    expect(sessao.tokenDeAcesso()).toBeUndefined();
  });

  // D6 (7.5) — com o servidor indisponível, a sessão fica
  it('mantém a sessão e repassa o erro quando o servidor está indisponível', () => {
    entrarCom(acesso('token-1', 10));
    let erro: HttpErrorResponse | undefined;

    sessao.renovar().subscribe({ error: (e: HttpErrorResponse) => (erro = e) });
    http.expectOne('/api/identidade/renovacao').error(new ProgressEvent('error'));

    expect(erro?.status).toBe(0);
    expect(sessao.ativa()).toBe(true);
    expect(sessao.tokenDeAcesso()).toBe('token-1');
  });

  // RF-ID-03 — sair limpa a memória, mesmo se a chamada falhar
  it('sai pela API e limpa a sessão, também quando a chamada falha', () => {
    entrarCom(acesso('token-1', 900));
    let concluida = false;
    sessao.sair().subscribe({ complete: () => (concluida = true) });
    http.expectOne('/api/identidade/saida').flush(null, { status: 204, statusText: 'No Content' });
    expect(sessao.ativa()).toBe(false);
    expect(concluida).toBe(true);

    entrarCom(acesso('token-2', 900));
    let falhou = false;
    sessao.sair().subscribe({ error: () => (falhou = true) });
    http.expectOne('/api/identidade/saida').error(new ProgressEvent('error'));
    expect(sessao.ativa()).toBe(false);
    expect(falhou).toBe(false);
  });

  // CA-E07-13 — a saída espera a renovação em andamento, e a sessão não volta
  it('sai só depois da renovação em andamento e não volta a ter sessão', () => {
    entrarCom(acesso('token-1', 10));
    sessao.renovar().subscribe();
    const renovacao = http.expectOne('/api/identidade/renovacao');
    let concluida = false;

    sessao.sair().subscribe({ complete: () => (concluida = true) });
    http.expectNone('/api/identidade/saida');

    renovacao.flush(acesso('token-2', 900));
    http.expectOne('/api/identidade/saida').flush(null, { status: 204, statusText: 'No Content' });

    expect(sessao.ativa()).toBe(false);
    expect(concluida).toBe(true);
    expect(bloqueio.execucoes).toBe(2);
  });
});
