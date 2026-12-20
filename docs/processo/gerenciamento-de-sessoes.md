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
- Quando a sessão ficar longa, abrir uma sessão nova com o modelo de retomada (seção 6)
  em vez de acumular compactações.
- Nome da sessão definido com `/rename`, no padrão `<contexto>-<item>-<descricao>`, em
  letras minúsculas e sem acentos. Exemplos: `etapa01-1.7-consultas`,
  `metodologia-entrega-c`.
- O rascunho de trabalho fica num local durável, fora do repositório e fora de pastas
  temporárias, com uma pasta por atividade ou entrega.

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

- Ler o roteiro: situação atual, ponto de retomada e o que ele indicar para o item.
- Ler o rascunho de trabalho do item, quando existir.
- Conferir a branch atual e o `git status`.
- Confirmar com o desenvolvedor o objetivo da sessão.
- Propor o nome da sessão, que o desenvolvedor define com `/rename`.

## 5. Retomada

Vale para uma sessão nova sobre um item em andamento e para a continuação depois de uma
compactação.

- Reler os documentos oficiais afetados, o roteiro e o rascunho de trabalho antes de
  continuar, seguindo a precedência da seção 1.
- Conferir a branch e o `git status` e informar o ponto de retomada antes de agir.

## 6. Modelo de retomada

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
