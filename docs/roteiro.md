# Roteiro do projeto ERP

> **Fonte única do planejamento e do progresso.** As decisões tomadas ficam nos [ADRs](adr/) e os
> requisitos em `requisitos/`. Este roteiro aponta para eles e não repete o seu conteúdo.
>
> Última atualização: 2026-12-07.

## 1. Situação atual e ponto de retomada

| | |
|---|---|
| Última etapa concluída | Etapa 0: preparação do repositório |
| Etapa corrente | Etapa 1: requisitos (🟡 planejamento aguardando aprovação) |
| Pré-condições para continuar | (1) a alteração documental que criou este roteiro concluída e integrada à `main`; (2) autorização explícita do desenvolvedor |
| Próxima ação | Atendidas as pré-condições: aprovar o planejamento da Etapa 1 (seção 5) e iniciar o bloco B0 |
| Bloqueios | O B0 não começa antes de as pré-condições acima serem atendidas |

## 2. Objetivo geral

ERP modular e multi-tenant. A stack está no [README](../README.md) e a arquitetura no
[ADR 0002](adr/0002-monolito-modular.md). É um projeto pessoal de um único desenvolvedor com apoio
de IA, que também serve ao estudo de Engenharia e Arquitetura de Software e de Engenharia de
Prompt e de Contexto.

**Regra de sequência entre módulos:** o Cadastro de Pessoas é concluído (backend, frontend e
testes) antes de qualquer outro módulo começar.

## 3. Escopo do módulo Cadastro de Pessoas

O escopo detalhado será definido na Etapa 1, em `requisitos/cadastro-pessoas.md`.

**Hipóteses do plano inicial, a confirmar na Etapa 1 (não são requisitos aprovados):**

- pessoas físicas (PF) e jurídicas (PJ) num cadastro único, identificadas por CPF ou CNPJ;
- uma pessoa pode ter os papéis Cliente, Fornecedor, Vendedor, Transportadora e Colaborador;
- cadastro, edição, consulta, listagem com filtros e paginação, e exclusão.

**Restrição já aprovada:** os dados são isolados por empresa (tenant), e o tenant vem só da
identidade autenticada ([ADR 0002](adr/0002-monolito-modular.md), seção 7).

**Fora do escopo do módulo:** outros módulos (Produtos, Vendas, Financeiro e outros) e a
integração entre módulos (ADR 0002, seção 5).

## 4. Etapas

### 4.1 Ordem de execução (política de trabalho)

As etapas são executadas **uma de cada vez, nesta ordem**, e cada uma só começa com aprovação:

0 → 1 → 2 → 3 → **M1 (ADR 0003)** → 4 → 5 → 6 → 7 → 8 → 9

Mudar a ordem é uma alteração de planejamento e exige aprovação.

### 4.2 Visão geral e dependências técnicas

A coluna "Depende de" indica as etapas que **produzem algo que esta etapa consome**. Isso é
diferente da ordem da seção 4.1: uma etapa pode não depender tecnicamente da anterior e, ainda
assim, ser executada depois dela.

| Etapa | Objetivo | Status | Depende de |
|---|---|---|---|
| 0 | Preparação do repositório | ✅ | — |
| 1 | Requisitos e critérios de aceitação | 🟡 | 0 |
| 2 | Esqueleto da solução | ⬜ | 0 |
| 3 | Domínio Pessoa (TDD) | ⬜ | 1, 2 |
| M1 | ADR 0003: Multi-tenancy | ⬜ | ADR 0002 |
| 4 | Persistência com isolamento | ⬜ | 3, M1 |
| 5 | Identidade e resolução de tenant | ⬜ | 4, M1 |
| 6 | Casos de uso e API de Pessoas | ⬜ | 4, 5 |
| 7 | Fundação do frontend | ⬜ | 5 |
| 8 | Feature Pessoas no frontend | ⬜ | 6, 7 |
| 9 | Fechamento do módulo | ⬜ | 1 a 8 |

Legenda: ⬜ não iniciada · 🟡 em planejamento · 🔵 em andamento · ✅ concluída · ⏸ bloqueada

## 5. Detalhe das etapas

Os objetivos e entregáveis abaixo são o planejamento aprovado **no nível de etapa**. Os itens
marcados como *hipótese* ou com uma decisão pendente (DP) **não estão aprovados**. Os detalhes de
implementação são propostos e aprovados no início de cada etapa.

### Etapa 0: Preparação do repositório ✅

