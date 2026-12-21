# Procedimento: Engenharia de Requisitos

> Como propor, discutir e aprovar requisitos e critérios de aceitação em qualquer módulo
> do ERP. Complementa o `CLAUDE.md`, que define o modelo de resposta e a regra de
> apresentação integral.

## 1. Escopo da proposta

- Seguir fielmente o material de referência e marcar com **[Referência]** o que vem dele.
  O que é decisão do projeto recebe a marca **[Decisão AAAA-MM-DD]**.
- Não ampliar o escopo com situações que o material não aborda.
- Não antecipar arquitetura, modelagem ou implementação.
- Apresentar alternativas só quando houver necessidade concreta.
- Melhorias que não impedem o andamento são registradas como "possibilidade de evolução
  futura".
- Manter os critérios de aceitação (CA-NN) e a rastreabilidade de cada item.

## 2. Estrutura da proposta

- Cada proposta de requisito ou regra traz, na mesma resposta, os critérios de aceitação
  completos. A estrutura segue a variante (a) do Modelo de resposta do `CLAUDE.md`:
  problema, conceito, o que o material de referência apresenta, propostas com
  justificativas e alternativas, e critérios de aceitação.
- A abordagem é didática: conceito, origem no material e alternativas.
- Propostas e critérios são aprovados juntos. Se houver pedido de ajuste, os critérios
  afetados também são atualizados e reapresentados por extenso.
- As decisões pedidas são numeradas e independentes, com até quatro perguntas
  relacionadas por rodada (`CLAUDE.md`, variante a).

## 3. Critérios de aceitação

- Sempre que um critério é criado ou modificado, a resposta apresenta o identificador e o
  conteúdo completo, no formato **Dado / Quando / Então**. Nunca só resumos, exemplos
  soltos ou faixas de identificadores (por exemplo, "CA-161 a CA-181").
- Um critério só é considerado aprovado após a aprovação explícita do desenvolvedor. Até
  lá, fica registrado como "aguardando aprovação" no rascunho de trabalho, que fica fora
  do repositório. O desenvolvedor não precisa abrir o rascunho para conferir o que foi
  registrado: a resposta mostra tudo.
- **Um critério por resultado esperado:** aceite e recusa viram critérios separados,
  inclusive em pares de limite (por exemplo, "60 aceito" e "61 recusado"). Exemplos da
  mesma classe de equivalência, com o mesmo resultado, podem ficar no mesmo critério.
- Ao renumerar critérios, registrar a correspondência com a numeração anterior.
- Preferir criar critérios novos a alterar critérios já aprovados, salvo quando o
  desenvolvedor pedir uma revisão.
- Escrever no critério as condições de cada cenário e, quando houver, o comportamento
  "tudo ou nada" da operação.

## 4. Apresentação integral dos itens citados

- Segue a regra de integralidade do `CLAUDE.md` (Modelo de resposta): todo item citado
  como fundamento — RN (regra de negócio), RF (requisito funcional), RNF (requisito não
  funcional), INV (invariante), CA, PENDÊNCIA, QUESTÃO, DECISÃO ou ADR — aparece com o
  conteúdo integral, uma vez por resposta, junto da explicação correspondente.
- Integral significa o item inteiro, independentemente do tamanho: nunca só o
  cabeçalho, trechos considerados relevantes ou resumos.
- Motivo: o desenvolvedor não deve precisar consultar o documento oficial nem o rascunho
  para entender a proposta.

## 5. Conferências antes de responder

- Em respostas longas, conferir que nenhum critério saiu truncado.
- Conferir se há critérios duplicados, no texto da resposta e no rascunho, por contagem
  automática dos identificadores, e informar o resultado.
