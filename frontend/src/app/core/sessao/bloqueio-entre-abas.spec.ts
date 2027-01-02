import { TestBed } from '@angular/core/testing';
import { Observable, Subject, of, throwError } from 'rxjs';
import { BloqueioEntreAbas, GERENCIADOR_DE_BLOQUEIOS } from './bloqueio-entre-abas';

/** Imita o `navigator.locks`: uma fila por nome, uma tarefa de cada vez. */
class GerenciadorFalso {
  readonly nomesPedidos: string[] = [];
  private readonly filas = new Map<string, Promise<unknown>>();

  request<T>(nome: string, tarefa: () => Promise<T>): Promise<T> {
    this.nomesPedidos.push(nome);
    const anterior = this.filas.get(nome) ?? Promise.resolve();
    const atual = anterior.then(() => tarefa());
    this.filas.set(
      nome,
      atual.catch(() => undefined),
    );
    return atual;
  }
}

/** Deixa rodar as promessas pendentes. */
function esperar(): Promise<void> {
  return new Promise((resolver) => setTimeout(resolver));
}

describe('BloqueioEntreAbas', () => {
  let gerenciador: GerenciadorFalso;

  function configurar(valor: GerenciadorFalso | undefined): void {
    TestBed.configureTestingModule({
      providers: [{ provide: GERENCIADOR_DE_BLOQUEIOS, useValue: valor }],
    });
  }

  /** Uma instância nova do serviço, como a de outra aba. */
  function novaAba(): BloqueioEntreAbas {
    return TestBed.runInInjectionContext(() => new BloqueioEntreAbas());
  }

  beforeEach(() => {
    gerenciador = new GerenciadorFalso();
  });

  // CA-E07-10 — Renovações de abas diferentes, uma de cada vez
  it('só começa a tarefa da segunda aba depois de a primeira terminar', async () => {
    configurar(gerenciador);
    const primeira = new Subject<string>();
    let segundaComecou = false;
    const recebidos: string[] = [];

    novaAba()
      .executar(() => primeira)
      .subscribe((valor) => recebidos.push(valor));
    novaAba()
      .executar(() => {
        segundaComecou = true;
        return of('segunda');
      })
      .subscribe((valor) => recebidos.push(valor));

    await esperar();
    expect(segundaComecou).toBe(false);

    primeira.next('primeira');
    primeira.complete();
    await esperar();

    expect(segundaComecou).toBe(true);
    expect(recebidos).toEqual(['primeira', 'segunda']);
  });

  // ADR 0009, seção 4 — o mesmo nome de bloqueio em todas as abas
  it('pede o bloqueio com o nome erp-renovacao', async () => {
    configurar(gerenciador);

    novaAba()
      .executar(() => of(1))
      .subscribe();
    await esperar();

    expect(gerenciador.nomesPedidos).toEqual(['erp-renovacao']);
  });

  // D5 (7.5) — o erro chega a quem chamou, e o bloqueio é liberado
  it('repassa o erro da tarefa e libera o bloqueio para a seguinte', async () => {
    configurar(gerenciador);
    const falha = new Error('renovação recusada');
    let erroRecebido: unknown;
    let seguinteRodou = false;

    novaAba()
      .executar((): Observable<number> => throwError(() => falha))
      .subscribe({ error: (erro: unknown) => (erroRecebido = erro) });
    novaAba()
      .executar(() => {
        seguinteRodou = true;
        return of(2);
      })
      .subscribe();
    await esperar();

    expect(erroRecebido).toBe(falha);
    expect(seguinteRodou).toBe(true);
  });

  // D5 (7.5) — sem navigator.locks, a tarefa roda sem bloqueio
  it('roda a tarefa direto quando o navegador não tem o gerenciador', () => {
    configurar(undefined);
    let recebido: number | undefined;

    novaAba()
      .executar(() => of(3))
      .subscribe((valor) => (recebido = valor));

    expect(recebido).toBe(3);
  });
});