- **Objetivo:** repositório versionado e configurado, com as decisões iniciais registradas.
- **Entregáveis:** `.gitignore`, `.gitattributes`, `.editorconfig`, `global.json` (SDK .NET 10),
  manifesto de ferramentas locais (`dotnet-ef`), README, as pastas `backend/`, `frontend/` e
  `docs/adr/`, os ADRs 0001 e 0002, o CLAUDE.md e o repositório privado no GitHub.
- **Critérios de conclusão:** árvore limpa; `dotnet --version` 10.0.x e `dotnet ef` funcionando
  pela ferramenta local; ADRs revisados; histórico publicado sem dados pessoais.
- **Status:** concluída em 2026-12-06. Estado publicado na `main`: `3372bf7`.

### Etapa 1: Requisitos e critérios de aceitação 🟡

- **Objetivo:** descrever o que o módulo deve fazer e sob quais regras, de forma verificável e
  sem código.
- **Entregáveis:** `requisitos/cadastro-pessoas.md`, com glossário, requisitos classificados (RF,
  RNF, RN e INV), critérios no formato Dado/Quando/Então, matriz de rastreabilidade, itens fora
  do escopo e questões em aberto. Também a resolução da DP-01.
- **Blocos de discussão** (*planejamento aguardando aprovação*):

| Bloco | Tema | Situação |
|---|---|---|
| B0 | Visão, fontes e glossário | aguardando aprovação |
| B1 | Pessoa: dados comuns, PF e PJ | aguardando aprovação |
| B2 | Documento (CPF e CNPJ) | aguardando aprovação |
| B3 | Papéis | aguardando aprovação |
| B4 | Endereços e contatos | aguardando aprovação |
| B5 | Ciclo de vida: cadastro, edição e exclusão | aguardando aprovação |
| B6 | Consultas | aguardando aprovação |
| B7 | Requisitos não funcionais: isolamento, LGPD, concorrência e desempenho | aguardando aprovação |
| B8 | Consolidação e aprovação | aguardando aprovação |

- **Critérios de conclusão** (*proposta aguardando aprovação*):
  - todos os blocos discutidos, com cada requisito originado de uma decisão do desenvolvedor, do
    material de referência ou de uma regra legal verificada;
  - requisitos classificados e com identificador único;
  - todo RF, RN e INV com ao menos um critério de aceitação, e matriz de rastreabilidade sem
    lacunas;
  - nenhum requisito vago, sem métrica;
  - DP-01 resolvida;
  - itens fora do escopo e questões em aberto explícitos, sem nenhuma questão que bloqueie as
    Etapas 2 e 3;
  - documento aprovado e integrado à `main`;
  - nenhum código criado.

### Etapa 2: Esqueleto da solução ⬜

- **Objetivo:** estrutura da solução compilando, com os projetos de teste executando.
- **Entregáveis:** `backend/ERP.slnx`; projetos e referências conforme o ADR 0002 (os
  BuildingBlocks só quando tiverem conteúdo); SharedKernel mínimo; API com health check; projetos
  de teste, incluindo `ERP.ArchitectureTests`; comandos de build e teste acrescentados ao
  CLAUDE.md.
- **Decisões pendentes:** DP-07 e DP-08.
- **Critérios de conclusão:** `dotnet build` e `dotnet test` verdes.

### Etapa 3: Domínio Pessoa (TDD) ⬜

- **Objetivo:** um modelo de domínio cujas invariantes são garantidas por testes unitários
  escritos antes do código.
- **Entregáveis:** value objects de documento e a entidade de pessoa, com as operações definidas
  pelos requisitos da Etapa 1. A forma do modelo depende da DP-02, da DP-03 e da DP-06.
- **Critérios de conclusão:** todas as invariantes (INV) da Etapa 1 cobertas por testes
  unitários; `dotnet test` verde.

### Marco M1: ADR 0003 (Multi-tenancy) ⬜

- **Objetivo:** detalhar o modelo de isolamento entre empresas **antes** de qualquer persistência.
- **Insumos:** a seção 7 do ADR 0002 e a proposta do plano inicial (DP-09), **a formalizar**:
  - banco compartilhado com coluna TenantId;
  - tenant derivado apenas do token emitido pela API;
  - verificação do vínculo usuário–empresa;
  - contratos da API sem TenantId;
  - query filter e interceptor;
  - índices compostos começando por TenantId;
  - uso restrito de `IgnoreQueryFilters()`.
- **Critério de conclusão:** ADR 0003 aceito.

