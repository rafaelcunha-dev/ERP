# Roteiro do projeto ERP

> **Fonte única do planejamento e do progresso.**
> As decisões arquiteturais ficam nos [ADRs](adr/) (*Architecture Decision Records*, registros
> de decisões arquiteturais) e os requisitos em [`requisitos/`](requisitos/).
> Este roteiro aponta para eles e não repete o seu conteúdo.

**Índice**

1. [Situação atual](#1-situação-atual)
2. [Objetivo](#2-objetivo)
3. [Escopo do módulo Cadastro de Pessoas](#3-escopo-do-módulo-cadastro-de-pessoas)
4. [Roadmap](#4-roadmap)
5. [Detalhamento das etapas](#5-detalhamento-das-etapas)
6. [Testes de isolamento entre empresas](#6-testes-de-isolamento-entre-empresas)
7. [Decisões pendentes](#7-decisões-pendentes)
8. [Verificação contínua](#8-verificação-contínua)
9. [Como manter este roteiro](#9-como-manter-este-roteiro)
10. [Revisão da metodologia de trabalho](#10-revisão-da-metodologia-de-trabalho)

---

## 1. Situação atual

- **Módulo atual:** Cadastro de Pessoas
- **Última etapa concluída:** Etapa 03 — Domínio Pessoa com TDD
- **Etapa atual:** Marco arquitetural — Multi-tenancy (ADR 0003), em andamento
- **Progresso geral:** 4 de 10 etapas concluídas; marco arquitetural em andamento
- **Próxima atividade:** atividade M.6 do marco arquitetural — Fechamento
- **Bloqueios:** nenhum
- **Pré-condição:** cada atividade começa somente com aprovação explícita do desenvolvedor
- **Última atualização:** 2026-12-25

---

## 2. Objetivo

ERP modular e multi-tenant (várias empresas usuárias no mesmo sistema, com dados isolados).

- A stack está no [README](../README.md).
- A arquitetura está no [ADR 0002](adr/0002-monolito-modular.md).

É um projeto pessoal de um único desenvolvedor com apoio de IA. Também serve ao estudo de
Engenharia e Arquitetura de Software e de Engenharia de Prompt e de Contexto.

---

## 3. Escopo do módulo Cadastro de Pessoas

O escopo detalhado é definido na Etapa 01, em
[`requisitos/cadastro-pessoas.md`](requisitos/cadastro-pessoas.md).

### Decisões aprovadas

- Cadastro unificado: uma Pessoa central, com papéis (DECISÃO-01 dos requisitos).
- Cada empresa usuária (tenant) é uma única empresa, identificada pelo CNPJ (DECISÃO-02).
- O controle de acesso ao ERP não faz parte deste módulo (DECISÃO-03).
- O escopo é decidido progressivamente, atividade a atividade (DECISÃO-04).

### Restrições

- Os dados são isolados por empresa, e a empresa vem só da identidade autenticada
  ([ADR 0002](adr/0002-monolito-modular.md), seção 7).
- **Sequência entre módulos:** o Cadastro de Pessoas é concluído (backend, frontend e testes)
  antes de qualquer outro módulo começar.

### Hipóteses do plano inicial

> Avaliadas na Etapa 01. O escopo aprovado está nos
> [requisitos](requisitos/cadastro-pessoas.md), que prevalecem sobre estas hipóteses.

- Pessoas físicas e jurídicas identificadas por CPF ou CNPJ.
- Uma pessoa pode ter os papéis Cliente, Fornecedor, Vendedor, Transportadora e Colaborador.
- Operações: cadastro, edição, consulta, listagem com filtros e paginação, e exclusão.

### Fora do escopo

- Outros módulos (Produtos, Vendas, Financeiro e outros).
- A integração entre módulos ([ADR 0002](adr/0002-monolito-modular.md), seção 5).
- O controle de acesso ao ERP (DECISÃO-03 dos requisitos).

---

## 4. Roadmap

### 4.1 Ordem de execução

As etapas são executadas **uma de cada vez, nesta ordem**, e cada uma só começa com aprovação:

```
Etapa 00 → Etapa 01 → Etapa 02 → Etapa 03 → Marco arquitetural
         → Etapa 04 → Etapa 05 → Etapa 06 → Etapa 07 → Etapa 08 → Etapa 09
```

Mudar a ordem é uma alteração de planejamento e exige aprovação.

### 4.2 Etapas, status e dependências

"Depende de" indica as etapas que **produzem algo que a etapa consome**. Isso é diferente da
ordem de execução: uma etapa pode não depender tecnicamente da anterior e, ainda assim, ser
executada depois dela.

- ✅ **Etapa 00 — Preparação do repositório** · Concluída · depende de: nenhuma
- ✅ **Etapa 01 — Requisitos e critérios de aceitação** · Concluída · depende de: Etapa 00
- ✅ **Etapa 02 — Esqueleto da solução** · Concluída · depende de: Etapa 00
- ✅ **Etapa 03 — Domínio Pessoa com TDD** · Concluída · depende de: Etapas 01 e 02
- 🔵 **Marco arquitetural — Multi-tenancy (ADR 0003)** · Em andamento · depende de: ADR 0002
- ⚪ **Etapa 04 — Persistência com isolamento** · Não iniciada · depende de: Etapa 03 e marco
- ⚪ **Etapa 05 — Identidade e resolução de tenant** · Não iniciada · depende de: Etapa 04 e marco
- ⚪ **Etapa 06 — Casos de uso e API de Pessoas** · Não iniciada · depende de: Etapas 04 e 05
- ⚪ **Etapa 07 — Fundação do frontend** · Não iniciada · depende de: Etapa 05
- ⚪ **Etapa 08 — Funcionalidade Pessoas no frontend** · Não iniciada · depende de: Etapas 06 e 07
- ⚪ **Etapa 09 — Fechamento do módulo** · Não iniciada · depende de: Etapas 01 a 08

**Status possíveis:** ✅ Concluída · 🔵 Em andamento · 🟡 Em planejamento · ⚪ Não iniciada ·
⏸️ Bloqueada

> Os ADRs aceitos usam a numeração anterior, sem o zero (por exemplo, "Etapa 4" = Etapa 04).
> ADRs aceitos não são alterados.

---

## 5. Detalhamento das etapas

Os objetivos e entregáveis abaixo são o planejamento aprovado **no nível de etapa**. Itens
marcados como *hipótese* ou ligados a uma decisão pendente **não estão aprovados**. Os detalhes
de implementação são propostos e aprovados no início de cada etapa.

### Etapa 00 — Preparação do repositório

**Status:** ✅ Concluída em 2026-12-06. Estado publicado na `main`: `3372bf7`.

**Objetivo:** repositório versionado e configurado, com as decisões iniciais registradas.

**Dependências:** nenhuma.

**Entregáveis:**

- `.gitignore`, `.gitattributes` e `.editorconfig`.
- `global.json` (SDK .NET 10) e manifesto de ferramentas locais (`dotnet-ef`).
- README e as pastas `backend/`, `frontend/` e `docs/adr/`.
- ADRs 0001 e 0002 e o CLAUDE.md.
- Repositório versionado e publicado no GitHub.

**Definition of Done** (critérios para considerar a etapa concluída):

- [x] Árvore de trabalho limpa.
- [x] `dotnet --version` 10.0.x e `dotnet ef` funcionando pela ferramenta local.
- [x] ADRs revisados.
- [x] Histórico publicado sem dados pessoais.

---

### Etapa 01 — Requisitos e critérios de aceitação

**Status:** ✅ Concluída em 2026-12-21, com a integração da branch `etapa/01-requisitos` na
`main`. Iniciada em 2026-12-08; atividades 1.1 a 1.10 concluídas, a última em 2026-12-21.
As correções das revisões do diff e de código anteriores ao merge foram aplicadas na
própria branch.

**Objetivo:** descrever o que o módulo deve fazer e sob quais regras, de forma verificável e
sem código.

**Dependências:** Etapa 00.

**Entregáveis:**

- [`requisitos/cadastro-pessoas.md`](requisitos/cadastro-pessoas.md), com:
  - glossário;
  - requisitos classificados: RF (requisito funcional), RN (regra de negócio), RNF (requisito
    não funcional) e INV (invariante, regra que o domínio nunca pode violar);
  - critérios de aceitação no formato Dado/Quando/Então;
  - matriz de rastreabilidade, itens fora do escopo e questões em aberto.
- A resolução da PENDÊNCIA-01.

**Atividades** (planejamento aprovado em 2026-12-08):

- [x] **1.1** — Visão, fontes e glossário · Concluída em 2026-12-08
- [x] **1.2** — Pessoa: dados comuns, pessoa física e pessoa jurídica · Concluída em 2026-12-09
- [x] **1.3** — Documento: CPF e CNPJ · Concluída em 2026-12-10
- [x] **1.4** — Papéis · Concluída em 2026-12-12
- [x] **1.5** — Endereços e contatos · Concluída em 2026-12-12
- [x] **1.6** — Ciclo de vida: cadastro, edição e exclusão · Concluída em 2026-12-19
- [x] **1.7** — Consultas · Concluída em 2026-12-21
- [x] **1.8** — Requisitos não funcionais: isolamento, LGPD, concorrência e desempenho ·
  Concluída em 2026-12-21
- [x] **1.9** — Consolidação e aprovação · Concluída em 2026-12-21
- [x] **1.10** — Ajustes da revisão de código · Concluída em 2026-12-21
  - Tamanho contado com espaços nas pontas: documento (RN-14), celular e telefone (RN-07
    e RN-23).
  - Limites da foto (RN-08), das observações (RN-09) e da data de nascimento ou fundação
    (RN-06).
  - Acesso do titular aos dados de uma pessoa excluída (RF-10 e RNF-02).
  - Critérios de aceite no limite: CA-109, CA-114, CA-116, CA-137, CA-139 e CA-145.
  - Faixa das datas de admissão e de inativação (RN-18 e RN-20), incluída em 2026-12-21.

**Decisões pendentes:** nenhuma; a PENDÊNCIA-05 foi resolvida em 2026-12-21 (ver a
[seção 7](#7-decisões-pendentes)).

**Definition of Done** (aprovada em 2026-12-08):

*Levantamento de requisitos*

- [x] Todas as atividades discutidas (atividade 1.10 incluída em 2026-12-21).
- [x] Cada requisito originado de uma decisão do desenvolvedor, do material de referência ou de
  uma regra legal verificada.

*Qualidade e rastreabilidade*

- [x] Requisitos classificados e com identificador único.
- [x] Todo RF, RN e INV com ao menos um critério de aceitação.
- [x] Matriz de rastreabilidade sem lacunas.
- [x] Nenhum requisito vago, sem métrica (reaberto e resolvido em 2026-12-21, na atividade
  1.10).

*Escopo e decisões*

- [x] PENDÊNCIA-01 resolvida.
- [x] Itens fora do escopo e questões em aberto explícitos.
- [x] Nenhuma questão em aberto bloqueando as Etapas 02 e 03.

*Validação técnica*

- [x] Nenhum código criado.

*Entrega*

- [x] Documento aprovado e integrado à `main`.

---

### Etapa 02 — Esqueleto da solução

**Status:** ✅ Concluída em 2026-12-22, com a integração da branch `etapa/02-esqueleto` na
`main`. Iniciada em 2026-12-22; atividades 2.1 a 2.6 concluídas. As correções da revisão
do diff e do `/code-review` anteriores ao merge foram aplicadas na própria branch.

**Objetivo:** estrutura da solução compilando, com os projetos de teste executando.

**Dependências:** Etapa 00.

**Entregáveis** (detalhados em 2026-12-22):

- `backend/ERP.slnx`, com a estrutura `src/`, `tests/` e `src/Modules/Pessoas/`.
- `backend/Directory.Build.props`, com `EnforceCodeStyleInBuild`, `TreatWarningsAsErrors`,
  `TargetFramework`, `Nullable` e `ImplicitUsings` (PENDÊNCIA-07).
- `backend/Directory.Packages.props`, com o gerenciamento central das versões dos pacotes
  (CPM, *Central Package Management*).
- Projetos de produção, com as referências conforme o ADR 0002 (os BuildingBlocks só
  quando tiverem conteúdo):
  - `ERP.SharedKernel` criado e referenciado, ainda sem tipos: `Entity`, `Result` e
    `Error` entram na Etapa 03; `ITenantOwned` e `ISoftDeletable`, na Etapa 04, depois do
    ADR 0003;
  - `ERP.Pessoas.Domain`, `ERP.Pessoas.Application` e `ERP.Pessoas.Infrastructure`, com
    os métodos de registro no DI;
  - `ERP.Api` com controllers e health check (endpoint de verificação de saúde), sem
    OpenAPI (decisão na Etapa 06).
- Projetos de teste: `ERP.ArchitectureTests` (PENDÊNCIA-08) e `ERP.Api.Tests`. Os demais
  são criados na etapa do primeiro teste.
- Comandos de build e teste acrescentados ao CLAUDE.md e ao README.

**Atividades** (planejamento aprovado em 2026-12-22):

- [x] **2.1** — Planejamento no roteiro · Concluída em 2026-12-22
- [x] **2.2** — Solução e projetos de produção · Concluída em 2026-12-22
- [x] **2.3** — Estilo de código no build · Concluída em 2026-12-22
- [x] **2.4** — Testes de arquitetura · Concluída em 2026-12-22
- [x] **2.5** — Teste do health check · Concluída em 2026-12-22
- [x] **2.6** — Fechamento · Concluída em 2026-12-22
  - Testes de arquitetura ampliados pela revisão: ASP.NET proibido na Application e na
    Infrastructure (CA-E02-10) e projetos compartilhados fora da lista de módulos
    (CA-E02-11).

Os critérios de aceitação técnicos da etapa (CA-E02-01 a CA-E02-11) são verificados nas
atividades 2.2 a 2.6.

**Decisões pendentes:** nenhuma; a PENDÊNCIA-07 e a PENDÊNCIA-08 foram resolvidas em
2026-12-21 e 2026-12-22 (ver a [seção 7](#7-decisões-pendentes)). A PENDÊNCIA-15, surgida
na revisão da etapa, fica para a Etapa 04.

**Definition of Done** (aprovada em 2026-12-22):

- [x] `dotnet build` e `dotnet test` verdes, sem avisos.
- [x] CA-E02-01 a CA-E02-11 validados, com a evidência registrada (CA-E02-10 e CA-E02-11
  incluídos em 2026-12-22, na revisão da etapa).
- [x] Compatibilidade do ArchUnitNET com o .NET 10 e o xUnit 4 registrada (CA-E02-09).
- [x] PENDÊNCIA-07 e PENDÊNCIA-08 em "Resolvidas".
- [x] Revisão do diff e `/code-review` feitos antes do merge.
- [x] Etapa integrada à `main`.

---

### Etapa 03 — Domínio Pessoa com TDD

**Status:** ✅ Concluída em 2026-12-24, com a integração da branch
`etapa/03-dominio-pessoa` na `main`. Iniciada em 2026-12-22; atividades 3.1 a 3.8
concluídas. As correções da revisão do diff e do `/code-review` anteriores ao merge foram
aplicadas na própria branch.

**Objetivo:** um modelo de domínio cujas invariantes são garantidas por testes unitários
escritos antes do código (TDD, *Test-Driven Development*).

**Dependências:** Etapas 01 e 02.

**Entregáveis** (detalhados em 2026-12-22):

- `ERP.SharedKernel` com `Entity`, `Result` e `Error`.
- `ERP.Pessoas.Domain`, com:
  - os value objects de documento (CPF e CNPJ);
  - a entidade Pessoa, com o tipo como enum;
  - as entidades dos cinco papéis, os endereços e os contatos;
  - as operações das RN-01 a RN-29 dos requisitos que pertencem ao domínio.
- Projetos de teste `ERP.SharedKernel.Tests` e `ERP.Pessoas.Domain.Tests`.
- Teste de arquitetura do SharedKernel sem dependências.

**Decisões de modelagem** (aprovadas em 2026-12-22):

- **Papéis:** uma classe por papel, como entidade filha da Pessoa, com no máximo um de
  cada (1:0..1) e a marca de retirado (RN-29); só o Vendedor tem situação própria
  (RN-15). É a parte de domínio da PENDÊNCIA-06. Alternativas descartadas: uma coleção
  polimórfica de papéis e os dados de todos os papéis na própria Pessoa.
- **Agregado:** Pessoa sem herança, porque o tipo pode mudar (RN-24); papéis, endereços
  e contatos ficam dentro do agregado; outras pessoas são referenciadas só pelo Id. As
  regras que dependem de outras pessoas ou do banco, como a unicidade, ficam na
  Application (Etapa 06), e o domínio recebe o resultado da verificação como dado.
- **Recusas:** `Result` com uma lista de `Error`, com o primeiro erro de cada campo; cada
  operação valida antes de aplicar, e uma recusa não altera a pessoa; exceções só para
  erros de programação. A QUESTÃO-12 dos requisitos continua na Etapa 06.
- **Identidade:** Id `Guid` versão 7, gerado no domínio.
- **Data atual:** recebida como parâmetro (`DateOnly`); a Application a calcula no
  horário de Brasília (RN-06), na Etapa 06.
- **Testes:** xUnit, só com o `Assert`, sem biblioteca de asserções.
- **Rastreabilidade:** os critérios de aceitação de cada atividade são classificados no
  início dela (domínio ou outra etapa), e cada teste de domínio leva
  `[Trait("CA", "CA-NN")]`. Os critérios que dependem do banco, da Application, da API,
  da interface ou de integração ficam para as Etapas 04, 06 e 08.

**Atividades** (planejamento aprovado em 2026-12-22):

- [x] **3.1** — Planejamento no roteiro · Concluída em 2026-12-22
- [x] **3.2** — Fundações: SharedKernel, `ERP.SharedKernel.Tests` e teste de arquitetura ·
  Concluída em 2026-12-23
- [x] **3.3** — Documento: CPF e CNPJ (RN-14), com a criação do
  `ERP.Pessoas.Domain.Tests` · Concluída em 2026-12-23
- [x] **3.4** — Pessoa, dados comuns (RN-01 a RN-13, INV-01 e INV-02) · Concluída
  em 2026-12-23
- [x] **3.5** — Papéis (RN-15 a RN-20) · Concluída em 2026-12-23
- [x] **3.6** — Endereços e contatos (RN-21 a RN-23, INV-03) · Concluída em
  2026-12-24
- [x] **3.7** — Ciclo de vida (RN-24 a RN-29) · Concluída em 2026-12-24
- [x] **3.8** — Fechamento · Concluída em 2026-12-24
  - Recusa sem efeito (CA-E03-02) verificada também no Fornecedor, na Transportadora, no
    Colaborador e na restauração.
  - Correções do `/code-review`: e-mail recusado com qualquer caractere de espaço (RN-07)
    e listas de endereços e contatos protegidas contra alteração externa (INV-03).
  - QUESTÃO-14 e QUESTÃO-15 dos requisitos registradas para a Etapa 06.

O `ERP.Pessoas.Domain.Tests` passou da atividade 3.2 para a 3.3 em 2026-12-23: o executor
MTP encerra com erro quando um projeto de teste não tem nenhum teste.

Na atividade 3.3, os critérios da RN-14 que não dependem só do documento foram
encaminhados: o CA-58 para a atividade 3.4, e os CA-60 a CA-64 e o CA-279 (unicidade)
para a Etapa 06.

Na atividade 3.4, só o cadastro foi coberto; a alteração dos dados comuns entra na
atividade 3.7, com a RN-24. Os critérios das RN-01 a RN-13 que não dependem só do domínio
foram encaminhados: a parte de edição do CA-23 e o CA-24 para a atividade 3.7 e a Etapa
08; o CA-37 (pré-visualização da foto) para a Etapa 08; a RN-08 (foto: CA-34 a CA-36 e
CA-464 a CA-466) e a unicidade do e-mail (CA-66 a CA-69, CA-131 e CA-133) para a Etapa 06.

Na atividade 3.5, só o cadastro com papéis foi coberto; a inclusão de papel numa pessoa
existente, a alteração dos dados do papel, a retirada e a reinclusão, com a marca de
retirado, entram na atividade 3.7, com a RN-24 e a RN-29. O vendedor responsável chega ao
domínio como o resultado da verificação feita pela Application. Os critérios das RN-15 a
RN-20 que não dependem só do domínio foram encaminhados: os CA-82, CA-83, CA-95 e CA-328
a CA-331 para a atividade 3.7; os CA-129, CA-319, CA-321, CA-322, CA-338 a CA-345,
CA-348 e CA-349 para a atividade 3.7 e a Etapa 06; a unicidade do código de vendedor
(CA-112, CA-113, CA-127, CA-128, CA-130, CA-318 e a parte do CA-124) e os valores que os
tipos do domínio não representam (CA-101, a recusa do CA-102 e o CA-151) para a Etapa 06.

Na atividade 3.6, os endereços e os contatos entraram no cadastro e passaram a ser
incluídos, alterados e removidos um a um numa pessoa existente, com o Id gerado no
domínio; a alteração em lote (RN-24) e a troca de tipo continuam na atividade 3.7. Os
critérios das RN-21 a RN-23 que não dependem só do domínio foram encaminhados: o
CA-203 (a consulta de CNPJ preenche o endereço principal no formulário) para a Etapa
08; o CA-240 (e-mail repetido em contato de outra pessoa) para a Etapa 06, para
confirmar que a unicidade do e-mail não se estende aos contatos. A identificação do
endereço ou contato recusado no cadastro com vários deles segue com a QUESTÃO-12, na
Etapa 06. A etapa das consultas externas (RF-02 e RF-03) é a PENDÊNCIA-16.

Na atividade 3.7, a pessoa existente passou a ter os dados comuns alterados com as mesmas
regras do cadastro, inclusive a troca de tipo; ganhou a situação (ativa ou bloqueada), a
exclusão lógica e a restauração; e os papéis passaram a ser incluídos, alterados,
retirados e reincluídos, com a marca de retirado e os dados guardados. O domínio recebe
da Application o resultado das verificações que dependem de outras pessoas (clientes
vinculados ao vendedor e estado do vendedor responsável) e decide o efeito; a
autoindicação como vendedor responsável é verificada pelo próprio domínio. Os critérios
das RN-24 a RN-29 que não dependem só do domínio foram encaminhados para a Etapa 06:
a unicidade (CA-252 a CA-254, CA-287 a CA-289, CA-373, CA-301 a CA-306, CA-324, CA-326,
CA-327 e, reclassificados da atividade 3.5, CA-320 e CA-323); a localização da pessoa
(CA-255 e CA-307, com o TESTE-02, CA-256 e CA-308); a exclusão (CA-295, com o TESTE-02,
e CA-296); a operação sobre outra pessoa (CA-346 e CA-347, reclassificados da atividade
3.5); a exclusão definitiva e a transação, com a Etapa 04 (CA-309, CA-312, CA-313,
CA-365 e CA-370 a CA-372); e a ordem e o tudo ou nada da operação conjunta (CA-356,
CA-358 e CA-359). Os avisos e as confirmações do formulário foram encaminhados para a
Etapa 08 (CA-275 a CA-277, CA-292, CA-310, CA-368 e CA-369, e a parte de interface dos
CA-23, CA-24, CA-273, CA-274, CA-291 e CA-309).

Os critérios de aceitação técnicos da etapa (CA-E03-01 a CA-E03-03) são verificados nas
atividades 3.2 a 3.7. O CA-E03-01 foi validado em 2026-12-23, na atividade 3.2: a
violação descartável fez o teste de arquitetura falhar e foi removida antes do commit.
Os CA-E03-02 e CA-E03-03 foram validados em 2026-12-24, na atividade 3.8: cada operação
que altera a pessoa tem um teste de recusa sem efeito, e os 330 critérios marcados com
`Trait` existem nos requisitos e cobrem os classificados como domínio.

**Decisões pendentes:** a PENDÊNCIA-06 continua aberta para a parte do banco (Etapa 04).

**Definition of Done** (aprovada em 2026-12-22):

- [x] INV-01, INV-02 e INV-03 cobertas por testes unitários.
- [x] Critérios classificados como domínio cobertos e marcados com `Trait` (CA-E03-03).
- [x] CA-E03-01 a CA-E03-03 validados, com a evidência registrada.
- [x] `dotnet build` e `dotnet test` verdes, sem avisos.
- [x] Parte de domínio da PENDÊNCIA-06 registrada no roteiro.
- [x] Revisão do diff e `/code-review` feitos antes do merge.
- [x] Etapa integrada à `main`.

---

### Marco arquitetural — Multi-tenancy (ADR 0003)

**Status:** 🔵 Em andamento, na branch `docs/adr-0003-multitenancy`. Iniciado em
2026-12-25; atividades M.1 a M.5 concluídas.

**Objetivo:** detalhar o modelo de isolamento entre empresas **antes** de qualquer
persistência.

**Dependências:** ADR 0002.

**Entregáveis** (detalhados em 2026-12-25):

- `docs/adr/0003-multi-tenancy.md`, criado com o status *Proposta* na atividade M.2,
  completado a cada atividade e aceito na atividade M.6.
- Os testes de isolamento entre empresas (TESTE-01 a TESTE-08) formalizados no ADR; a
  [seção 6](#6-testes-de-isolamento-entre-empresas) passa a ser um link.
- A QUESTÃO-01 dos requisitos resolvida.
- A tabela de ADRs do `CLAUDE.md` atualizada.

**Insumos a formalizar** (proposta do plano inicial, PENDÊNCIA-09):

- Banco compartilhado com coluna TenantId.
- Tenant derivado apenas do token emitido pela API.
- Verificação do vínculo usuário–empresa.
- Contratos da API sem TenantId.
- Query filter e interceptor.
- Índices compostos começando por TenantId.
- Uso restrito de `IgnoreQueryFilters()`.
- A seção 7 do ADR 0002.

**Atividades** (planejamento aprovado em 2026-12-25):

- [x] **M.1** — Planejamento no roteiro · Concluída em 2026-12-25
- [x] **M.2** — Modelo de isolamento: forma de separar os dados, identificador da
  empresa, entidades com TenantId e local do cadastro da empresa · Concluída em
  2026-12-25
- [x] **M.3** — Identidade e resolução do tenant: QUESTÃO-01, origem do tenant, vínculo
  usuário–empresa e TenantId enviado pelo cliente (TESTE-04) · Concluída em 2026-12-25
- [x] **M.4** — Proteção na persistência: filtros, interceptor, índices, restrições do
  banco e exceções controladas · Concluída em 2026-12-25
- [x] **M.5** — Testes de isolamento: TESTE-01 a TESTE-08 · Concluída em 2026-12-25
- [ ] **M.6** — Fechamento: aceitação do ADR e atualização dos documentos

Os critérios de aceitação técnicos do marco (CA-M-01 a CA-M-06) são verificados nas
atividades M.2 a M.6. A revisão antes do merge é feita pelo diff e pelo procedimento de
verificação de documentos, sem `/code-review`, porque o marco não tem código.

**Decisões pendentes:** PENDÊNCIA-09.

**Definition of Done** (aprovada em 2026-12-25):

- [ ] ADR 0003 com o status *Aceita*.
- [ ] CA-M-01 a CA-M-06 validados, com a evidência registrada.
- [ ] PENDÊNCIA-09 em "Resolvidas" e QUESTÃO-01 resolvida nos requisitos.
- [ ] Documentos conferidos conforme o procedimento de verificação de documentos.
- [ ] Revisão do diff feita antes do merge.
- [ ] Marco integrado à `main`.

---

### Etapa 04 — Persistência com isolamento

**Status:** ⚪ Não iniciada.

**Objetivo:** persistir os dados do módulo no SQL Server, com o isolamento entre empresas
aplicado tanto na leitura quanto na escrita.

**Dependências:** Etapa 03 e marco arquitetural.

**Entregáveis:**

- `PessoasDbContext` (schema `pessoas`) e mapeamento Fluent API.
- Query filters nomeados: empresa e exclusão (conforme a PENDÊNCIA-04).
- Interceptor de tenant e índices.
- Busca sem acento (conforme a PENDÊNCIA-05).
- Primeira migration.
- Testes do interceptor e dos filtros.

**Decisões pendentes:** mecanismos da PENDÊNCIA-04 e da PENDÊNCIA-05.

**Validações previstas:**

- Um `PessoasDbContext` internal funciona com o `dotnet ef` e com os testes de integração
  (ADR 0002, seção 2).
- Pacotes EF Core alinhados ao `dotnet-ef` 10.0.x.
- Busca sem acento: a collation atual do servidor (`Latin1_General_CI_AS`) diferencia acentos.

**Definition of Done:**

- [ ] Migration aplicada no SQL Server local e conferida.
- [ ] Testes de integração verdes.

---

### Etapa 05 — Identidade e resolução de tenant

**Status:** ⚪ Não iniciada.

**Objetivo:** autenticar os usuários e resolver a empresa de cada requisição exclusivamente a
partir da identidade autenticada.

**Dependências:** Etapa 04 e marco arquitetural.

**Entregáveis:**

- Login com emissão de JWT (*JSON Web Token*) pela API.
- Vínculo usuário–empresa.
- Troca de empresa, **somente se** a QUESTÃO-01 dos requisitos confirmar que um usuário pode
  ter vínculo com várias empresas.
- Middleware e `ITenantContext`.

**Decisões pendentes:** depende da QUESTÃO-01 dos requisitos, resolvida no marco arquitetural.

**Definition of Done:**

- [ ] TESTE-01 e TESTE-07 passando (ver a [seção 6](#6-testes-de-isolamento-entre-empresas)).
- [ ] TESTE-05 passando, se a troca de empresa fizer parte do escopo (QUESTÃO-01).

---

### Etapa 06 — Casos de uso e API de Pessoas

**Status:** ⚪ Não iniciada.

**Objetivo:** expor pela API os casos de uso do módulo, atendendo aos critérios de aceitação da
Etapa 01 e aos testes de isolamento entre empresas.

**Dependências:** Etapas 04 e 05.

**Entregáveis:**

- Cadastro e edição (conforme a PENDÊNCIA-01).
- Consulta por id.
- Listagem com paginação e filtros (conforme a PENDÊNCIA-05).
- Exclusão (conforme a PENDÊNCIA-04).
- Erros em `ProblemDetails` (formato padrão de erro HTTP).
- Testes de integração.
- Teste de desempenho, executado ao fim da etapa (RNF-04 dos requisitos).

**Decisões pendentes:** QUESTÃO-12 dos requisitos (várias recusas na mesma operação),
junto com o formato das respostas de erro; QUESTÃO-14 (mais de um endereço principal no
cadastro) e QUESTÃO-15 (texto "ISENTO" com a isenção desmarcada), junto com o contrato da
API.

**Ponto da atividade 3.7:** no domínio, a situação não informada vale ativa; o contrato
da requisição de alteração da pessoa exige a situação, para que a omissão não desbloqueie
a pessoa. Avaliar o mesmo para os demais campos com padrão (indicador de contribuinte e
consumidor final).

**Pontos da atividade 3.8** (`/code-review` da Etapa 03):

- Alterar ou reincluir um papel substitui todos os dados dele pelos enviados, e um campo
  não enviado volta ao padrão: por exemplo, o vendedor volta a ativo e o frete padrão do
  fornecedor, a nenhum. O contrato exige os dados completos do papel, e, na reinclusão, a
  Application carrega os dados guardados (RN-29).
- Quando a restauração desfaz o vínculo com o vendedor responsável, a Application monta
  o aviso da RN-27; é ela que informa ao domínio se o vendedor ainda exerce o papel.

**Definition of Done:**

- [ ] TESTE-01 a TESTE-08 passando (o TESTE-05, se a troca de empresa fizer parte do escopo;
  ver a QUESTÃO-01).
- [ ] Critérios de aceitação da Etapa 01 cobertos, exceto os de interface (Etapa 08).

---

### Etapa 07 — Fundação do frontend

**Status:** ⚪ Não iniciada.

**Objetivo:** criar a base da aplicação Angular, com estrutura, autenticação e navegação.

**Dependências:** Etapa 05.

**Entregáveis:**

- Projeto Angular `erp-web` em `frontend/`, criado via `npx`, com a versão major fixada.
- Estrutura core/shared/features.
- Login.
- Interceptor que anexa o token (e nunca a empresa).
- Guards e layout.

**Decisões pendentes:** PENDÊNCIA-10, PENDÊNCIA-11 e PENDÊNCIA-12.

**Definition of Done:**

- [ ] `ng build` e `npm test` verdes.

---

### Etapa 08 — Funcionalidade Pessoas no frontend

**Status:** ⚪ Não iniciada.

**Objetivo:** implementar no frontend os fluxos do Cadastro de Pessoas definidos na Etapa 01.

**Dependências:** Etapas 06 e 07.

**Entregáveis:**

- Telas de cadastro, edição, listagem com paginação e filtros, e exclusão com confirmação,
  conforme os requisitos da Etapa 01.
- Testes de componentes e serviços com Vitest.

A forma do formulário depende da PENDÊNCIA-01, da DECISÃO-01 e das RN-15 a RN-23 dos requisitos.

**Definition of Done:**

- [ ] `ng build` e `npm test` verdes.
- [ ] Critérios de aceitação de interface cobertos.

---

### Etapa 09 — Fechamento do módulo

**Status:** ⚪ Não iniciada.

**Objetivo:** revisar, validar de ponta a ponta e encerrar formalmente o módulo Cadastro de
Pessoas.

**Dependências:** Etapas 01 a 08.

**Entregáveis:**

- Revisão final (`/code-review` e `/security-review`).
- Testes de ponta a ponta do fluxo principal.
- Nova medição de desempenho (RNF-04 dos requisitos).
- ADRs atualizados.
- Definition of Done do módulo.

**Definition of Done:**

- [ ] Suíte de isolamento passando.
- [ ] Build e testes verdes.
- [ ] Só então se discute o próximo módulo.

---

## 6. Testes de isolamento entre empresas

Cenários previstos no plano inicial. Serão formalizados no ADR 0003; a partir daí, esta seção
passa a ser um link.

### TESTE-01 — Autenticação obrigatória

- **Quando** a requisição não tem token, **então** a resposta é **401**.
- **Quando** o token tem assinatura inválida ou está expirado, **então** a resposta é **401**.
- **Quando** o token não tem empresa, **então** a resposta é **403**.

### TESTE-02 — Acesso a uma pessoa de outra empresa

- **Dado** uma pessoa cadastrada na empresa A
- **Quando** a empresa B faz GET, PUT ou DELETE nessa pessoa pelo id
- **Então** a resposta é **404**, e o registro continua intacto.

### TESTE-03 — Listagem isolada

- **Dado** pessoas cadastradas na empresa A
- **Quando** a empresa B lista pessoas, com filtros, em todas as páginas
- **Então** nenhum registro da empresa A aparece.

### TESTE-04 — Empresa enviada pelo cliente

- **Dado** um usuário autenticado
- **Quando** a requisição traz o TenantId de outra empresa no body ou no header `X-Tenant-Id`
- **Então** o cliente **nunca** determina a empresa usada pela aplicação.

**Garantia obrigatória.** Se a requisição é **rejeitada** ou se o valor é **ignorado** (e a
gravação ocorre na empresa do token) é uma decisão pendente do ADR 0003 (PENDÊNCIA-09).

### TESTE-05 — Troca para uma empresa sem vínculo

- **Quando** o usuário pede a troca para uma empresa com a qual não tem vínculo
- **Então** a resposta é **403**.

Aplicável somente se a troca de empresa existir, o que depende da QUESTÃO-01 dos requisitos.

### TESTE-06 — Documento repetido

- **Quando** o mesmo documento é cadastrado em empresas diferentes, **então** é aceito.
- **Quando** o documento se repete na mesma empresa, **então** é rejeitado.

Regra definida na RN-14 dos requisitos (QUESTÃO-02 resolvida em 2026-12-10).

### TESTE-07 — Proteção na gravação

- **Quando** há tentativa de alterar o TenantId ou de alterar uma entidade de outra empresa
- **Então** o interceptor lança uma exceção.

### TESTE-08 — Uso restrito de `IgnoreQueryFilters()`

- **Então** um teste de arquitetura garante que não há `IgnoreQueryFilters()` fora da lista
  permitida.

---

## 7. Decisões pendentes

**Nenhum item desta seção é uma decisão aprovada.** Quando tomada, a decisão sai daqui e é
registrada:

- num **ADR**, se atender aos critérios do
  [ADR 0001](adr/0001-registrar-decisoes-arquiteturais.md): é difícil de reverter, afeta mais
  de um módulo ou camada, ou alguém provavelmente vai perguntar "por que foi feito assim?";
- caso contrário, no documento da etapa correspondente (por exemplo, nos requisitos).

### Etapas 03 e 04 — Domínio e persistência

**PENDÊNCIA-06 — Representação dos papéis no domínio e no banco**

- **Descrição:** como os papéis aparecem nas classes e nas tabelas.
- **Resolução:** Etapas 03 e 04. A parte de domínio foi decidida em 2026-12-22 (ver
  "Decisões de modelagem" da Etapa 03); falta a parte do banco, na Etapa 04.
- **Hipótese:** uma tabela por papel, com relação 1:0..1 com a pessoa.

**PENDÊNCIA-15 — Robustez da varredura de `IgnoreQueryFilters()`**

- **Descrição:** a varredura do teste de arquitetura procura o texto exato
  `IgnoreQueryFilters(`. Não detecta variações de formatação (espaço antes do parêntese ou
  chamada quebrada em duas linhas), e a lista permitida compara os caminhos diferenciando
  maiúsculas de minúsculas.
- **Resolução:** Etapa 04, junto com o TESTE-08, quando surgir o primeiro uso real.
- **Origem:** `/code-review` da Etapa 02, em 2026-12-22.

### Marco arquitetural — Multi-tenancy

**PENDÊNCIA-09 — Modelo detalhado de multi-tenancy**

- **Descrição:** o modelo de isolamento entre empresas.
- **Resolução:** marco arquitetural (ADR 0003).
- **Inclui:** os insumos listados no marco; a decisão de rejeitar ou ignorar um TenantId enviado
  pelo cliente (TESTE-04); e a QUESTÃO-01 dos requisitos (usuário com uma ou várias empresas).

### Etapas 06 e 08 — API e frontend

**PENDÊNCIA-16 — Etapa das consultas externas (RF-02 e RF-03)**

- **Descrição:** a consulta de CNPJ (RF-02) e a busca por CEP (RF-03, CA-204 a CA-216)
  usam serviços externos e só preenchem o formulário; falta definir se o serviço é
  chamado pelo frontend ou pela API e, com isso, em que etapa os critérios são cobertos.
- **Resolução:** antes da Etapa 06.
- **Hipótese:** Etapa 08, com a chamada feita pelo frontend.
- **Origem:** classificação dos critérios da atividade 3.6, em 2026-12-24.

### Etapa 07 — Frontend

**PENDÊNCIA-10 — Biblioteca de componentes de interface**

- **Resolução:** Etapa 07.
- **Alternativas:** Angular Material ou PrimeNG.

**PENDÊNCIA-11 — Configuração do frontend**

- **Descrição:** destino do `.editorconfig` gerado pelo `ng new`; configuração de Prettier e
  ESLint.
- **Resolução:** Etapa 07.

**PENDÊNCIA-12 — Versão do Angular**

- **Descrição:** confirmar que o Angular 22 continua sendo a versão ativa.
- **Resolução:** Etapa 07.

### Revisão da metodologia de trabalho

**PENDÊNCIA-14 — Skills e biblioteca de prompts reutilizáveis**

- **Descrição:** avaliar, em conjunto, se os procedimentos de [`processo/`](processo/) devem
  ser oferecidos também como Skills do Claude Code e se vale manter uma biblioteca de
  modelos de prompt para iniciar, verificar e fechar atividades.
- **Resolução:** avaliação posterior, em decisão separada.

### Adiadas

**PENDÊNCIA-13 — Row-Level Security do SQL Server**

- **Descrição:** RLS (segurança por linha no banco) como defesa adicional.
- **Resolução:** adiada; só com ADR próprio.

### Resolvidas

- **PENDÊNCIA-02 — Cadastro único de pessoa com papéis:** resolvida em 2026-12-08 pela
  DECISÃO-01 dos [requisitos](requisitos/cadastro-pessoas.md).
- **PENDÊNCIA-03 — Papéis e seus dados:** resolvida em 2026-12-12 pelas RN-15 a RN-20 dos
  [requisitos](requisitos/cadastro-pessoas.md); a hipótese dos cinco papéis foi confirmada.
- **PENDÊNCIA-01 — Comandos de cadastro e edição:** resolvida em 2026-12-14 com base na
  RN-24 dos [requisitos](requisitos/cadastro-pessoas.md): dois comandos, cadastrar e
  alterar, com as regras compartilhadas. As regras são as mesmas, mas a alteração identifica
  a pessoa e tem pré-condições próprias: pessoa existente, da mesma empresa e não excluída.
  Alternativas descartadas: um comando único "salvar" e adiar a decisão para a Etapa 03.
- **PENDÊNCIA-04 — Exclusão de pessoa:** resolvida em 2026-12-14 pelas RN-26 a RN-28 dos
  [requisitos](requisitos/cadastro-pessoas.md); a hipótese da exclusão lógica foi
  confirmada e complementada pela restauração e pela exclusão definitiva. O mecanismo
  técnico continua na Etapa 04.
- **PENDÊNCIA-05 — Filtros, ordenação, paginação e busca sem acento:** resolvida em
  2026-12-21 pelos RF-04 a RF-10 dos [requisitos](requisitos/cadastro-pessoas.md):
  filtros pelo RF-05 e pelo RF-07; busca sem acento pelo RF-06; ordenação pelo RF-09;
  paginação pelo RF-08, por número de página e com tamanho fixo de 10. Como o usuário não
  escolhe o tamanho, não há tamanho máximo no requisito. Um eventual limite técnico da API
  fica para a Etapa 06, e o mecanismo (offset ou outro) para a Etapa 04.
- **PENDÊNCIA-08 — Biblioteca dos testes de arquitetura:** resolvida em 2026-12-21:
  ArchUnitNET para as regras de dependência e de visibilidade da seção 5 do
  [ADR 0002](adr/0002-monolito-modular.md), e código próprio para a varredura de
  `IgnoreQueryFilters()`. É a alternativa que analisa também o corpo dos métodos e segue
  mantida. Alternativas descartadas: NetArchTest.Rules (sem versão nova desde 2021) e
  testes próprios via reflection (não enxergam o corpo dos métodos). A compatibilidade
  com o .NET 10 e o xUnit 4 foi confirmada em 2026-12-22, na atividade 2.4, com a
  extensão xUnitV3 do ArchUnitNET. O xUnit 4 exige o executor
  Microsoft.Testing.Platform (MTP), que substitui o VSTest e está configurado no
  `global.json`.
- **PENDÊNCIA-07 — Estilo de código no build:** resolvida em 2026-12-22:
  `EnforceCodeStyleInBuild` e `TreatWarningsAsErrors` ativados no
  `backend/Directory.Build.props`, que concentra também a configuração comum dos
  projetos. A precedência das regras de nome foi validada na atividade 2.3, com código
  descartável: a regra de constantes prevalece sobre a de campos privados, e o
  `.editorconfig` não precisou de regra adicional.

---

## 8. Verificação contínua

Uma etapa só é concluída com o build e os testes verdes em **todos os projetos que existirem
naquele momento**:

- **Backend**, a partir da Etapa 02: `dotnet build` e `dotnet test`.
- **Frontend**, só depois de o projeto ser criado na Etapa 07: `ng build` e `npm test`.

Antes de existirem projetos (Etapas 00 e 01), não há build nem testes a executar.

---

## 9. Como manter este roteiro

### Quando atualizar

Na mesma branch da mudança que motivou a atualização, quando:

1. uma etapa, atividade ou marco muda de status (registrar a data);
2. o escopo, a ordem, os entregáveis ou os critérios de uma etapa mudam;
3. uma decisão pendente é tomada: ela vai para "Resolvidas", com o link para o ADR ou documento;
4. surge uma nova decisão pendente, ou um ADR é aceito ou substituído;
5. o ponto de retomada muda.

### O que não registrar

- O conteúdo de ADRs e de requisitos (só links).
- O hash do commit ou do merge que contém a própria atualização. Seria uma referência
  circular, porque o hash só existe depois do commit. Identificar a mudança pela data e pelo
  nome da branch.
- Logs de execução, caminhos locais, dados pessoais ou credenciais.

### Status na `main`

A `main` mostra apenas o que já foi integrado. Uma etapa em andamento aparece como
"Em andamento" na própria branch até o merge.

---

## 10. Revisão da metodologia de trabalho

Revisão do método de trabalho com apoio de IA (Engenharia de Prompt, Engenharia de Contexto
e configuração do Claude Code), feita antes da atividade 1.7 da Etapa 01. Não altera as
etapas nem o escopo do módulo. Cada entrega começa somente com aprovação explícita.

- ✅ **Entrega A — Engenharia de Contexto** · Concluída em 2026-12-19 · responsabilidade de
  cada arquivo, fonte única das regras e hierarquia das instruções no `CLAUDE.md`
- ✅ **Entrega B — Procedimentos reutilizáveis** · Concluída em 2026-12-19 · procedimentos
  de requisitos, verificação de documentos e fechamento de atividade em
  [`processo/`](processo/)
- ✅ **Entrega C — Gerenciamento de sessões** · Concluída em 2026-12-20 · procedimento de
  gerenciamento de sessões em [`processo/`](processo/), com abertura, retomada,
  encerramento, precedência das fontes e registro imediato das aprovações; uma sessão por
  atividade ou entrega, com nome definido por `/rename`; rascunho de trabalho num local
  durável, fora do repositório
- ✅ **Entrega D — Configuração do Claude Code** · Concluída em 2026-12-21 · permissões
  de projeto versionadas em `.claude/settings.json`, com as regras pessoais no arquivo
  local; status line e retenção padrão dos históricos na configuração pessoal; escolha do
  modelo e do esforço e acompanhamento do consumo no procedimento de gerenciamento de
  sessões; uso das ferramentas dedicadas no `CLAUDE.md`
- ✅ **Entrega E — Validação final** · Concluída em 2026-12-21 · modelos de abertura e de
  retomada no procedimento de gerenciamento de sessões; validação final das entregas;
  consolidação das melhorias aplicadas em [`metodologia.md`](metodologia.md)

### Melhorias previstas

- **Sem entrega definida:** [PENDÊNCIA-14](#7-decisões-pendentes).
