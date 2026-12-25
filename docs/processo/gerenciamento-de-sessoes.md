# Procedimento: gerenciamento de sessões

> Como abrir, retomar e encerrar uma sessão de trabalho com o assistente de IA. O estado
> do trabalho vive nos arquivos (documentos do projeto, roteiro e rascunho de trabalho),
> e não na conversa: a conversa pode ser compactada ou encerrada a qualquer momento sem
> perda de informação aprovada.

## 1. Fontes e precedência

Em caso de divergência, vale esta ordem:

1. **Documentos oficiais do projeto** (roteiro, requisitos, ADRs, procedimentos e
   `CLAUDE.md`): registram o que já foi aplicado e são a fonte oficial de cada assunto.
2. **Rascunho de trabalho:** registra as aprovações, o texto aprovado que ainda não foi
   aplicado, o status e o próximo passo do item.
3. **Resumo da conversa:** serve apenas para orientação. Nunca é fonte de texto aprovado.

Regras:

- Um texto já aplicado é lido no documento oficial, não no rascunho.
- Uma divergência entre as fontes não é resolvida por conta própria: ela é relatada ao
  desenvolvedor antes de continuar.

## 2. Organização

### 2.1 Sessões

- Uma sessão por atividade ou entrega. Uma atividade longa pode ocupar mais de uma
  sessão; uma sessão não reúne atividades diferentes.
- Quando a sessão ficar longa (critério na seção 8), abrir uma sessão nova com o modelo
  de retomada (seção 6) em vez de acumular compactações.
- Nome da sessão definido com `/rename`, no padrão `<contexto>-<item>-<descricao>`, em
  letras minúsculas e sem acentos. Exemplos: `etapa01-1.7-consultas`,
  `metodologia-entrega-c`.

### 2.2 Rascunho de trabalho

- O rascunho de trabalho fica num local durável, fora do repositório e fora de pastas
  temporárias, com uma pasta por atividade ou entrega.
- Nas etapas, cada atividade tem um único rascunho, inclusive a de planejamento, em
  `etapaNN-atividade-N.N\rascunho-etapaNN-atividade-N.N.md`.
- Todo rascunho de atividade começa com o cabeçalho abaixo. O nome curto é a parte do
  nome da atividade no roteiro antes dos dois-pontos ou dos parênteses. O objetivo cabe
  numa linha, em linguagem simples, sem repetir o título. O status não entra no
  cabeçalho: ele fica só no roteiro.

  ```markdown
  # Etapa NN · Atividade N.N — <nome curto da atividade>

  - **Roteiro:** `docs/roteiro.md`, seção 5
  - **Objetivo:** <uma linha, em linguagem simples, sem repetir o título>
  - **Anterior:** N.N — <nome curto>
  - **Próxima:** N.N — <nome curto>

  Rascunho de trabalho fora do repositório. Registra as aprovações, o texto aprovado
  ainda não aplicado, o status e o próximo passo.

  ---
  ```

- Na primeira atividade de uma etapa, o campo **Anterior** é "nenhuma (primeira
  atividade da Etapa NN)"; na última, o campo **Próxima** é "nenhuma (última atividade
  da Etapa NN)".
- Depois do cabeçalho, as seções abaixo, nesta ordem, omitidas as que não se aplicarem.
  O conteúdo que não couber em nenhuma é apontado ao desenvolvedor, com a proposta de
  onde colocá-lo.
  1. **Resumo:** até cinco linhas, com a situação, o que falta decidir e o próximo passo.
  2. **Decisões.**
  3. **Plano das atividades:** só no rascunho de planejamento.
  4. **Critérios de aceitação.**
  5. **Definition of Done:** só no rascunho de planejamento.
  6. **Histórico:** aprovações, correções, verificações, Git e encerramento, em ordem de
     acontecimento.
- Cada decisão segue o modelo abaixo. Os itens sem conteúdo registrado são omitidos, e
  nada é inventado.

  ```markdown
  ### D2 — Papéis no banco

  **Decisão:** uma tabela por papel.

  - **Motivo:** <por que foi escolhida>
  - **Na prática:** <como vai funcionar; sublista se houver mais de um ponto>
  - **Descartadas:** <cada opção recusada, com o motivo registrado>
  - **Custo:** <desvantagem aceita>
  - **Origem:** <requisito, pendência ou ADR>
  ```

