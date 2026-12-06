# ADR 0001: Registrar decisões arquiteturais

- **Status:** Aceita
- **Data:** 2026-12-05

## Contexto

O ERP será desenvolvido ao longo de muitos meses por um único desenvolvedor, com apoio de IA, e terá vários módulos. Decisões como "por que um DbContext por módulo?" ou "de onde vem o TenantId?" costumam se perder: ficam em conversas com a IA (que não são preservadas entre sessões), na memória de quem decidiu ou em código sem explicação. Sem esse histórico, o próprio desenvolvedor, meses depois, e o assistente de IA, a cada nova sessão, tendem a reabrir decisões já tomadas ou a contrariá-las sem perceber.

## Decisão

Registraremos cada decisão arquitetural relevante como um **ADR** (*Architecture Decision Record*): um arquivo Markdown curto em `docs/adr/`, numerado em sequência (`NNNN-titulo-em-kebab-case.md`), com as seções:

- **Status:** Proposta, Aceita, Substituída (indicando qual ADR a substitui) ou Descontinuada
- **Contexto:** o problema e as forças envolvidas
- **Decisão:** o que foi escolhido
- **Alternativas consideradas:** quando houver
- **Consequências:** benefícios, trade-offs e o que muda

Um ADR aceito **não é editado** para mudar a decisão. Se ela mudar, cria-se um novo ADR que substitui o anterior. Isso preserva o histórico de como chegamos à situação atual.

**Quando escrever um ADR:** quando a decisão é difícil de reverter, afeta mais de um módulo ou camada, ou alguém provavelmente vai perguntar "por que foi feito assim?".

## Consequências

- **Benefícios:** histórico auditável das decisões; retomada rápida do contexto após pausas no projeto; contexto confiável para o Claude Code, que pode ler os ADRs antes de propor mudanças.
- **Custos:** alguns minutos de escrita por decisão e a disciplina de manter os registros atualizados.
