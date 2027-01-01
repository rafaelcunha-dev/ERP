import { HttpErrorResponse } from '@angular/common/http';
import { MENSAGEM_FALHA_INESPERADA, MENSAGEM_SERVIDOR_INDISPONIVEL, lerRecusa } from './recusa';

function resposta(status: number, error: unknown): HttpErrorResponse {
  return new HttpErrorResponse({ status, error });
}

describe('lerRecusa', () => {
  // CA-E07-09 — a mensagem da recusa é o title do ProblemDetails
  it('lê a mensagem do title e os motivos na ordem, com e sem campo', () => {
    const recusa = lerRecusa(
      resposta(400, {
        title: 'O CPF é inválido.',
        status: 400,
        erros: [
          { codigo: 'Pessoa.CpfInvalido', mensagem: 'O CPF é inválido.', campo: 'cpf' },
          { codigo: 'Pessoa.NomeObrigatorio', mensagem: 'O nome é obrigatório.' },
        ],
      }),
    );

    expect(recusa).toEqual({
      status: 400,
      mensagem: 'O CPF é inválido.',
      motivos: [
        { codigo: 'Pessoa.CpfInvalido', mensagem: 'O CPF é inválido.', campo: 'cpf' },
        { codigo: 'Pessoa.NomeObrigatorio', mensagem: 'O nome é obrigatório.' },
      ],
    });
  });

  // D3 (7.5) — itens de erros fora do formato são ignorados
  it('ignora os motivos sem codigo ou mensagem em texto e o campo que não é texto', () => {
    const recusa = lerRecusa(
      resposta(401, {
        title: 'Sessão encerrada. Entre novamente.',
        erros: [
          null,
          'texto solto',
          { codigo: 1, mensagem: 'código numérico' },
          { codigo: 'Sessao.Encerrada', mensagem: 'Sessão encerrada. Entre novamente.', campo: 7 },
        ],
      }),
    );

    expect(recusa.motivos).toEqual([
      { codigo: 'Sessao.Encerrada', mensagem: 'Sessão encerrada. Entre novamente.' },
    ]);
  });

  // D3 (7.5) — sem ProblemDetails, 0, 502, 503 e 504 indicam o servidor indisponível
  it.each([0, 502, 503, 504])('usa a mensagem de servidor indisponível no código %i', (status) => {
    expect(lerRecusa(resposta(status, null))).toEqual({
      status,
      mensagem: MENSAGEM_SERVIDOR_INDISPONIVEL,
      motivos: [],
    });
  });

  // D3 (7.5) — sem ProblemDetails, os demais códigos dão a mensagem de falha inesperada
  it.each([
    [401, null],
    [500, 'Internal Server Error'],
    [400, { title: '   ' }],
  ])('usa a mensagem de falha inesperada no código %i sem title', (status, error) => {
    expect(lerRecusa(resposta(status, error))).toEqual({
      status,
      mensagem: MENSAGEM_FALHA_INESPERADA,
      motivos: [],
    });
  });
});
