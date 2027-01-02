import { HttpErrorResponse } from '@angular/common/http';

/** Um motivo da recusa, como a API o informa na extensão `erros` (ADR 0006, seção 1). */
export interface MotivoDaRecusa {
  readonly codigo: string;
  readonly mensagem: string;
  readonly campo?: string;
}

/** A recusa lida de uma resposta da API, pronta para a tela. */
export interface Recusa {
  readonly status: number;
  readonly mensagem: string;
  readonly motivos: readonly MotivoDaRecusa[];
}

export const MENSAGEM_SERVIDOR_INDISPONIVEL =
  'Não foi possível conectar ao servidor. Tente novamente em instantes.';

export const MENSAGEM_FALHA_INESPERADA = 'Não foi possível concluir a operação. Tente novamente.';

/** Códigos que, sem o `ProblemDetails`, indicam a API fora do alcance (0 é a conexão recusada). */
const CODIGOS_DE_INDISPONIBILIDADE: readonly number[] = [0, 502, 503, 504];

/**
 * Lê a recusa de uma chamada à API. O formato do corpo decide, não o `Content-Type`: com o
 * `title` do `ProblemDetails`, a mensagem e os motivos vêm da API; sem ele, a mensagem é a de
 * servidor indisponível ou a de falha inesperada.
 */
export function lerRecusa(resposta: HttpErrorResponse): Recusa {
  const corpo = comoObjeto(resposta.error);
  const titulo = corpo?.['title'];

  if (typeof titulo === 'string' && titulo.trim() !== '') {
    return { status: resposta.status, mensagem: titulo, motivos: lerMotivos(corpo?.['erros']) };
  }

  const mensagem = CODIGOS_DE_INDISPONIBILIDADE.includes(resposta.status)
    ? MENSAGEM_SERVIDOR_INDISPONIVEL
    : MENSAGEM_FALHA_INESPERADA;

  return { status: resposta.status, mensagem, motivos: [] };
}

function lerMotivos(erros: unknown): MotivoDaRecusa[] {
  if (!Array.isArray(erros)) {
    return [];
  }

  const motivos: MotivoDaRecusa[] = [];

  for (const item of erros) {
    const erro = comoObjeto(item);
    const codigo = erro?.['codigo'];
    const mensagem = erro?.['mensagem'];

    if (typeof codigo !== 'string' || typeof mensagem !== 'string') {
      continue;
    }

    const campo = erro?.['campo'];
    motivos.push(typeof campo === 'string' ? { codigo, mensagem, campo } : { codigo, mensagem });
  }

  return motivos;
}

function comoObjeto(valor: unknown): Record<string, unknown> | undefined {
  return typeof valor === 'object' && valor !== null
    ? (valor as Record<string, unknown>)
    : undefined;
}
