import { BreakpointObserver } from '@angular/cdk/layout';
import { Component, inject, signal, viewChild } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { MatButton, MatIconButton } from '@angular/material/button';
import { MatIcon } from '@angular/material/icon';
import { MatListItem, MatListItemIcon, MatListItemTitle, MatNavList } from '@angular/material/list';
import { MatSidenav, MatSidenavContainer, MatSidenavContent } from '@angular/material/sidenav';
import { MatToolbar } from '@angular/material/toolbar';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { map } from 'rxjs';
import { Sessao } from '../sessao/sessao';

/** Abaixo de 960 px, o menu fica recolhido e a razão social some (D8 da 8.1). */
const TELA_ESTREITA = '(max-width: 959.98px)';

/**
 * A moldura das rotas protegidas: a barra com o usuário, a empresa e o Sair, o menu lateral e a
 * área de conteúdo, onde aparecem as páginas. Na tela estreita, o menu fica recolhido, aberto
 * pelo botão da barra, e a empresa não aparece.
 */
@Component({
  imports: [
    MatButton,
    MatIcon,
    MatIconButton,
    MatListItem,
    MatListItemIcon,
    MatListItemTitle,
    MatNavList,
    MatSidenav,
    MatSidenavContainer,
    MatSidenavContent,
    MatToolbar,
    RouterLink,
    RouterLinkActive,
    RouterOutlet,
  ],
  selector: 'app-layout',
  styleUrl: './layout.scss',
  templateUrl: './layout.html',
})
export class Layout {
  private readonly sessao = inject(Sessao);
  private readonly router = inject(Router);
  private readonly menu = viewChild.required(MatSidenav);

  protected readonly nomeDoUsuario = this.sessao.nomeDoUsuario;
  protected readonly razaoSocialDaEmpresa = this.sessao.razaoSocialDaEmpresa;
  protected readonly saindo = signal(false);

  /** O `BreakpointObserver` emite o estado atual na hora, e a primeira tela já sai certa. */
  protected readonly estreito = toSignal(
    inject(BreakpointObserver)
      .observe(TELA_ESTREITA)
      .pipe(map((estado) => estado.matches)),
    { requireSync: true },
  );

  /** Na tela estreita, o menu fica por cima do conteúdo e fecha quando um item é escolhido. */
  protected fecharMenuNaTelaEstreita(): void {
    if (this.estreito()) {
      void this.menu().close();
    }
  }

  /**
   * Vai para o login só depois de a saída terminar: antes disso, a sessão ainda está na memória,
   * e o guard do login mandaria de volta ao início. A saída nunca termina em erro (RF-ID-03).
   */
  protected sair(): void {
    this.saindo.set(true);
    this.sessao.sair().subscribe(() => void this.router.navigate(['/login']));
  }
}
