# Procedimento: verificação de documentos

> Como conferir um documento versionado antes de aplicá-lo, no fechamento de uma
> atividade ou sempre que o desenvolvedor pedir. O resultado é relatado conforme a
> variante (c) do Modelo de resposta do `CLAUDE.md`.

## 1. Quando usar

- Antes de propor a aplicação de uma mudança num documento versionado.
- No fechamento de uma atividade ou etapa.
- A qualquer momento, a pedido do desenvolvedor.

## 2. Formato

- Rodar o validador local de documentos (formatação, âncoras internas e links
  relativos), quando disponível.
- `git diff --check` sem avisos.
- Arquivo em UTF-8 e com fim de linha LF.
- Linhas com até cerca de 90 caracteres, como no restante do documento.

## 3. Identificadores e referências

- Critérios de aceitação, nos documentos que os possuem: contar o total, confirmar que
  não há duplicados nem lacunas na numeração e informar a contagem.
- Toda referência a RN (regra de negócio), RF (requisito funcional), RNF (requisito não
  funcional), INV (invariante), CA (critério de aceitação), QUESTÃO, PENDÊNCIA, DECISÃO
  ou ADR aponta para um item que existe.
- Nenhum rótulo provisório de trabalho: numeração interna de propostas, nomes de
  "partes" ou "blocos" de discussão, ou marca [Decisão] sem data.

## 4. Integridade em relação ao que foi aprovado

- Comparar o arquivo aplicado com a cópia aprovada. As únicas diferenças permitidas são
  as autorizadas, como a data de aplicação.
- Datas históricas de decisões, revisões e resoluções permanecem inalteradas.
- Listar as linhas removidas e confirmar que cada uma corresponde a uma mudança
  aprovada.

## 5. Privacidade

- Nenhum dado pessoal, credencial ou caminho local.
- Nenhum termo vetado pela política de documentação do projeto.

## 6. Relato

- Apresentar cada verificação com o resultado e a evidência (a saída relevante).
- Um falso positivo conhecido é identificado como tal, com o motivo.
- Uma divergência não autorizada interrompe a aplicação e é relatada ao desenvolvedor.
