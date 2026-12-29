# ADR 0006: Formato das recusas da API

- **Status:** Aceita
- **Data:** 2026-12-29

## Contexto

As operações do domínio e da Application devolvem um `Result` com a lista de `Error` da
recusa ([ADR 0002](0002-monolito-modular.md), seção 6). A Api precisa transformar essa
lista numa resposta HTTP que o frontend (Etapa 08) e os módulos futuros entendam da mesma
forma.

A Identidade (Etapa 05) já responde em `ProblemDetails`, com o `title` igual à primeira
mensagem e a extensão `erros` com o `codigo` e a `mensagem` de cada motivo. O código HTTP
vem de uma lista de erros mantida na própria Api.

O Cadastro de Pessoas traz três exigências novas:

- uma recusa reúne todos os motivos apurados na operação, um por campo, inclusive os que
  dependem do banco, como a unicidade (RN-24, "Várias recusas", dos
  [requisitos](../requisitos/cadastro-pessoas.md));
- o formulário precisa saber em que campo mostrar cada motivo, inclusive dentro das listas
  de endereços e contatos;
- há recusas de regra, pessoa não encontrada e conflito de edição (RNF-03), com códigos
  HTTP diferentes, em dezenas de erros do domínio.

Além disso, as falhas de leitura do JSON (valor de tipo errado, JSON malformado) chegam
hoje no `ValidationProblemDetails` do ASP.NET Core, num formato diferente.

## Decisão

### 1. Formato da resposta

Toda recusa com corpo é um `ProblemDetails` (RFC 9457), com o tipo de conteúdo
`application/problem+json`:

- `status`: o código HTTP;
- `title`: a mensagem do primeiro erro;
- extensão `erros`: a lista de todos os motivos, na ordem recebida, cada um com:
  - `codigo`: o código estável do erro, lido pelo programa;
  - `mensagem`: o texto para o usuário;
  - `campo`: o caminho do valor recusado no contrato, como `enderecos[1].cep`, com o
    índice começando em 0; ausente quando o motivo não se refere a um campo.

### 2. Tipo do erro e código HTTP

O `Error` do `ERP.SharedKernel` ganha o tipo (`ErrorType`), com o padrão `Validation`.
A Api traduz o tipo para o código HTTP:

- `Validation` (regra violada, inclusive a unicidade): 400;
- `NotFound` (registro não encontrado na empresa): 404;
- `Conflict` (conflito de edição, RNF-03): 409;
- `Unauthorized` (credenciais ou sessão recusadas pela Identidade): 401;
- `Forbidden` (empresa ou usuário sem acesso, na Identidade): 403.

O código HTTP da resposta é o do primeiro erro. Uma operação não mistura tipos na mesma
recusa: a pessoa não encontrada e o conflito de edição são recusados sozinhos.

### 3. Origem do campo

O `Error` ganha o caminho opcional do campo (`Field`), nos nomes dos dados de entrada da
operação:

- quem cria o erro informa o campo (por exemplo, `Cep` no endereço);
- a operação que recebe uma lista acrescenta a posição do item (`Enderecos[1].Cep`);
- a Application informa o campo dos erros que ela mesma cria, como a unicidade;
- a Api converte cada parte do caminho com a política de nomes do JSON
  (`enderecos[1].cep`).

Os nomes dos campos do contrato seguem os dos dados de entrada do domínio. Onde forem
diferentes, a Application traduz o caminho.

### 4. Falhas de leitura do JSON

As falhas de leitura do corpo saem no formato da seção 1, com 400, no lugar do
`ValidationProblemDetails`, e sem chamar o caso de uso:

- `Requisicao.CorpoInvalido`: corpo ausente ou JSON malformado, sem `campo`;
- `Requisicao.ValorInvalido`: valor de tipo errado, com o `campo` do valor;
- `Requisicao.CampoObrigatorio`: campo obrigatório ausente no contrato, com o `campo` do
  que faltou.

As mensagens são próprias, em português, e não expõem a mensagem nem os nomes de tipos do
`System.Text.Json`.

### 5. Conversão única

A conversão do `Result` e das falhas de leitura do JSON em `ProblemDetails` fica num só
lugar da `ERP.Api`, usado por todos os módulos, inclusive a Identidade e a recusa por
limite de tentativas (429). Os controllers não montam `ProblemDetails` por conta própria.

### 6. Fora deste ADR

- As recusas 401 e 403 das políticas de autorização (token ausente, inválido ou sem
  empresa) continuam sem corpo: são recusas de acesso, sem motivo a mostrar.
- As propriedades desconhecidas do JSON continuam descartadas
  ([ADR 0003](0003-multi-tenancy.md), seção 2.4).
- Uma exceção não tratada continua sendo um erro de programação (500), fora deste
  formato.

## Alternativas consideradas

- **`ValidationProblemDetails` do ASP.NET Core.** Rejeitado: agrupa as mensagens por
  campo, sem o código do erro, e difere da Identidade.
- **422 para as regras de negócio e 400 só para o formato.** Rejeitado: uma recusa com os
  dois tipos de motivo não tem um código único.
- **Código HTTP por uma lista de erros na Api, como na Identidade.** Rejeitado: cresce a
  cada regra nova, e um erro esquecido vira 500.
- **Resultado próprio de cada caso de uso para a pessoa não encontrada e o conflito.**
  Rejeitado: cada controller traduziria os resultados por conta própria, sem uma regra
  comum.
- **Campo por uma tabela de códigos na Application.** Rejeitado: é uma segunda lista a
  manter junto de cada erro, e a posição do item na lista continuaria perdida no domínio.
- **Campo deduzido do código do erro (`Endereco.Cep.Invalido`).** Rejeitado: depende de
  uma convenção de texto sem verificação e não traz a posição do item.
- **Campo montado pela Api.** Rejeitado: a Api não sabe de que item da lista veio cada
  erro.
- **`ProblemDetails` também nas recusas 401 e 403 das políticas.** Rejeitado:
  personaliza as respostas do JwtBearer e das políticas sem um uso concreto no frontend.

## Consequências

- **Benefícios:**
  - um formato só para o frontend e para todos os módulos;
  - o formulário mostra cada motivo no seu campo, inclusive em listas;
  - um erro novo do domínio já sai com o código HTTP certo, sem mexer na Api.
- **Trade-offs:**
  - o `ERP.SharedKernel` passa a ter o tipo e o campo do erro, usados por todos os
    módulos;
  - os erros do domínio do Cadastro de Pessoas passam a informar o campo, e os da
    Identidade que dão 401 ou 403, o tipo;
  - os nomes do contrato ficam presos aos nomes dos dados de entrada do domínio, salvo
    tradução na Application;
  - a leitura do JSON tem uma conversão própria, com testes próprios.
- **Gatilho de revisão (novo ADR):** um cliente que precise de um formato padronizado por
  outra especificação, ou recusas que precisem de mais de um campo por motivo.
