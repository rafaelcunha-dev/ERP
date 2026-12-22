# Metodologia de trabalho com IA

> Melhorias aplicadas na revisão da metodologia de trabalho
> ([roteiro, seção 10](roteiro.md#10-revisão-da-metodologia-de-trabalho)). Para cada uma:
> o conceito, a aplicação no ERP e o benefício. As regras ficam nos documentos citados;
> este documento as explica, mas não as substitui.

**Índice**

1. [Engenharia de Contexto](#1-engenharia-de-contexto)
2. [Procedimentos reutilizáveis](#2-procedimentos-reutilizáveis)
3. [Gerenciamento de sessões](#3-gerenciamento-de-sessões)
4. [Configuração do Claude Code](#4-configuração-do-claude-code)

---

## 1. Engenharia de Contexto

### 1.1 Uma fonte oficial por assunto

- **Conceito:** o assistente trabalha com o que está na sua janela de contexto. Uma regra
  repetida em vários arquivos tende a divergir com o tempo, e o assistente não tem como
  saber qual versão vale.
- **Aplicação:** cada assunto tem um documento oficial: ADRs para arquitetura, requisitos
  para regras de negócio, roteiro para planejamento e status, README para a stack e as
  versões, `CLAUDE.md` e procedimentos de `processo/` para o método de trabalho e
  memória para preferências e fatos de ambiente. Os demais documentos apontam para ele
  ou o resumem ([`CLAUDE.md`](../CLAUDE.md), "Hierarquia das instruções").
- **Benefício:** menos contradições e menos texto carregado em cada sessão.

### 1.2 Hierarquia das instruções

- **Conceito:** instruções de níveis diferentes (projeto, padrões da ferramenta, regras de
  segurança) podem entrar em conflito. Uma precedência explícita torna a resolução
  previsível.
- **Aplicação:** as regras do projeto prevalecem sobre os padrões da ferramenta que não
  são de segurança, mas nunca contornam permissões, confirmações ou políticas de uso
  ([`CLAUDE.md`](../CLAUDE.md), "Hierarquia das instruções").
- **Benefício:** o conflito é relatado em vez de resolvido por conta própria. Exemplo: os
  commits não levam a linha `Co-Authored-By`, porque o uso de IA já está documentado.

## 2. Procedimentos reutilizáveis

- **Conceito:** carregamento sob demanda. O `CLAUDE.md` é lido em toda sessão; o que só
  vale para um tipo de tarefa fica num arquivo próprio, lido quando a tarefa começa.
- **Aplicação:** procedimentos de engenharia de requisitos, verificação de documentos,
  fechamento de atividade e gerenciamento de sessões em [`processo/`](processo/); a
  seção "Como trabalhar aqui" do [`CLAUDE.md`](../CLAUDE.md) indica quando ler cada um.
- **Benefício:** o arquivo sempre carregado fica curto, e as tarefas recorrentes seguem
  os mesmos passos e as mesmas conferências.

## 3. Gerenciamento de sessões

### 3.1 Estado nos arquivos, não na conversa

- **Conceito:** a conversa é uma memória volátil: a compactação resume o histórico e pode
  perder detalhes, e uma sessão encerrada não volta. O estado precisa de um registro
  durável.
- **Aplicação:** rascunho de trabalho fora do repositório, precedência entre documentos
  oficiais, rascunho e resumo da conversa, e registro imediato de cada aprovação
  ([procedimento de sessões](processo/gerenciamento-de-sessoes.md), seções 1 a 3).
- **Benefício:** uma compactação ou o fim da sessão não perdem nenhuma aprovação, e a
  retomada parte de texto aprovado, não de um resumo.

### 3.2 Sessões delimitadas

- **Conceito:** uma janela de contexto longa acumula informação antiga que compete com a
  atual e degrada a qualidade das respostas.
- **Aplicação:** uma sessão por atividade ou entrega, com nome padronizado, e encerramento
  quando o contexto passa do limite definido
  ([procedimento de sessões](processo/gerenciamento-de-sessoes.md), seções 2 e 8).
- **Benefício:** sessões focadas, fáceis de identificar e de retomar.

### 3.3 Modelos de abertura e de retomada

- **Conceito:** um modelo de prompt com campos fixos reduz a ambiguidade do pedido e
  torna explícito o que o assistente deve ler e o que não pode fazer.
- **Aplicação:** um modelo para item não iniciado e outro para item em andamento, com a
  regra de escolha ([procedimento de sessões](processo/gerenciamento-de-sessoes.md),
  seção 6).
- **Benefício:** evita tratar um item novo como retomada, situação que motivou o modelo
  de abertura.

## 4. Configuração do Claude Code

### 4.1 Permissões em níveis

- **Conceito:** a configuração tem escopos: projeto (versionado e compartilhado), local
  (pessoal e ignorado pelo Git) e usuário. As regras de bloqueio prevalecem sobre as de
  liberação, o que permite aplicar o princípio do menor privilégio.
- **Aplicação:** `.claude/settings.json` versionado, só com regras não pessoais: leituras
  do Git liberadas e bloqueios de force push, `--mirror` e `--all`. As regras pessoais
  ficam no arquivo local.
- **Benefício:** as formas usuais das operações destrutivas ficam bloqueadas para
  qualquer sessão do projeto, sem expor dados pessoais num repositório público. O
  bloqueio é uma proteção adicional: as variações que ele não reconhece continuam
  pedindo confirmação, porque o push não está liberado.

### 4.2 Modelo, esforço e consumo

- **Conceito:** modelos e níveis de esforço diferentes trocam custo e velocidade por
  profundidade de raciocínio, e o consumo da janela de contexto precisa ser acompanhado.
- **Aplicação:** critérios de escolha do modelo e do esforço por tipo de trabalho, status
  line na configuração pessoal e `/context` e `/usage` como diagnóstico
  ([procedimento de sessões](processo/gerenciamento-de-sessoes.md), seção 8).
- **Benefício:** o modelo mais caro fica para decisões e revisões, e o fim de uma sessão
  é decidido por um critério objetivo.

### 4.3 Ferramentas dedicadas

- **Conceito:** as ferramentas de leitura, busca e edição do Claude Code fazem
  alterações exatas, exibidas para revisão e controladas por permissões próprias.
- **Aplicação:** ler, buscar e editar com Read, Grep, Glob, Edit e Write; o terminal fica
  para Git, `sha256sum`, scripts de validação, build e testes
  ([`CLAUDE.md`](../CLAUDE.md), "Como trabalhar aqui").
- **Benefício:** alterações mais fáceis de revisar e menos comandos de terminal pedindo
  confirmação.
