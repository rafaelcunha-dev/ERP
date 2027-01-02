import { INICIO, enderecoDeRetorno } from './endereco-de-retorno';

describe('enderecoDeRetorno', () => {
  // CA-E07-11 — volta ao endereço pedido quando é uma rota interna
  it('aceita uma rota interna, com os parâmetros', () => {
    expect(enderecoDeRetorno('/pessoas?pagina=2')).toBe('/pessoas?pagina=2');
    expect(enderecoDeRetorno('/')).toBe('/');
  });

  // CA-E07-11 — endereço que não é rota interna leva ao início
  it('leva ao início o endereço de outro site, relativo ou ausente', () => {
    for (const valor of [
      '//exemplo.com',
      '/\\exemplo.com',
      'https://exemplo.com',
      'pessoas',
      '',
      null,
      undefined,
    ]) {
      expect(enderecoDeRetorno(valor)).toBe(INICIO);
    }
  });
});