- Cada critério de aceitação segue o modelo abaixo.

  ```markdown
  ### CA-E04-03 — Empresa lida a cada consulta

  - **Dados** ...
  - **Quando** ...
  - **Então** ...
  - **E** ...
  ```

- Listas curtas no lugar de parágrafos longos.
- Status, encerramento e próximo passo não se repetem: a situação atual fica no Resumo,
  e o registro do que aconteceu, no Histórico.
- Uma proposta ainda não aprovada fica marcada como "proposta" e só vira decisão depois
  da aprovação do desenvolvedor.
- Uma reorganização do rascunho muda só a forma: nenhuma decisão, motivo, critério ou
  registro é resumido, removido ou alterado. Antes dela, uma cópia de segurança do
  rascunho fica na mesma pasta, comparada palavra a palavra com o resultado, e só é
  apagada com autorização do desenvolvedor.

### 2.3 Propostas

- Cada proposta é escrita em `proposta-atual.md`, na pasta de rascunho da atividade,
  fora do repositório, e segue o modelo abaixo.

  ```markdown
  # Etapa NN · Atividade N.N — Proposta: <assunto>

  - **Roteiro:** `docs/roteiro.md`, seção 5 — <nome curto da atividade>
  - **Objetivo:** <uma linha, em linguagem simples>
  - **Situação:** <aguardando aprovação | em ajuste | aprovada em AAAA-MM-DD>
  - **Arquivos afetados:**
    - `<caminho>` (item N do plano)
  - **Anterior:** <assunto da proposta anterior, ou "nenhuma (primeira proposta da atividade)">
  - **Próxima:** <assunto da próxima proposta prevista, ou "nenhuma prevista">

  Proposta de trabalho fora do repositório. Só vira decisão, no rascunho da atividade,
  depois da aprovação.

  ---

  ## Resumo
  <até três linhas: o que se recomenda e por quê>

  ## Problema

  ## Conceito
  <explicação simples dos termos novos>

  ## O que vai mudar
  <trecho antes e depois, em bloco de código>

  ## Decisões para você tomar

  **Aceitar todas as recomendações:** `1A 2A`

  ### 1. <pergunta simples>?

  - **A — <opção> (recomendada)**
    - Vantagem: <uma linha>
    - Desvantagem: <uma linha>
  - **B — <opção>**
    - Vantagem: <uma linha>
    - Desvantagem: <uma linha>

  **Por que A:** <uma frase>

  ---

  ### 2. Posso aplicar?
  ```

- Nas decisões, a opção A é sempre a recomendada, e as opções ficam em lista, não em
  tabela. A autorização para aplicar é sempre a última decisão, separada das outras.
- Outros assuntos, como pendências de formato ou de rascunho, ficam fora da numeração da
  proposta, com as letras X, Y e Z.
- No terminal, só o caminho do arquivo, um resumo de até cinco linhas e as decisões com
  os mesmos números e letras, cada uma só com a pergunta e a opção recomendada.
- Criar a proposta não autoriza aplicá-la: a aplicação espera a aprovação.
- Antes de sobrescrever `proposta-atual.md`, nesta ordem:
  1. registrar no rascunho a decisão aprovada, com motivo, opções descartadas e custo;
  2. copiar a proposta aprovada para `propostas-aprovadas\NN-<assunto>.md`, na pasta da
     atividade, com a Situação "aprovada em AAAA-MM-DD" e as respostas do
     desenvolvedor;
  3. só então escrever a próxima proposta. Uma pergunta ainda sem resposta continua na
     nova proposta.
