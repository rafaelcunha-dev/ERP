import { Component } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { RouterLink } from '@angular/router';

/**
 * Endereço que não corresponde a nenhuma rota, mostrado dentro do layout, para que um link
 * errado não passe despercebido (D8 da 8.1).
 */
@Component({
  imports: [MatButton, RouterLink],
  template: `<h1>Página não encontrada</h1>
    <p>O endereço aberto não existe no ERP.</p>
    <a matButton="filled" routerLink="/">Ir para o início</a>`,
})
export class NaoEncontrada {}
