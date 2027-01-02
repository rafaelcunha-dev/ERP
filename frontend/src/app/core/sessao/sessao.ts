import { HttpErrorResponse } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Observable, catchError, finalize, map, of, shareReplay, throwError } from 'rxjs';
import { BloqueioEntreAbas } from './bloqueio-entre-abas';
import { AcessoConcedido, IdentidadeClient } from './identidade-client';

/** Antecedência para renovar antes do vencimento do token de acesso (D13 da 7.1). */
export const ANTECEDENCIA_DA_RENOVACAO_MS = 30_000;

interface EstadoDaSessao {
  readonly tokenDeAcesso: string;
  readonly tokenExpiraEm: Date;
  readonly nomeDoUsuario: string;
  readonly razaoSocialDaEmpresa: string;
}

/**
 * A sessão do usuário, só na memória: nada vai para o `sessionStorage`, o `localStorage` ou
 * cookie (ADR 0009, seção 1). Ao recarregar a página, ela é restaurada por uma renovação pelo
 * cookie `HttpOnly`, que o JavaScript não lê.
 */
@Injectable({ providedIn: 'root' })
export class Sessao {
  private readonly identidade = inject(IdentidadeClient);
  private readonly bloqueio = inject(BloqueioEntreAbas);
  private readonly estado = signal<EstadoDaSessao | null>(null);
  private renovacaoEmAndamento: Observable<void> | null = null;

  readonly ativa = computed(() => this.estado() !== null);
  readonly nomeDoUsuario = computed(() => this.estado()?.nomeDoUsuario);
  readonly razaoSocialDaEmpresa = computed(() => this.estado()?.razaoSocialDaEmpresa);

  tokenDeAcesso(): string | undefined {
    return this.estado()?.tokenDeAcesso;
  }

  /** Sem sessão, ou com o token de acesso vencido ou vencendo em menos de 30 segundos. */
  precisaRenovar(): boolean {
    const estado = this.estado();
    return (
      estado === null || estado.tokenExpiraEm.getTime() - Date.now() < ANTECEDENCIA_DA_RENOVACAO_MS
    );
  }

  /** Aceito, grava a sessão; recusado, o erro chega a quem chamou, e nada muda. */
  entrar(email: string, senha: string): Observable<void> {
    return this.identidade.entrar(email, senha).pipe(map((acesso) => this.aplicar(acesso)));
  }

  /**
   * Renova pelo cookie, uma aba por vez (ADR 0009, seção 4). Na mesma aba, as chamadas que
   * pedem juntas recebem a mesma renovação. A recusa da API (4xx) limpa a sessão; com o
   * servidor indisponível (0 ou 5xx), a sessão fica, e o erro é repassado.
   */
  renovar(): Observable<void> {
    this.renovacaoEmAndamento ??= this.bloqueio
      .executar(() => this.identidade.renovar())
      .pipe(
        map((acesso) => this.aplicar(acesso)),
        catchError((erro: unknown) => {
          if (erro instanceof HttpErrorResponse && erro.status >= 400 && erro.status < 500) {
            this.estado.set(null);
          }
          return throwError(() => erro);
        }),
        finalize(() => (this.renovacaoEmAndamento = null)),
        shareReplay({ bufferSize: 1, refCount: true }),
      );

    return this.renovacaoEmAndamento;
  }

  /**
   * Encerra na API e limpa a memória mesmo se a chamada falhar; nunca termina em erro (RF-ID-03).
   * Pede o mesmo bloqueio da renovação: com uma em andamento, a saída espera ela terminar e usa
   * o cookie novo, e a resposta da renovação não grava a sessão de novo depois da saída.
   */
  sair(): Observable<void> {
    return this.bloqueio
      .executar(() => this.identidade.sair())
      .pipe(
        catchError(() => of(undefined)),
        map(() => this.estado.set(null)),
      );
  }

  private aplicar(acesso: AcessoConcedido): void {
    this.estado.set({
      tokenDeAcesso: acesso.tokenDeAcesso,
      tokenExpiraEm: new Date(acesso.tokenDeAcessoExpiraEm),
      nomeDoUsuario: acesso.nomeDoUsuario,
      razaoSocialDaEmpresa: acesso.razaoSocialDaEmpresa,
    });
  }
}
