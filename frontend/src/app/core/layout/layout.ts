import { Component, inject, signal } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { MatIcon } from '@angular/material/icon';
import { MatListItem, MatListItemIcon, MatListItemTitle, MatNavList } from '@angular/material/list';
import { MatSidenav, MatSidenavContainer, MatSidenavContent } from '@angular/material/sidenav';
import { MatToolbar } from '@angular/material/toolbar';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { Sessao } from '../sessao/sessao';

/**
 * A moldura das rotas protegidas: a barra com o usuário, a empresa e o Sair, o menu lateral e a
 * área de conteúdo, onde aparecem as páginas.
 */
@Component({
  imports: [
    MatButton,
    MatIcon,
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

  protected readonly nomeDoUsuario = this.sessao.nomeDoUsuario;
  protected readonly razaoSocialDaEmpresa = this.sessao.razaoSocialDaEmpresa;
  protected readonly saindo = signal(false);

  /**
   * Vai para o login só depois de a saída terminar: antes disso, a sessão ainda está na memória,
   * e o guard do login mandaria de volta ao início. A saída nunca termina em erro (RF-ID-03).
   */
  protected sair(): void {
    this.saindo.set(true);
    this.sessao.sair().subscribe(() => void this.router.navigate(['/login']));
  }
}