### Etapa 4: Persistência com isolamento ⬜

- **Objetivo:** persistir os dados do módulo no SQL Server, com o isolamento entre empresas
  aplicado tanto na leitura quanto na escrita.
- **Entregáveis:**
  - `PessoasDbContext` (schema `pessoas`) e mapeamento Fluent API;
  - query filters nomeados (tenant e exclusão, conforme a DP-04);
  - interceptor de tenant e índices;
  - busca sem acento (conforme a DP-05);
  - primeira migration;
  - testes do interceptor e dos filtros.
- **Validações previstas:**
  - um `PessoasDbContext` internal funciona com o `dotnet ef` e com os testes de integração
    (ADR 0002, seção 2);
  - pacotes EF Core alinhados ao `dotnet-ef` 10.0.x;
  - busca sem acento: a collation atual do servidor (`Latin1_General_CI_AS`) diferencia acentos.
- **Critérios de conclusão:** migration aplicada no SQL Server local e conferida; testes de
  integração verdes.

### Etapa 5: Identidade e resolução de tenant ⬜

- **Objetivo:** autenticar os usuários e resolver o tenant de cada requisição exclusivamente a
  partir da identidade autenticada.
- **Entregáveis:** login com emissão de JWT pela API, vínculo usuário–empresa, troca de empresa,
  middleware e `ITenantContext`.
- **Critérios de conclusão:** testes de isolamento T1, T5 e T7 (lista abaixo da Etapa 6).

### Etapa 6: Casos de uso e API de Pessoas ⬜

- **Objetivo:** expor pela API os casos de uso do módulo, atendendo aos critérios de aceitação da
  Etapa 1 e aos testes de isolamento entre tenants.
- **Entregáveis:**
  - cadastro e edição (conforme a DP-01);
  - consulta por id;
  - listagem com paginação e filtros (conforme a DP-05);
  - exclusão (conforme a DP-04);
  - erros em `ProblemDetails`;
  - testes de integração.
- **Critérios de conclusão:** os testes de isolamento T1 a T8 passando; critérios de aceitação da
  Etapa 1 cobertos.

**Testes de isolamento previstos no plano inicial** (serão formalizados no ADR 0003; a partir daí
esta lista passa a ser um link):

| ID | Cenário | Resultado esperado |
|---|---|---|
| T1 | Requisição sem token; com assinatura inválida ou expirada; token sem tenant | 401; 401; 403 |
| T2 | O tenant B faz GET, PUT ou DELETE numa pessoa do tenant A | 404, e o registro continua intacto |
| T3 | Listagem do tenant B, com filtros, em todas as páginas | nenhum registro do tenant A |
| T4 | Requisição com TenantId de outro tenant no body ou no header `X-Tenant-Id` | **garantia obrigatória:** o cliente nunca determina o tenant usado pela aplicação. Se a requisição é **rejeitada** ou se o valor é **ignorado** (e a gravação ocorre no tenant do token) é uma decisão pendente do ADR 0003 (DP-09) |
| T5 | Troca para uma empresa sem vínculo | 403 |
| T6 | Mesmo documento em tenants diferentes; repetido no mesmo tenant | aceito; rejeitado (depende da regra de unicidade a confirmar na Etapa 1) |
| T7 | Interceptor: alterar o TenantId ou uma entidade de outro tenant | exceção |
| T8 | Teste de arquitetura | nenhum `IgnoreQueryFilters()` fora da lista permitida |

### Etapa 7: Fundação do frontend ⬜

- **Objetivo:** criar a base da aplicação Angular, com estrutura, autenticação e navegação.
- **Entregáveis:**
  - projeto Angular `erp-web` em `frontend/`, criado via `npx`, com a versão major fixada;
  - estrutura core/shared/features;
  - login;
  - interceptor que anexa o token (e nunca o tenant);
  - guards e layout.
- **Decisões pendentes:** DP-10, DP-11 e DP-12.
- **Critérios de conclusão:** `ng build` e `npm test` verdes.

### Etapa 8: Feature Pessoas no frontend ⬜

- **Objetivo:** implementar no frontend os fluxos do Cadastro de Pessoas definidos na Etapa 1.
- **Entregáveis:** telas de cadastro, edição, listagem com paginação e filtros, e exclusão com
  confirmação, conforme os requisitos da Etapa 1 (a forma do formulário depende da DP-01, da DP-02
  e da DP-03). Testes de componentes e serviços com Vitest.
- **Critérios de conclusão:** `ng build` e `npm test` verdes; critérios de aceitação de interface
  cobertos.

