import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { Sessao } from '../sessao/sessao';
import { loginSemSessaoGuard } from './login-sem-sessao-guard';

@Component({ template: '' })
class PaginaDeTesteComponent {}

describe('loginSemSessaoGuard', () => {
  let api: HttpTestingController;
  let router: Router;

  beforeEach(async () => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([
          { path: '', component: PaginaDeTesteComponent },
          { path: 'login', component: PaginaDeTesteComponent, canActivate: [loginSemSessaoGuard] },
        ]),
      ],
    });
    api = TestBed.inject(HttpTestingController);
    router = TestBed.inject(Router);
    await RouterTestingHarness.create();
  });

  afterEach(() => {
    api.verify();
  });

  // CA-E07-11 — quem abre /login com sessão vai para o início
  it('manda para o início quem já tem sessão na memória', async () => {
    TestBed.inject(Sessao).entrar('ana@empresa.com', 'senha-secreta').subscribe();
    api.expectOne('/api/identidade/login').flush({
      tokenDeAcesso: 'token-1',
      tokenDeAcessoExpiraEm: '2999-01-01T00:00:00Z',
      nomeDoUsuario: 'Ana Souza',
      razaoSocialDaEmpresa: 'Empresa Exemplo Ltda',
    });

    await router.navigateByUrl('/login');

    expect(router.url).toBe('/');
  });

  // CA-E07-11 — sem sessão, o login abre sem chamar a API
  it('abre o login sem sessão, sem renovar pelo cookie', async () => {
    await router.navigateByUrl('/login');

    expect(router.url).toBe('/login');
  });
});
