# ADR 0007: Armazenamento da foto da pessoa

- **Status:** Aceita
- **Data:** 2026-12-29

## Contexto

A RN-08 dos [requisitos](../requisitos/cadastro-pessoas.md) prevê uma foto opcional para a
pessoa, nos formatos PNG, JPEG ou WEBP, com no máximo 2 MB (2.097.152 bytes) e o formato
verificado pelo conteúdo do arquivo, e não apenas pelo nome ou pela extensão. É o primeiro
dado binário do ERP: até aqui, todos os dados do cadastro são texto, números e datas,
gravados no banco do módulo e enviados à API em JSON.

A foto precisa respeitar regras já aceitas:

- o isolamento entre empresas ([ADR 0003](0003-multi-tenancy.md)): a foto de uma empresa
  nunca é lida, trocada nem removida por outra;
- a exclusão definitiva numa operação única (RN-28): a pessoa e os dados ligados a ela são
  removidos juntos, ou nada é removido;
- a eliminação dos dados pessoais a pedido do titular (RNF-02), atendida pela exclusão
  definitiva;
- os limites de desempenho da consulta e da listagem (RNF-04), medidos sobre um milhão de
  pessoas.

## Decisão

### 1. Armazenamento

A foto fica no banco do Cadastro de Pessoas, numa tabela própria, com no máximo uma linha
por pessoa, o conteúdo binário (`varbinary(max)`) e o tipo da imagem. A pessoa sem foto
não tem linha. A tabela segue as regras das demais tabelas da pessoa: o filtro de empresa
([ADR 0003](0003-multi-tenancy.md)) e a remoção na exclusão definitiva
([ADR 0004](0004-exclusao-logica-sem-interceptor.md)).

A consulta e a listagem da pessoa não leem o conteúdo da foto: a pessoa informa só se tem
foto.

### 2. Envio pela API

A foto tem rotas próprias, fora do JSON do cadastro e da alteração:

- `PUT /api/pessoas/{id}/foto`: envia ou troca a foto, com os bytes da imagem no corpo;
- `GET /api/pessoas/{id}/foto`: devolve a foto, com o tipo guardado;
- `DELETE /api/pessoas/{id}/foto`: remove a foto.

O tipo guardado é o reconhecido pelo conteúdo, e não o informado pelo cliente no
`Content-Type`. A Api limita o tamanho do corpo dessas rotas antes de lê-lo, para não
receber um corpo muito maior que o limite. As recusas seguem o
[ADR 0006](0006-formato-das-recusas-da-api.md).

### 3. Verificação do conteúdo

O domínio do Cadastro de Pessoas cria a foto a partir dos bytes recebidos e a recusa
quando o tamanho passa de 2.097.152 bytes ou quando os primeiros bytes não são a
assinatura de um dos formatos aceitos:

- PNG: `89 50 4E 47 0D 0A 1A 0A`;
- JPEG: `FF D8 FF`;
- WEBP: `RIFF`, quatro bytes de tamanho e `WEBP`.

Não há biblioteca de imagens: a imagem não é aberta nem decodificada.

### 4. Fora deste ADR

- O redimensionamento, a compressão e a miniatura da foto.
- A pré-visualização da foto no formulário (RF-01), na Etapa 08.
- Os códigos de resposta de cada rota e o comportamento com a pessoa excluída, decididos
  na atividade do código.
- Os arquivos de outros módulos, que avaliam este ADR quando surgirem.

## Alternativas consideradas

- **Disco ou serviço de armazenamento, com o caminho no banco.** Rejeitado: a remoção do
  arquivo fica fora da transação da exclusão definitiva (arquivos órfãos ou pessoa sem
  arquivo), o isolamento por empresa depende da organização das pastas, e o ambiente
  local ganha mais uma peça para configurar e copiar.
- **Coluna na tabela da pessoa.** Rejeitado: toda leitura da linha da pessoa carregaria
  até 2 MB, o que pesa na consulta e na listagem.
- **Foto em Base64 no JSON do cadastro e da alteração.** Rejeitado: o corpo fica cerca de
  um terço maior e é reenviado em toda alteração.
- **`multipart/form-data` no cadastro, com o JSON e a foto juntos.** Rejeitado: troca o
  formato do cadastro e da alteração e exige refazer as recusas da leitura do JSON
  ([ADR 0006](0006-formato-das-recusas-da-api.md), seção 4).
- **Verificação na Api.** Rejeitado: a regra de negócio da RN-08 ficaria fora do domínio.
- **Biblioteca de imagens, que abre o arquivo inteiro.** Rejeitado: um pacote e o custo de
  decodificar a imagem, sem um requisito que peça mais do que a verificação do formato.

## Consequências

- **Benefícios:**
  - a exclusão definitiva remove a foto na mesma transação, e o filtro de empresa vale
    sem código novo;
  - o contrato JSON do cadastro e da alteração não muda;
  - a regra da RN-08 é testada no domínio, sem servidor e sem pacote.
- **Trade-offs:**
  - o banco cresce com as fotos; o SQL Server Express tem limite de 10 GB;
  - o cadastro com foto faz duas requisições, sem atomicidade: se o envio da foto falhar,
    a pessoa fica cadastrada sem foto, um estado válido;
  - um arquivo com a assinatura certa e o resto corrompido é aceito.
- **Gatilho de revisão (novo ADR):** o banco se aproximar do limite da edição em uso, ou
  um requisito de processar a imagem (redimensionar ou gerar miniatura) ou de guardar
  arquivos grandes em outro módulo.