### Etapa 9: Fechamento do módulo ⬜

- **Objetivo:** revisar, validar de ponta a ponta e encerrar formalmente o módulo Cadastro de
  Pessoas.
- **Entregáveis:** revisão final (`/code-review` e `/security-review`), testes de ponta a ponta do
  fluxo principal, ADRs atualizados e Definition of Done do módulo.
- **Critérios de conclusão:** suíte de isolamento passando, build e testes verdes. Só então se
  discute o próximo módulo.

### Verificação contínua

Uma etapa só é concluída com o build e os testes verdes em **todos os projetos que existirem
naquele momento**:

- **backend**, a partir da Etapa 2: `dotnet build` e `dotnet test`;
- **frontend**, só depois de o projeto ser criado na Etapa 7: `ng build` e `npm test`.

Antes de existirem projetos (Etapas 0 e 1), não há build nem testes a executar.

## 6. Decisões pendentes

**Nenhum item desta tabela é uma decisão aprovada.** Quando tomada, a decisão sai desta tabela e
é registrada:

- num **ADR**, se atender aos critérios do [ADR 0001](adr/0001-registrar-decisoes-arquiteturais.md):
  é difícil de reverter, afeta mais de um módulo ou camada, ou alguém provavelmente vai perguntar
  "por que foi feito assim?";
- caso contrário, no documento da etapa correspondente (por exemplo, nos requisitos).

| ID | Decisão | Quando | Observação |
|---|---|---|---|
| DP-01 | Cadastro e edição: um comando ou dois | Etapa 1 (B5) | decidir pelos requisitos, não pela nomenclatura |
| DP-02 | Cadastro único de pessoa (PF e PJ) com papéis | Etapa 1 (B0–B3) | hipótese do plano inicial |
| DP-03 | Quais papéis existem e os dados de cada um | Etapa 1 (B3) | hipótese: Cliente, Fornecedor, Vendedor, Transportadora, Colaborador |
| DP-04 | O que acontece ao excluir uma pessoa | Etapa 1 (B5); mecanismo na Etapa 4 | hipótese: exclusão lógica |
| DP-05 | Filtros, ordenação, paginação e busca sem acento | Etapa 1 (B6); implementação na Etapa 4 | hipótese: filtros por nome, documento e papel; paginação por offset com tamanho máximo |
| DP-06 | Representação dos papéis no domínio e no banco | Etapas 3 e 4 | hipótese: uma tabela por papel, relação 1:0..1 com a pessoa |
| DP-07 | `EnforceCodeStyleInBuild` e precedência das regras de nome | Etapa 2 | validar com código descartável que uma constante privada recebe PascalCase, e não `_camelCase` |
| DP-08 | Biblioteca dos testes de arquitetura | Etapa 2 | NetArchTest.Rules ou testes próprios via reflection |
| DP-09 | Modelo detalhado de multi-tenancy | M1 | insumos no marco M1; inclui a decisão de rejeitar ou ignorar um TenantId enviado pelo cliente (T4) |
| DP-10 | Biblioteca de componentes de interface | Etapa 7 | Angular Material ou PrimeNG |
| DP-11 | Destino do `.editorconfig` gerado pelo `ng new`; configuração de Prettier e ESLint | Etapa 7 | — |
| DP-12 | Confirmar que o Angular 22 continua sendo a versão ativa | Etapa 7 | — |
| DP-13 | Row-Level Security do SQL Server como defesa adicional | adiada | só com ADR próprio |

## 7. Como manter este roteiro

**Atualizar, na mesma branch da mudança que motivou a atualização, quando:**

1. uma etapa ou marco muda de status (registrar a data);
2. o escopo, a ordem, os entregáveis ou os critérios de uma etapa mudam;
3. uma decisão pendente é tomada: ela sai da seção 6 e passa a ser um link para o ADR ou documento;
4. surge uma nova decisão pendente, ou um ADR é aceito ou substituído;
5. o ponto de retomada muda.

**Não registrar aqui:**

- o conteúdo de ADRs e de requisitos (só links);
- o hash do commit ou do merge que contém a própria atualização. Seria uma referência circular,
  porque o hash só existe depois do commit. Identificar a mudança pela data e pelo nome da branch;
- logs de execução, caminhos locais, dados pessoais ou credenciais.

**Status na `main`:** a `main` mostra apenas o que já foi integrado. Uma etapa em andamento
aparece como 🔵 na própria branch até o merge.
