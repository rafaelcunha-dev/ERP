import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { MatButton } from '@angular/material/button';
import { MatFormField, MatLabel } from '@angular/material/form-field';
import { MatInput } from '@angular/material/input';
import { ActivatedRoute, Router } from '@angular/router';
import { PARAMETRO_DE_RETORNO, enderecoDeRetorno } from '../../core/guards/endereco-de-retorno';
import { MENSAGEM_FALHA_INESPERADA, lerRecusa } from '../../core/http/recusa';
import { Sessao } from '../../core/sessao/sessao';

/**
 * Entrada no ERP. O frontend não aplica as regras da RF-ID-01: o que foi digitado vai para a API,
 * e a tela mostra o `title` da recusa. Aceito o login, volta ao endereço pedido, se for uma rota
 * interna (D2 da 7.6).
 */
@Component({
  imports: [MatButton, MatFormField, MatInput, MatLabel, ReactiveFormsModule],
  selector: 'app-login',
  styleUrl: './login.scss',
  templateUrl: './login.html',
})
export class Login {
  private readonly sessao = inject(Sessao);
  private readonly router = inject(Router);
  private readonly rota = inject(ActivatedRoute);

  protected readonly formulario = new FormGroup({
    email: new FormControl('', { nonNullable: true }),
    senha: new FormControl('', { nonNullable: true }),
  });
  protected readonly enviando = signal(false);
  protected readonly mensagem = signal(this.mensagemDaNavegacao());

  protected entrar(): void {
    const { email, senha } = this.formulario.getRawValue();
    this.enviando.set(true);
    this.mensagem.set(undefined);

    this.sessao.entrar(email, senha).subscribe({
      next: () => {
        const retorno = this.rota.snapshot.queryParamMap.get(PARAMETRO_DE_RETORNO);
        void this.router.navigateByUrl(enderecoDeRetorno(retorno));
      },
      error: (erro: unknown) => {
        this.enviando.set(false);
        this.mensagem.set(
          erro instanceof HttpErrorResponse ? lerRecusa(erro).mensagem : MENSAGEM_FALHA_INESPERADA,
        );
      },
    });
  }

  /**
   * A mensagem que o guard ou o interceptor mandaram, só da navegação que abriu a tela: recarregar
   * a página não a repete (D5 da 7.6). Só texto é aceito.
   */
  private mensagemDaNavegacao(): string | undefined {
    const mensagem: unknown = this.router.currentNavigation()?.extras.state?.['mensagem'];
    return typeof mensagem === 'string' ? mensagem : undefined;
  }
}
