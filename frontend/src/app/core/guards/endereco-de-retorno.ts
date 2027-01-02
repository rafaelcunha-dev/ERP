import { Params } from '@angular/router';

/** Parâmetro do endereço do login que guarda a rota pedida antes do login. */
export const PARAMETRO_DE_RETORNO = 'retorno';

/** Rota do início, destino de quem já tem sessão e de um retorno recusado. */
export const INICIO = '/';

/**
 * O endereço pedido, se for uma rota interna; qualquer outro valor leva ao início. Começar com
 * `/` não basta: o navegador lê `//exemplo.com` e `/\exemplo.com` como outro site.
 */
export function enderecoDeRetorno(valor: string | null | undefined): string {
  return ehRotaInterna(valor) ? valor : INICIO;
}

/**
 * Os parâmetros do login para voltar a `url` depois de entrar. Do início, nenhum: sem o
 * `retorno`, o login já leva ao início.
 */
export function parametrosDeRetorno(url: string): Params {
  return url === INICIO ? {} : { [PARAMETRO_DE_RETORNO]: url };
}

function ehRotaInterna(valor: string | null | undefined): valor is string {
  return (
    typeof valor === 'string' && valor.startsWith('/') && valor[1] !== '/' && valor[1] !== '\\'
  );
}
