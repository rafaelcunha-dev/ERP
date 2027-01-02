import { HttpErrorResponse } from '@angular/common/http';
import { inject } from '@angular/core';
import { CanActivateFn, Params, RedirectCommand, Router } from '@angular/router';
import { catchError, map, of } from 'rxjs';
import { MENSAGEM_FALHA_INESPERADA, lerRecusa } from '../http/recusa';
import { Sessao } from '../sessao/sessao';
import { INICIO, PARAMETRO_DE_RETORNO } from './endereco-de-retorno';

/**
 * Abre a rota só com sessão. Sem ela na memória, como numa página recarregada, tenta restaurar
 * pelo cookie; recusada a renovação, vai para o login com o endereço pedido no `retorno`. Com o
 * acesso impedido (403) ou o servidor indisponível, leva também a mensagem, no estado da
 * navegação, fora do endereço.
 */
export const sessaoExigidaGuard: CanActivateFn = (_rota, estado) => {
  const sessao = inject(Sessao);
  const router = inject(Router);

  if (sessao.ativa()) {
    return true;
  }

  const login = router.createUrlTree(['/login'], { queryParams: retornoPara(estado.url) });

  return sessao.renovar().pipe(
    map(() => true),
    catchError((erro: unknown) =>
      // A sessão encerrada (401) é o caso de quem nunca entrou ou já saiu: login, sem mensagem.
      of(
        sessaoEncerrada(erro)
          ? login
          : new RedirectCommand(login, { state: { mensagem: mensagemDe(erro) } }),
      ),
    ),
  );
};

function retornoPara(url: string): Params {
  return url === INICIO ? {} : { [PARAMETRO_DE_RETORNO]: url };
}

function sessaoEncerrada(erro: unknown): boolean {
  return erro instanceof HttpErrorResponse && erro.status === 401;
}

function mensagemDe(erro: unknown): string {
  return erro instanceof HttpErrorResponse ? lerRecusa(erro).mensagem : MENSAGEM_FALHA_INESPERADA;
}