- A cópia em `propostas-aprovadas\` serve só para consulta e não é atualizada depois. Se
  houver diferença, vale o rascunho.

## 3. Registro das aprovações

- Cada aprovação é registrada no rascunho de trabalho **imediatamente**, na mesma
  rodada em que é recebida e antes do passo seguinte.
- O registro traz a data, o item aprovado, o texto aprovado (ou a cópia aprovada do
  arquivo) e os ajustes pedidos pelo desenvolvedor.
- Uma alteração simples e já aprovada (variante b do Modelo de resposta do `CLAUDE.md`)
  pode ser aplicada diretamente ao documento oficial, sem cópia no rascunho. O registro
  da aprovação continua obrigatório e indica o documento em que ela foi aplicada.
- Um item sem registro no rascunho não é tratado como aprovado numa retomada: a
  aprovação é confirmada com o desenvolvedor.

## 4. Abertura

Vale para um item não iniciado. O pedido de abertura segue o modelo da seção 6.

- Ler o roteiro: situação atual, ponto de retomada e o que ele indicar para o item.
- Ler o rascunho de trabalho do item, quando existir.
- Quando o rascunho ainda não existir, criá-lo com o nome e o cabeçalho da seção 2.2.
- Conferir a branch atual e o `git status`.
- Confirmar com o desenvolvedor o objetivo da sessão.
- Recomendar o modelo e o nível de esforço da sessão (seção 8).
- Propor o nome da sessão, que o desenvolvedor define com `/rename`.

## 5. Retomada

Vale para uma sessão nova sobre um item em andamento e para a continuação depois de uma
compactação. O pedido de retomada segue o modelo da seção 6.

- Reler os documentos oficiais afetados, o roteiro e o rascunho de trabalho antes de
  continuar, seguindo a precedência da seção 1.
- Conferir a branch e o `git status` e informar o ponto de retomada antes de agir.
- Recomendar o modelo e o nível de esforço da sessão (seção 8).

## 6. Modelos de abertura e de retomada

- **Abertura:** para um item não iniciado.
- **Retomada:** para um item em andamento, numa sessão nova ou na continuação depois de
  uma compactação.
- O objetivo aponta para a fonte oficial (roteiro, requisito ou ADR) ou, para as
  decisões aprovadas e ainda não aplicadas, para o rascunho do item. O pedido não copia
  texto aprovado nem apresenta hipóteses como decisões.

### Modelo de abertura

```
Abra <item> conforme o procedimento de gerenciamento de sessões.
Situação: <item não iniciado; o que foi concluído antes, só como contexto>.
Objetivo da sessão: <o que deve ser entregue, com o ponteiro para a seção do roteiro ou do requisito>.
Restrições desta rodada: <por exemplo, não alterar arquivos ou não fazer commit>.
```

### Modelo de retomada

```
Retome <item> conforme o procedimento de gerenciamento de sessões.
Ponto de partida: <último passo concluído>.
Próximo passo: <o que deve ser feito>.
Restrições desta rodada: <por exemplo, não alterar arquivos ou não fazer commit>.
```

## 7. Encerramento

- Conferir que todas as aprovações da sessão estão registradas no rascunho e registrar
  o status e o próximo passo.
- Informar o estado do Git: branch, alterações pendentes e o que ainda não foi
  integrado ou publicado.
- Quando o status, o ponto de retomada ou uma decisão pendente mudar, atualizar o roteiro
  conforme a sua seção "Como manter este roteiro".

## 8. Modelo, esforço e consumo

### Escolha do modelo e do esforço

- Na abertura e na retomada, o assistente recomenda o modelo e o nível de esforço
  conforme a complexidade do item, com uma justificativa curta. A decisão é do
  desenvolvedor.
- A escolha vale só para a sessão: no seletor do `/model` e no `/effort`, a tecla `s`
  aplica a escolha à sessão atual, enquanto a tecla Enter a grava como padrão em
  `~/.claude/settings.json`.
- Modelo:
  - **Opus:** requisitos, arquitetura, propostas de mudança relevante e revisões de
    documentos ou de código.
  - **Sonnet:** implementação e correção de defeitos com escopo definido e critérios de
    aceitação aprovados.
  - **Haiku:** tarefas mecânicas, sem decisão técnica, como buscas e conferências de
    formatação.
- Esforço:
  - **medium:** documentação e alterações rotineiras.
  - **high:** implementação e correção de defeitos.
  - **xhigh:** decisões arquiteturais difíceis e revisões.
  - **max:** só a pedido do desenvolvedor.
- Quando a natureza do trabalho muda durante a sessão, a troca é feita no próximo ponto
  natural, com os mesmos critérios.

### Acompanhamento do consumo

- A status line (configuração pessoal do desenvolvedor) é o acompanhamento contínuo:
  mostra o modelo, o esforço, a porcentagem de contexto usada e o uso do limite de 5
  horas.
- Quando o contexto passa de **50%**, a sessão é encerrada no próximo ponto natural
  (seção 7) e uma sessão nova é aberta com o modelo de retomada (seção 6).
- `/context` mostra o que ocupa a janela de contexto, e `/usage` mostra o uso do plano e
  o que conta contra o limite. São usados como diagnóstico quando o consumo parecer alto
  para o trabalho feito.
