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

- Uma sessão por atividade ou entrega. Uma atividade longa pode ocupar mais de uma
  sessão; uma sessão não reúne atividades diferentes.
- Quando a sessão ficar longa (critério na seção 8), abrir uma sessão nova com o modelo
  de retomada (seção 6) em vez de acumular compactações.
- Nome da sessão definido com `/rename`, no padrão `<contexto>-<item>-<descricao>`, em
  letras minúsculas e sem acentos. Exemplos: `etapa01-1.7-consultas`,
  `metodologia-entrega-c`.
- O rascunho de trabalho fica num local durável, fora do repositório e fora de pastas
  temporárias, com uma pasta por atividade ou entrega.
- Nas etapas, cada atividade tem um único rascunho, inclusive a de planejamento, em
  `etapaNN-atividade-N.N\rascunho-etapaNN-atividade-N.N.md`.
- Todo rascunho de atividade começa com o cabeçalho abaixo. O nome curto é a parte do
  nome da atividade no roteiro antes dos dois-pontos ou dos parênteses. O objetivo cabe
  numa linha, em linguagem simples, sem repetir o título. O status não entra no
  cabeçalho: ele fica só no roteiro.

  ```markdown
  # Atividade N.N — <nome curto>

  - **Roteiro:** `docs/roteiro.md`, seção 5, Etapa NN, atividade N.N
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
- Depois do cabeçalho, o rascunho tem as seções Resumo, Decisões, Critérios de aceitação
  e Histórico, nesta ordem, omitidas as que não se aplicarem:
  - **Resumo:** no máximo cinco linhas, com a situação, o próximo passo e o que falta
    decidir; substitui as seções de status, encerramento e próximo passo.
  - **Decisões:** cada uma com título próprio e os itens Decisão, Como, Descartadas (com
    o motivo, quando registrado), Custo e Origem, omitidos os que não existirem.
  - **Critérios de aceitação:** cada um com título próprio e Dado, Quando e Então em
    linhas separadas.
  - **Histórico:** aprovações, correções, Git e encerramento, em ordem de data; o
    conteúdo sem seção própria também fica aqui.
- Uma reorganização do rascunho muda só a forma: nenhuma decisão, motivo ou critério é
  resumido, removido ou alterado.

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
- Quando o rascunho ainda não existir, criá-lo com o nome e o cabeçalho da seção 2.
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
