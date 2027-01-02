import { Routes } from '@angular/router';
import { loginSemSessaoGuard } from './core/guards/login-sem-sessao-guard';
import { sessaoExigidaGuard } from './core/guards/sessao-exigida-guard';
import { Layout } from './core/layout/layout';

/**
 * O login fica aberto; as demais rotas ficam dentro do layout, com o guard da sessão, que roda
 * ao entrar nele (D6 da 7.6), inclusive a página "não encontrada", a última (D8 da 8.1). As
 * funcionalidades são carregadas sob demanda.
 */
export const routes: Routes = [
  {
    path: 'login',
    canActivate: [loginSemSessaoGuard],
    loadComponent: () => import('./features/login/login').then((m) => m.Login),
  },
  {
    path: '',
    component: Layout,
    canActivate: [sessaoExigidaGuard],
    children: [
      {
        path: '',
        pathMatch: 'full',
        loadComponent: () => import('./features/inicio/inicio').then((m) => m.Inicio),
      },
      {
        path: '**',
        loadComponent: () =>
          import('./features/nao-encontrada/nao-encontrada').then((m) => m.NaoEncontrada),
      },
    ],
  },
];
