import { DOCUMENT, Injectable, InjectionToken, inject } from '@angular/core';
import { Observable, defer, firstValueFrom, from } from 'rxjs';

/** Nome do bloqueio, o mesmo em todas as abas da origem (ADR 0009, seção 4). */
export const NOME_DO_BLOQUEIO_DE_RENOVACAO = 'erp-renovacao';

/** O gerenciador de bloqueios do navegador (`navigator.locks`), ou `undefined` quando ele não existe. */
export const GERENCIADOR_DE_BLOQUEIOS = new InjectionToken<LockManager | undefined>(
  'GERENCIADOR_DE_BLOQUEIOS',
  { providedIn: 'root', factory: () => inject(DOCUMENT).defaultView?.navigator.locks },
);

/**
 * Executa uma tarefa por vez entre todas as abas da origem, para que duas renovações não
 * apresentem o mesmo token de renovação e a rotação não pareça um reúso (RN-ID-12).
 */
@Injectable({ providedIn: 'root' })
export class BloqueioEntreAbas {
  private readonly gerenciador = inject(GERENCIADOR_DE_BLOQUEIOS);

  /**
   * Roda a tarefa com o bloqueio, que só é liberado quando ela termina, com sucesso ou com
   * erro; a tarefa deve emitir um valor. Sem o gerenciador, roda sem bloqueio: com várias
   * abas, o pior caso é a sessão encerrada pelo reúso (ADR 0009, gatilhos de revisão).
   */
  executar<T>(tarefa: () => Observable<T>): Observable<T> {
    const gerenciador = this.gerenciador;

    if (gerenciador === undefined) {
      return tarefa();
    }

    // O defer mantém o pedido do bloqueio para a inscrição, como uma chamada HTTP.
    return defer(() =>
      from(gerenciador.request(NOME_DO_BLOQUEIO_DE_RENOVACAO, () => firstValueFrom(tarefa()))),
    );
  }
}
