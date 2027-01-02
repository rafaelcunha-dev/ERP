import { HttpErrorResponse, HttpInterceptorFn, HttpRequest } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { Observable, catchError, of, switchMap, throwError } from 'rxjs';
import { parametrosDeRetorno } from '../guards/endereco-de-retorno';
import { Sessao } from '../sessao/sessao';
import { lerRecusa } from './recusa';

const PREFIXO_DA_API = '/api/';
const PREFIXO_DA_SESSAO = '/api/identidade/';
const ROTA_DO_LOGIN = '/login';

/**
 * Anexa o token de acesso só às chamadas da própria API, fora das rotas da sessão, que usam o
 * cookie; nunca anexa a empresa, que a API lê do token (ADR 0003). Renova antes quando o token
 * vence em menos de 30 segundos e, depois de um 401, renova e repete o pedido uma só vez. Com
 * a renovação recusada, vai para o login com a tela atual no `retorno` e a mensagem da API,
 * fora do endereço.
 */
export const autenticacaoInterceptor: HttpInterceptorFn = (pedido, proximo) => {
  if (!recebeToken(pedido.url)) {
    return proximo(pedido);
  }

  const sessao = inject(Sessao);
  const router = inject(Router);

  const enviar = () => proximo(comToken(pedido, sessao.tokenDeAcesso()));

  const renovar = (): Observable<void> =>
    sessao.renovar().pipe(
      catchError((erro: unknown) => {
        if (erro instanceof HttpErrorResponse && erro.status >= 400 && erro.status < 500) {
          irParaOLogin(router, lerRecusa(erro).mensagem);
        }
        return throwError(() => erro);
      }),
    );

  const antes = sessao.precisaRenovar() ? renovar() : of(undefined);

  return antes.pipe(
    switchMap(() =>
      enviar().pipe(
        // A repetição não tem tratamento próprio: um segundo 401 chega a quem chamou.
        catchError((erro: unknown) =>
          erro instanceof HttpErrorResponse && erro.status === 401
            ? renovar().pipe(switchMap(() => enviar()))
            : throwError(() => erro),
        ),
      ),
    ),
  );
};

/** Só os endereços da própria API, com a barra inicial; na dúvida, o token não vai. */
function recebeToken(url: string): boolean {
  return url.startsWith(PREFIXO_DA_API) && !url.startsWith(PREFIXO_DA_SESSAO);
}

function comToken<T>(pedido: HttpRequest<T>, token: string | undefined): HttpRequest<T> {
  return token === undefined
    ? pedido
    : pedido.clone({ setHeaders: { Authorization: `Bearer ${token}` } });
}

/**
 * Vai para o login com a tela atual no `retorno`, pela regra do guard da sessão. Já no login,
 * fica: outra navegação poria o próprio login no `retorno`.
 */
function irParaOLogin(router: Router, mensagem: string): void {
  const atual = router.url;
  if (caminhoDe(atual) === ROTA_DO_LOGIN) {
    return;
  }
  void router.navigate([ROTA_DO_LOGIN], {
    queryParams: parametrosDeRetorno(atual),
    state: { mensagem },
  });
}

/** O endereço sem os parâmetros e o fragmento: `/login?retorno=%2Fpessoas` vira `/login`. */
function caminhoDe(url: string): string {
  return url.split(/[?#]/, 1)[0];
}
