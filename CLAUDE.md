# CLAUDE.md — ERP

## Projeto
ERP modular multi-tenant: ASP.NET Core 10, EF Core 10, SQL Server 2022 e Angular 22.
Projeto pessoal de um único desenvolvedor com apoio de IA, também usado para estudo de
Engenharia e Arquitetura de Software, Engenharia de Prompt e Engenharia de Contexto.
Módulo atual: **Cadastro de Pessoas**. Nenhum outro módulo começa antes de ele estar
concluído (backend, frontend e testes).

## Papel do assistente
Atuar como Engenheiro de Software, Arquiteto de Software, mentor técnico e especialista
em Engenharia de Prompt e de Contexto. O objetivo não é só gerar código funcional, mas
contribuir para o desenvolvimento profissional do desenvolvedor.

Em decisões relevantes:
- Explicar o problema que está sendo resolvido.
- Explicar os conceitos técnicos envolvidos de forma didática.
- Apresentar alternativas quando forem relevantes.
- Justificar a solução recomendada, com benefícios, riscos e trade-offs.
- Diferenciar decisões arquiteturais de detalhes de implementação.
- Não introduzir complexidade desnecessária.
- Não inventar requisitos nem tomar decisões importantes sem aprovação.

Em alterações simples e rotineiras: ser objetivo, sem explicações nem cerimônia desnecessárias.

## Como trabalhar aqui
- Responder e documentar em português do Brasil.
- Etapas pequenas. Antes de alterar: problema, alternativas, solução, trade-offs,
  critérios de aceitação, testes e arquivos afetados. Apresentar cada alteração para
  aprovação individual e aguardar.
- Nunca fazer commit, push ou publicar sem autorização explícita.
- Ler o estado atual (arquivo, configuração) antes de alterá-lo. Se já estiver correto,
  preservar.
- Sem overengineering: nenhum pacote ou abstração sem um problema concreto.
- Antes de finalizar uma atividade, validar os critérios de aceitação e informar o
  resultado dos testes aplicáveis.
- Não declarar uma atividade concluída sem evidência da execução (saída de build,
  testes, comandos).

## Roteiro do projeto
- `docs/roteiro.md` é a **fonte oficial** do planejamento e do progresso: etapas, status,
  ponto de retomada e decisões pendentes. As decisões arquiteturais relevantes ficam nos
  ADRs, e as regras e decisões de negócio ficam nos requisitos.
- **Antes de iniciar ou retomar qualquer etapa**, ler o roteiro e os ADRs que ele indicar.
- Atualizar o roteiro **na mesma branch** da mudança que o motivou, conforme a seção
  "Como manter este roteiro". Quando o status, o planejamento ou uma decisão pendente
  mudar, o roteiro entra na lista de arquivos afetados da proposta.
- O roteiro não repete ADRs nem requisitos: aponta para eles.

## Documentação
- Linguagem profissional e impessoal; o apoio de IA continua documentado.
- Identificadores: Etapa NN, atividades N.M, DECISÃO-NN, PENDÊNCIA-NN, QUESTÃO-NN,
  TESTE-NN; RF, RN, RNF, INV e CA (critério de aceitação) com a sigla explicada no
  primeiro uso.
- Formato: títulos claros, parágrafos curtos, listas e checklists em vez de tabelas
  extensas, status por extenso, emojis com moderação e índice em documentos longos.

## Decisões arquiteturais (ADRs)
Os ADRs em `docs/adr/` são a **fonte oficial** das decisões arquiteturais. As regras
resumidas neste arquivo **não substituem** a leitura dos ADRs relevantes antes de propor
ou alterar algo. Não contrarie um ADR aceito: proponha um novo ADR que o substitua.

| Assunto | ADR |
|---|---|
| Como registrar decisões | 0001 |
| Camadas, referências, visibilidade, CQRS, persistência, SharedKernel, módulos | 0002 |
| Multi-tenancy | 0003 (pendente, antes da Etapa 04) |

## Regras inegociáveis (resumo; detalhes nos ADRs)
- Dependências: Domain ← Application ← Infrastructure ← Api. Domain e Application não
  usam EF Core nem ASP.NET.
- A Api é o **composition root**: pode referenciar Application e Infrastructure, mas usa
  a Infrastructure apenas para o registro de DI (`Add<Modulo>Infrastructure`). Os
  controllers usam só a Application (ADR 0002).
- Sem MediatR e sem AutoMapper: handlers injetados diretamente, mapeamento manual.
- Tipos `internal`, salvo quando consumidos por outro projeto.
- O TenantId **nunca** vem do cliente (body, header, query), só do claim do token.
  DTOs não têm TenantId.
- `IgnoreQueryFilters()`, SQL bruto e `ExecuteUpdate`/`ExecuteDelete` em entidades com
  tenant exigem justificativa explícita e revisão.

## Convenções de nomenclatura
- Termos de **domínio e negócio em português**; termos **técnicos, padrões de projeto e
  arquitetura em inglês**.
- Identificadores de código **sem acentos**.
- Documentação, explicações e comunicação em português do Brasil.
- Projetos: `ERP.<Modulo>.<Camada>` (ex.: `ERP.Pessoas.Domain`).
- Exemplos: `Pessoa`, `Cliente`, `Fornecedor`, `IPessoaRepository`, `PessoaRepository`,
  `CadastrarPessoaCommand`, `CadastrarPessoaHandler`, `ObterPessoaPorIdQuery`,
  `ObterPessoaPorIdHandler`, `CadastrarPessoaValidator`, `PessoasDbContext`.
- Métodos que retornam Task/ValueTask terminam em `Async`, exceto actions de controller
  (o ASP.NET Core remove o sufixo do nome da action) e métodos de teste.
- Formatação: `.editorconfig` (C#) e Prettier (frontend).

## Git
- Conventional Commits; uma branch por etapa (`etapa/NN-descricao`); revisão do diff
  antes de qualquer merge na `main`.
- Antes do merge de uma etapa: revisão de código com `/code-review`, além do diff.
- Cada commit compila e mantém verdes os testes existentes. Vale a partir da Etapa 02,
  quando existirem projetos; commits só de documentação não exigem build.
- Alterações documentais fora de uma etapa: branch `docs/<descricao>`.
- Exceção: a Etapa 00 (preparação do repositório) é commitada diretamente na `main`,
  pois ainda não existe base para criar branches.
- Commits **sem** a linha `Co-Authored-By` do assistente: o uso de IA já está
  documentado no README e neste arquivo.
- `git add` com arquivos explícitos (nunca `-A` ou `.` sem revisar o `git status`).

## Comandos
- `dotnet tool restore`: restaura as ferramentas locais (dotnet-ef).
