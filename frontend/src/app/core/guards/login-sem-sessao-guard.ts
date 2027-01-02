import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { Sessao } from '../sessao/sessao';
import { INICIO } from './endereco-de-retorno';

/**
 * Manda para o início quem já tem sessão na memória. Não tenta renovar pelo cookie: o caminho
 * normal passa pelo guard da sessão, que já restaura, e o interceptor chega ao login justamente
 * depois de o cookie ser recusado.
 */
export const loginSemSessaoGuard: CanActivateFn = () => {
  const router = inject(Router);
  return inject(Sessao).ativa() ? router.parseUrl(INICIO) : true;
};
