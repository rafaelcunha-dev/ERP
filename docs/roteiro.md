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
- **Última etapa concluída:** Etapa 07 — Fundação do frontend
- **Etapa atual:** Etapa 08 — Funcionalidade Pessoas no frontend, em andamento
- **Progresso geral:** 8 de 10 etapas concluídas; marco arquitetural concluído
- **Próxima atividade:** 8.4 — Cliente da API e listagem
- **Último trabalho documental:** reorganização dos requisitos no molde
  Dado / Quando / Então (ver a seção 2 de
  [`requisitos/cadastro-pessoas.md`](requisitos/cadastro-pessoas.md)), concluída em
  2027-01-01, com todas as regras do Cadastro de Pessoas e da identidade
- **Bloqueios:** nenhum
- **Pré-condição:** cada atividade começa somente com aprovação explícita do desenvolvedor
- **Última atualização:** 2027-01-02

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
- ✅ **Marco arquitetural — Multi-tenancy (ADR 0003)** · Concluído · depende de: ADR 0002
- ✅ **Etapa 04 — Persistência com isolamento** · Concluída · depende de: Etapa 03 e marco
- ✅ **Etapa 05 — Identidade e resolução de tenant** · Concluída · depende de: Etapa 04 e marco
- ✅ **Etapa 06 — Casos de uso e API de Pessoas** · Concluída · depende de: Etapas 04 e 05
- ✅ **Etapa 07 — Fundação do frontend** · Concluída · depende de: Etapa 05
- 🔵 **Etapa 08 — Funcionalidade Pessoas no frontend** · Em andamento · depende de: Etapas 06 e 07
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

**Status:** ✅ Concluído em 2026-12-25, com a integração da branch
`docs/adr-0003-multitenancy` na `main`. Iniciado em 2026-12-25; atividades M.1 a M.6
concluídas.

**Objetivo:** detalhar o modelo de isolamento entre empresas **antes** de qualquer
persistência.

**Dependências:** ADR 0002.

**Entregáveis** (detalhados em 2026-12-25):

- `docs/adr/0003-multi-tenancy.md`, criado com o status *Proposta* na atividade M.2,
  completado a cada atividade e aceito na atividade M.6.
- Os testes de isolamento entre empresas (TESTE-01 a TESTE-10) formalizados no ADR; a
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
- [x] **M.5** — Testes de isolamento: TESTE-01 a TESTE-08, com a inclusão do TESTE-09 e
  do TESTE-10 · Concluída em 2026-12-25
- [x] **M.6** — Fechamento: aceitação do ADR e atualização dos documentos · Concluída
  em 2026-12-25

Os critérios de aceitação técnicos do marco (CA-M-01 a CA-M-06) são verificados nas
atividades M.2 a M.6. A revisão antes do merge é feita pelo diff e pelo procedimento de
verificação de documentos, sem `/code-review`, porque o marco não tem código.

**Decisões pendentes:** nenhuma; a PENDÊNCIA-09 foi resolvida em 2026-12-25 (ver a
[seção 7](#7-decisões-pendentes)).

**Definition of Done** (aprovada em 2026-12-25):

- [x] ADR 0003 com o status *Aceita*.
- [x] CA-M-01 a CA-M-06 validados, com a evidência registrada.
- [x] PENDÊNCIA-09 em "Resolvidas" e QUESTÃO-01 resolvida nos requisitos.
- [x] Documentos conferidos conforme o procedimento de verificação de documentos.
- [x] Revisão do diff feita antes do merge.
- [x] Marco integrado à `main`.

---

### Etapa 04 — Persistência com isolamento

**Status:** ✅ Concluída em 2026-12-27, com a integração da branch
`etapa/04-persistencia-isolamento` na `main`. Iniciada em 2026-12-25; atividades 4.1 a
4.7 concluídas. As correções do `/code-review` anteriores ao merge foram aplicadas na
própria branch.

**Objetivo:** persistir os dados do módulo no SQL Server, com o isolamento entre empresas
aplicado tanto na leitura quanto na escrita.

**Dependências:** Etapa 03 e marco arquitetural.

**Entregáveis** (detalhados em 2026-12-25):

- `ITenantOwned` e `ISoftDeletable` no `ERP.SharedKernel`.
- `ERP.BuildingBlocks.Application`, com `ITenantContext`; o `PagedResult` entra na
  Etapa 06, que o consome.
- `ERP.BuildingBlocks.Infrastructure`, com o helper dos filtros nomeados (empresa e
  exclusão) e o interceptor de gravação.
- `PessoasDbContext` `internal sealed` (schema `pessoas`), com o mapeamento Fluent API do
  agregado Pessoa.
- Primeira migration, aplicada no SQL Server local.
- Projeto `ERP.BuildingBlocks.Infrastructure.Tests` e testes de integração do módulo no
  LocalDB.
- TESTE-07 a TESTE-10 do [ADR 0003](adr/0003-multi-tenancy.md) (seção 4); o TESTE-08
  substitui a varredura atual de `IgnoreQueryFilters()`.

**Decisões técnicas** (aprovadas em 2026-12-25):

- **Banco dos testes:** LocalDB, com um banco criado pelos testes a cada execução; cada
  teste usa empresas novas, sem limpeza entre testes. Descartados: EF InMemory e SQLite
  (não reproduzem o SQL Server), Testcontainers (sem Docker) e transação revertida por
  teste.
- **Papéis:** uma tabela por papel, com o próprio `Id`, FK composta
  `(TenantId, PessoaId)` e índice único `(TenantId, PessoaId)` (1:0..1). É a parte de
  banco da PENDÊNCIA-06.
- **Busca e ordenação:** collation `Latin1_General_100_CI_AI` só nas colunas de nome e
  nome fantasia; desempate pelo `Id`; paginação por offset. É o mecanismo da
  PENDÊNCIA-05; o desempenho (RNF-04) é medido na Etapa 06. Desde a atividade 6.10, a
  busca compara o termo com um texto de busca gravado com a pessoa, já sem maiúsculas e
  sem acentos, numa coluna de collation binária; a ordenação continua pela collation do
  nome.
- **Exclusão:** filtro nomeado sobre a marca de excluída, sem interceptor de exclusão
  lógica; a exclusão definitiva remove a pessoa com cascata nos papéis, endereços e
  contatos; a referência ao vendedor responsável fica sem cascata e é limpa pela própria
  operação, porque a FK composta não admite `SET NULL`; índices únicos filtrados por
  pessoa não excluída. É o mecanismo da PENDÊNCIA-04, registrado no
  [ADR 0004](adr/0004-exclusao-logica-sem-interceptor.md), que substitui em parte o
  ADR 0002.
- **Conflito de edição (RNF-03):** `rowversion` na pessoa; qualquer alteração no
  agregado atualiza a linha da pessoa. O envio da versão pela API fica para a Etapa 06.
- **Código de vendedor (RN-18):** cópia da marca de exclusão da pessoa na tabela do
  Vendedor, mantida pelo `PessoasDbContext`, com índice único filtrado. Descartada: view
  indexada.
- **Exceções controladas:** varredura com Roslyn para as chamadas e os seus argumentos,
  e ArchUnitNET para ADO.NET e Dapper; `ExecuteUpdate` e `ExecuteDelete` proibidos fora
  da lista permitida em qualquer entidade. Resolve a PENDÊNCIA-15.
- **Chave clusterizada:** `Id` como chave primária não clusterizada; a pessoa é
  clusterizada por `(TenantId, Id)` e as tabelas filhas por `(TenantId, PessoaId, Id)`.

**Atividades** (planejamento aprovado em 2026-12-25):

- [x] **4.1** — Planejamento no roteiro · Concluída em 2026-12-25
- [x] **4.2** — Fundações do isolamento: marcadores, BuildingBlocks, alinhamento dos
  pacotes e banco dos testes · Concluída em 2026-12-26
  - Classe base `TenantDbContext`, que aplica os filtros nomeados e registra o
    interceptor; os DbContexts dos módulos herdam dela.
  - Testes de arquitetura: BuildingBlocks fora da regra de visibilidade e proibidos de
    depender dos módulos.
  - ADR 0004 (exclusão lógica sem interceptor) aceito durante a atividade.
- [x] **4.3** — Validações obrigatórias do ADR 0003 (seção 3.6), TESTE-07 e TESTE-09 ·
  Concluída em 2026-12-26
  - Os seis comportamentos da seção 3.6 se confirmaram no LocalDB, sem regra revista.
  - TESTE-07: na entidade raiz, o `TenantId` faz parte da chave alternativa, e o EF Core
    recusa a troca antes do interceptor; nas entidades filhas, quem recusa é o
    interceptor. A garantia do ADR (exceção, nada gravado) vale nos dois casos.
  - TESTE-09: sem empresa, a consulta, o `ExecuteUpdate`, o `ExecuteDelete` e a gravação
    lançam exceção sem abrir conexão com o banco.
- [x] **4.4** — Exceções controladas: TESTE-08 (PENDÊNCIA-15) · Concluída em 2026-12-26
  - Varredura sintática com o Roslyn sobre `backend/src`, no lugar da busca por texto:
    `IgnoreQueryFilters` passa só com uma coleção que cita filtros diferentes do de
    empresa; SQL bruto, `ExecuteUpdate` e `ExecuteDelete` só na lista permitida. A forma
    sem argumentos e a que cita o filtro de empresa não são liberadas nem pela lista.
  - ArchUnitNET: os tipos de produção não dependem de `System.Data`,
    `Microsoft.Data.SqlClient` nem `Dapper` fora da lista permitida.
  - Listas permitidas vazias; as variações de formatação e a lista permitida ficam
    cobertas por testes permanentes com trechos de código.
- [x] **4.5** — Mapeamento do Cadastro de Pessoas · Concluída em 2026-12-27
  - `PessoasDbContext` `internal sealed` no schema `pessoas`, com a pessoa, os cinco
    papéis, o endereço e o contato; a alteração de qualquer parte muda a versão da pessoa,
    e a marca de exclusão da pessoa é copiada para o Vendedor.
  - `TenantDbContext` corrigido para não transformar em entidade um tipo mapeado como
    coluna, como o documento.
  - Projeto `ERP.Pessoas.Infrastructure.Tests`, com o banco LocalDB criado a partir do
    modelo e todo aviso do EF Core tratado como erro.
  - Regra de visibilidade da Infrastructure passou a exigir tipos encontrados.
  - A ordem do `Guid` versão 7 no SQL Server gerou a PENDÊNCIA-17, e a exclusão
    definitiva, um ponto para a Etapa 06.
- [x] **4.6** — Primeira migration e TESTE-10 · Concluída em 2026-12-27
  - Fábrica de design-time `internal` no `ERP.Pessoas.Infrastructure`, que também serve
    de projeto de inicialização do `dotnet ef`; a connection string vai só no comando. O
    `PessoasDbContext` continua `internal`, sem exceção ao ADR 0002, seção 2.
  - Migration inicial aplicada no banco local `ERP` e conferida pelo catálogo do SQL
    Server.
  - Histórico das migrations no schema `pessoas`: o padrão do EF Core é o `dbo`, mesmo
    com o schema padrão do contexto, e a opção entra em toda criação do contexto.
  - Testes do módulo sobre o banco criado pela migration: uma mudança no modelo sem
    migration faz os testes falharem.
  - Migrations geradas fora das regras de estilo e, por serem `public`, fora da regra de
    visibilidade, só para as classes que herdam de `Migration`.
  - TESTE-10: as oito FKs compostas recusam a referência a uma pessoa de outra empresa.
- [x] **4.7** — Fechamento · Concluída em 2026-12-27
  - Correções do `/code-review`: o EF Core não limpa mais, em silêncio, a referência ao
    vendedor responsável de um cliente rastreado (`ClientNoAction`); o modelo é recusado
    quando um tipo derivado tem um marcador de isolamento que a raiz não tem.
  - Varredura das exceções controladas: o filtro citado por texto e a forma estática sem
    filtros não são liberados nem pela lista permitida, e o `MigrationBuilder.Sql` passa a
    ser vigiado.
  - Segunda migration: collation `Latin1_General_100_CI_AS` no e-mail e no código de
    vendedor, cuja unicidade sem diferença de caixa (RN-07 e RN-18) deixa de depender da
    collation padrão do banco.

Os critérios de aceitação técnicos da etapa (CA-E04-01 a CA-E04-13) são verificados nas
atividades 4.2 a 4.6. Eles incluem as validações previstas no plano inicial: pacotes
alinhados ao `dotnet-ef` (CA-E04-01), seção 3.6 do ADR 0003 antes da migration
(CA-E04-02), collation da busca sem acento (CA-E04-07) e `PessoasDbContext` `internal`
com o `dotnet ef` (CA-E04-11, ADR 0002, seção 2). O CA-E04-01 foi validado em
2026-12-25, na atividade 4.2: o `dotnet-ef` do manifesto e os pacotes do EF Core estão
na versão 10.0.16. Os CA-E04-02 a CA-E04-04 foram validados em 2026-12-26, na atividade
4.3, com testes de integração no projeto `ERP.BuildingBlocks.Infrastructure.Tests`. O
CA-E04-13 foi revisto e validado em 2026-12-26, na atividade 4.4: as variações passaram a
ser testes permanentes no `ERP.ArchitectureTests`, e só a regra de ADO.NET foi
comprovada com código descartável. Os CA-E04-05 a CA-E04-10 foram validados em
2026-12-27, na atividade 4.5, com testes de integração no projeto
`ERP.Pessoas.Infrastructure.Tests`; cada um foi comprovado com uma alteração descartável
que fez o teste falhar. Os CA-E04-11 e CA-E04-12 foram validados em 2026-12-27, na
atividade 4.6: o `dotnet ef` gerou e aplicou a migration com o contexto `internal`, o
schema aplicado conferiu com as decisões técnicas da etapa, e os testes de integração do
módulo passaram a rodar sobre o banco criado pela migration, com testes que comprovam as
migrations aplicadas e o histórico no schema do módulo. Na atividade 4.7, as correções
do `/code-review` acrescentaram testes aos CA-E04-09, CA-E04-10 e CA-E04-13, e cada teste
novo foi comprovado falhando sem a correção.

Se um comportamento da seção 3.6 não se confirmar, a regra é revista e registrada antes
da migration; a mudança de uma regra do ADR 0003 é feita por um novo ADR.

Os testes da Etapa 04 não marcam `Trait` de critérios dos requisitos: os CA-309,
CA-312, CA-313, CA-365 e CA-370 a CA-372 continuam na Etapa 06, que os cobre por
inteiro; a Etapa 04 garante a parte de banco de que eles dependem.

**Fora da etapa:** o registro do `PessoasDbContext` no DI (depende do `ITenantContext`
da Etapa 05), os repositórios e as consultas (Etapa 06) e a regra entre pessoas da RN-16
sob operações simultâneas (Etapa 06).

**Decisões pendentes:** a parte de banco da PENDÊNCIA-06 e a PENDÊNCIA-15, decididas em
2026-12-25, estão em "Resolvidas". A PENDÊNCIA-17, surgida na atividade 4.5, fica para a
Etapa 06.

**Definition of Done** (aprovada em 2026-12-25):

- [x] `dotnet build` e `dotnet test` verdes, sem avisos.
- [x] Validações da seção 3.6 comprovadas antes da migration, com os desvios registrados.
- [x] TESTE-07 a TESTE-10 passando (ADR 0003, seção 4).
- [x] CA-E04-01 a CA-E04-13 validados, com a evidência registrada.
- [x] Migration aplicada no SQL Server local e conferida.
- [x] PENDÊNCIA-06 e PENDÊNCIA-15 em "Resolvidas"; mecanismos das PENDÊNCIA-04 e
  PENDÊNCIA-05 registrados.
- [x] Resultado do ponto do ADR 0002, seção 2, registrado.
- [x] Revisão do diff e `/code-review` feitos antes do merge.
- [x] Etapa integrada à `main`.

---

### Etapa 05 — Identidade e resolução de tenant

**Status:** ✅ Concluída em 2026-12-29, com a integração da branch
`etapa/05-identidade-tenant` na `main`. Iniciada em 2026-12-27; atividades 5.1 a 5.9
concluídas. As correções do `/code-review` anteriores ao merge foram aplicadas na própria
branch.

**Objetivo:** autenticar os usuários e resolver a empresa de cada requisição exclusivamente a
partir da identidade autenticada.

**Dependências:** Etapa 04 e marco arquitetural.

**Entregáveis** (detalhados em 2026-12-27):

- `requisitos/identidade.md`, com os requisitos de empresas, usuários, login, renovação
  e saída.
- ADR 0005 — Identidade e autenticação.
- Módulo de plataforma `Identidade` (`ERP.Identidade.Domain`, `ERP.Identidade.Application`
  e `ERP.Identidade.Infrastructure`), em `backend/src/Modules/Identidade/`, com o schema
  `identidade` e a primeira migration do módulo.
- Login, renovação e saída, com emissão de JWT (*JSON Web Token*) pela API.
- Cadastro de empresas e usuários, com uma empresa por usuário (ADR 0003, seções 1.4 e
  2), por comando de administração.
- Autenticação na Api (middleware do JwtBearer) e a implementação do `ITenantContext` (a
  interface é da atividade 4.2), com o registro do `PessoasDbContext` no DI.

**Decisões técnicas** (aprovadas em 2026-12-27; as arquiteturais passam ao ADR 0005 na
atividade 5.3):

- **Login sem empresa no contexto:** empresa e usuário são tabelas de plataforma, fora do
  mecanismo de isolamento (sem `ITenantOwned`), e o identificador de login é único no
  sistema. Descartados: CNPJ no login (a empresa viria do cliente) e a busca do login
  desligando o filtro de empresa (proibida pelo ADR 0003, seção 3.5).
- **Regras de negócio:** nos requisitos da identidade, com o procedimento de requisitos;
  as permissões continuam fora (DECISÃO-03 dos requisitos do Cadastro de Pessoas).
- **Projetos:** módulo de plataforma `Identidade`, com as três camadas dos módulos e o
  `IdentidadeDbContext` sem herdar do `TenantDbContext`. Descartados: projeto único sem
  camadas e identidade dentro da Api.
- **Senha:** `PasswordHasher<T>` (PBKDF2 com HMAC-SHA512, 210.000 iterações) na
  Infrastructure da Identidade, com exceção na regra de arquitetura só para o namespace
  `Microsoft.AspNetCore.Identity` nesse projeto. Descartados: PBKDF2 com formato próprio,
  Argon2id por pacote da comunidade e o ASP.NET Core Identity completo.
- **Token:** emissão com o `JsonWebTokenHandler` na Infrastructure da Identidade, atrás
  de uma porta da Application; validação com o JwtBearer na Api; HS256 com chave de pelo
  menos 256 bits; política padrão que exige token em todo endpoint e política da empresa
  (claim ausente ou inválido: 403). Descartados: assinatura assimétrica e emissão na Api.
- **Chave de assinatura:** fora do repositório (user-secrets no desenvolvimento, variável
  de ambiente nos demais ambientes e chave gerada nos testes); a Api não inicia sem ela.
  Descartados: chave no `appsettings.Development.json` e cofre de segredos na nuvem.
- **Prazo e renovação:** token de acesso de 15 minutos; token de renovação rotativo,
  guardado como hash, válido por até 12 horas, que confere de novo o usuário e a empresa
  a cada renovação; a saída revoga o token de renovação; sem bloqueio imediato.
  Descartados: token longo sem renovação, renovação só na Etapa 07 e bloqueio imediato.
- **Cadastro de empresas e usuários:** comando de administração na própria Api, sem
  endpoint HTTP, até existirem permissões. Descartados: console separado, endpoint com
  chave administrativa e seed.
- **TESTE-01:** comprovado com um endpoint só de teste, sob a política padrão; estendido
  aos endpoints de Pessoas na Etapa 06.
- **Rastreabilidade:** os testes dos requisitos da identidade marcam `Trait` com o
  prefixo de critério definido na atividade 5.2; os testes técnicos se apoiam nos
  CA-E05, sem `Trait`.
- **Comprovação:** todo teste novo é comprovado falhando com uma alteração descartável,
  desfeita antes do commit.

**Atividades** (planejamento aprovado em 2026-12-27):

- [x] **5.1** — Planejamento no roteiro · Concluída em 2026-12-27
- [x] **5.2** — Requisitos da identidade · Concluída em 2026-12-27
- [x] **5.3** — ADR 0005 (Identidade e autenticação), com o status *Proposta* ·
  Concluída em 2026-12-27
- [x] **5.4** — Domínio da Identidade com TDD · Concluída em 2026-12-28
- [x] **5.5** — Persistência da Identidade e primeira migration do módulo, com o ADR 0005
  aceito antes dela · Concluída em 2026-12-28
- [x] **5.6** — Login, renovação e saída · Concluída em 2026-12-28
- [x] **5.7** — Autenticação na Api e `ITenantContext` · Concluída em 2026-12-28
- [x] **5.8** — Comando de administração · Concluída em 2026-12-29
- [x] **5.9** — Fechamento · Concluída em 2026-12-29

Os critérios de aceitação técnicos da etapa (CA-E05-01 a CA-E05-15) são verificados nas
atividades 5.4 a 5.8. O CA-E05-01 foi validado em 2026-12-27, na atividade 5.4: os testes
de arquitetura reconhecem o módulo `Identidade`, conferem a lista exata de módulos e
aplicam a ele as regras de camadas, de visibilidade e de fronteira entre módulos; um tipo
descartável do Cadastro de Pessoas que usava um tipo da Identidade fez o teste de
fronteira falhar e foi removido antes do commit. O CA-E05-03 e o CA-E05-05 foram validados
em 2026-12-28, na atividade 5.5: os testes de integração da Identidade rodam sobre o banco
criado pela migration e conferem no modelo e no catálogo do SQL Server o contexto fora do
isolamento, o schema `identidade` (inclusive o histórico das migrations), as chaves, as
FKs e os índices únicos; a migration foi aplicada e conferida no SQL Server local, com o
ADR 0005 já aceito. A tabela dos tokens de renovação do CA-E05-05 é a
`identidade.Sessoes`, que guarda o hash vigente e os já trocados. Na atividade 5.6, em
2026-12-28, foram validados:

- **CA-E05-02:** a regra de arquitetura libera na Infrastructure da Identidade só o
  namespace `Microsoft.AspNetCore.Identity`; tipos descartáveis fizeram as duas regras
  falharem.
- **CA-E05-04:** o login pelo DI real, sem `ITenantContext`, acha o usuário no banco de
  teste e emite o token com a empresa dele.
- **CA-E05-06:** as linhas lidas direto no banco não têm a senha nem o token de
  renovação; dois usuários com a mesma senha têm hashes diferentes, com 210.000
  iterações.
- **CA-E05-07:** o token decodificado é HS256, traz o emissor, o público, o prazo de
  15 minutos e exatamente os claims previstos.
- **CA-E05-08:** a renovação troca o token, e o reúso do anterior é recusado e encerra a
  sessão no banco.
- **CA-E05-09, sem a parte "E":** com a empresa suspensa ou cancelada, ou o usuário
  bloqueado, a renovação é recusada sem token.
- **CA-E05-10:** depois da saída, a renovação é recusada, pela HTTP e no banco.

Na atividade 5.7, em 2026-12-28, foram validados:

- **CA-E05-09, parte "E":** depois do bloqueio do usuário ou da suspensão da empresa, o
  token de acesso já emitido continua aceito.
- **CA-E05-11:** tokens sem assinatura, assinados com HS512, com outro emissor, com outro
  público ou assinados com outra chave recebem 401.
- **CA-E05-12:** sem a chave, ou com uma chave de menos de 256 bits, a Api não inicia, e a
  mensagem dá o nome da configuração sem mostrar o valor.
- **CA-E05-13:** com tokens de usuários de duas empresas, cada requisição recebe a sua
  empresa no `ITenantContext`, e o `PessoasDbContext` da mesma requisição filtra por ela,
  com o histórico das migrations no schema `pessoas`.
- **TESTE-01:** no endpoint só de teste, sob a política padrão, a requisição sem token,
  com assinatura inválida ou com o token vencido recebe 401, e o token válido sem
  empresa, com empresa em formato inválido, com `Guid.Empty` ou com duas empresas
  recebe 403.

Na atividade 5.8, em 2026-12-29, foram validados:

- **CA-E05-14:** o cadastro de empresa executado pela Api, como processo, grava a empresa,
  exibe o identificador dela e encerra com código 0, sem iniciar o servidor HTTP.
- **CA-E05-15:** o comando desconhecido, o argumento desconhecido, o argumento sem valor e
  o argumento obrigatório ausente encerram o processo com código diferente de 0 e o
  motivo na saída, sem gravar nada e sem iniciar o servidor HTTP.

Na atividade 5.9, em 2026-12-29, o teste do CA-E05-12 passou a executar a Api como
processo, e as correções do `/code-review` acrescentaram testes à renovação e à saída
(CA-E05-08 e CA-E05-10) e ao reconhecimento do modo comando; cada teste novo foi
comprovado falhando sem a correção.

**Decisões pendentes:** o prazo do token de acesso, a renovação e o bloqueio imediato
(ADR 0003, seção 2.3), decididos em 2026-12-27, estão em "Resolvidas". A PENDÊNCIA-18,
surgida no planejamento, fica para a Etapa 07. As PENDÊNCIAS 19 e 20, surgidas nas
atividades 5.5 e 5.6, e as PENDÊNCIAS 21 e 22, surgidas no `/code-review` da atividade
5.9, ficam em "Adiadas".

**Ponto da atividade 4.6:** desde a atividade 5.7, o registro do `PessoasDbContext` no DI
usa as opções do SQL Server do próprio contexto (`PessoasDbContext.ConfigureSqlServer`),
que guardam o histórico das migrations no schema `pessoas`.

**Pontos da atividade 5.2:**

- Os critérios dos [requisitos da identidade](requisitos/identidade.md) usam o prefixo
  `CA-ID`, e os testes os marcam com `[Trait("CA", "CA-ID-NN")]`.
- Na recusa por e-mail inexistente, a senha passa por uma conferência simulada, contra um
  hash fictício com as mesmas iterações. O tempo igual ao da senha errada (CA-ID-53) é
  comprovado pela chamada da conferência e pelas iterações do hash fictício, e não por
  medição (atividade 5.6).
- Desde a atividade 5.7, a validação do token não tem a tolerância de relógio padrão do
  JwtBearer, para cumprir o prazo exato do token de acesso (CA-ID-63 e CA-ID-64).

**Pontos da atividade 5.3:**

- O [ADR 0005](adr/0005-identidade-e-autenticacao.md) substitui em parte o ADR 0002,
  seção 1, só para a exceção do hash de senha; foi aceito em 2026-12-28, na atividade 5.5,
  antes da migration.
- Os endpoints anônimos de login, renovação e saída ficam em `api/identidade`, com o
  token de renovação no corpo JSON (atividade 5.6).

**Pontos da atividade 5.4:**

- O `ERP.Identidade.Domain` cobre os critérios de domínio dos
  [requisitos da identidade](requisitos/identidade.md), com testes marcados com `Trait`;
  os critérios com parte no domínio têm o fluxo completo verificado nas atividades 5.6 e
  5.8.
- A fronteira entre módulos impede o uso direto das regras do Cadastro de Pessoas, por
  isso o domínio da Identidade tem cópias internas da normalização de textos e do formato
  do e-mail; uma mudança nessas regras é feita nas duas cópias.
- A senha digitada só existe validada (`Senha`); desde a atividade 5.6, a porta do hash da
  Application gera o hash a partir da `Senha` e confere o texto digitado como veio, e o
  usuário recebe só o hash.
- A sessão guarda o hash do token de renovação vigente e, num campo interno, os hashes dos
  já trocados (48 numa sessão renovada a cada 15 minutos por 12 horas; nada limita esse
  número, ver a PENDÊNCIA-22); a atividade 5.5 define o mapeamento desse campo e a
  busca da sessão pelo hash vigente ou trocado. Um token nunca emitido não acha sessão e é
  recusado pelo caso de uso da renovação.
- O CA-ID-34 foi verificado no caso de uso do cadastro de usuário (atividade 5.8), onde a
  empresa é indicada pelo CNPJ; no domínio, a empresa nula é erro de programação. Desde a
  atividade 5.8, a redefinição de senha encerra cada sessão do usuário (CA-ID-104).

**Pontos da atividade 5.5:**

- O `IdentidadeDbContext` herda direto do `DbContext`, no schema `identidade`, com o
  histórico das migrations no mesmo schema; empresa, usuário e sessão têm o `Id` como
  chave clusterizada, sem `TenantId`.
- O CNPJ e o e-mail têm índice único no sistema, sem filtro, e o e-mail compara sem
  diferença de maiúsculas pela collation da coluna, cópia da do Cadastro de Pessoas.
  Desde a atividade 5.8, os cadastros consultam antes de gravar, para as mensagens dos
  critérios (CA-ID-09 a CA-ID-11, CA-ID-31 a CA-ID-33 e CA-ID-35); o índice é a última
  garantia contra dois cadastros simultâneos, e a recusa dele, sem tradução própria, sai
  como erro inesperado do comando.
- Os hashes dos tokens já trocados ficam numa coluna JSON da sessão. A busca da sessão
  pelo hash vigente ou trocado examina só as sessões em vigor (não encerradas e com menos
  de 12 horas); ela fica no repositório da sessão desde a atividade 5.6.
- A sessão tem versão de linha: de duas renovações simultâneas, só a primeira grava, e a
  segunda recebe a exceção de concorrência do EF Core. Desde a atividade 5.6, a unidade de
  trabalho a troca por uma exceção da Application: a renovação que perde é recusada, e a
  sessão continua; a saída busca a sessão de novo e a encerra. Desde a atividade 5.9, o
  reúso de um token já trocado e a saída leem a sessão de novo depois de um conflito e a
  encerram, em até 3 gravações; depois disso, o conflito sobe como erro inesperado.
- O registro do `IdentidadeDbContext` no DI e os repositórios do login, da renovação e da
  saída entraram na atividade 5.6; os dos cadastros entraram na 5.8.
- O construtor privado da sessão tem os parâmetros com os nomes das propriedades, para o
  EF Core reconstruí-la; o `EmpresaId` do usuário e o `UsuarioId` da sessão são mapeados
  pela configuração das FKs.

**Pontos da atividade 5.6:**

- O CA-ID-63, o CA-ID-64, o CA-ID-67, o CA-ID-80 e a parte "E" do CA-E05-09 dependiam da
  validação do token e foram verificados na atividade 5.7.
- A emissão usa o `Microsoft.IdentityModel.JsonWebTokens` 8.26.0, que depende do
  `Microsoft.Bcl.Cryptography` 10.0.16, com a vulnerabilidade de negação de serviço
  corrigida. O `JwtBearer` 10.0.16 depende do `OpenIdConnect` 8.19.2; desde a atividade
  5.7, a Api fixa o `Microsoft.IdentityModel.Protocols.OpenIdConnect` na 8.26.0.
- Os endpoints da Identidade e o health check são declarados anônimos; desde a atividade
  5.7, os demais exigem token pela política padrão.
- Um hash de senha com parâmetros antigos é aceito no login sem ser refeito; refazê-lo
  com os parâmetros atuais fica como evolução.
- As recusas saem em `ProblemDetails`, com 400, 401, 403 ou 429 e a lista de erros com o
  código e a mensagem. Desde a atividade 6.1, o formato é o das decisões técnicas da
  Etapa 06 ("Formato das recusas"), e os erros da Identidade continuam sem a indicação do
  campo.
- O limite de login tem janela fixa de 1 minuto por endereço de origem, definida no
  código; só os testes a reduzem.
- A connection string é a `ConnectionStrings:Erp`, única do sistema, e o README descreve a
  configuração local, com a chave do token nos user-secrets.
- Os testes da Api chegam ao banco pelo `IUnitOfWork` convertido em `DbContext`; se a
  unidade de trabalho deixar de ser o `IdentidadeDbContext`, eles precisam de outro
  caminho.

**Pontos da atividade 5.7:**

- A Infrastructure da Identidade é a única dona da configuração do token: confere o
  emissor, o público e a chave na inicialização e registra no DI os parâmetros de
  validação, montados das mesmas opções da emissão. A Api entrega esses parâmetros ao
  JwtBearer, sem ler a configuração do token.
- A validação aceita só o HS256 e confere o prazo sem tolerância, com o relógio do
  sistema: o IdentityModel 8.26.0 não expõe o `TimeProvider` nos parâmetros de validação.
  A emissão continua com o `TimeProvider` do DI, e os testes de prazo usam tokens montados
  no teste, com horários relativos ao relógio real.
- A política padrão da Api, para os endpoints sem atributo e para o `[Authorize]` sem
  nome, exige o token e exatamente um claim `tenant_id` com um `Guid` diferente de
  `Guid.Empty`. Um endpoint que precise de token sem empresa terá de declarar uma política
  própria.
- As recusas 401 e 403 das políticas saem sem corpo, e o `WWW-Authenticate` do 401 não
  traz o motivo da recusa. Desde a atividade 6.1, continuam sem corpo (decisões técnicas
  da Etapa 06, "Formato das recusas").
- O `ITenantContext` da Api lê a empresa da requisição atual a cada uso, com a mesma
  regra da política padrão; fora de uma requisição, como no comando de administração da
  atividade 5.8, não há empresa.
- O endpoint só de teste fica no projeto de testes da Api, incluído pela `ApiDeTeste`. Os
  testes chegam ao `PessoasDbContext` pelo nome do tipo, como `DbContext`, sem
  `InternalsVisibleTo`; um renome do tipo quebra esses testes. A chave de teste tem 512
  bits, para que o teste do HS512 use o mesmo segredo.
- A família IdentityModel está na 8.26.0 na Api e nos projetos que a referenciam. Os
  projetos que usam o EF Core sem a Api resolvem a 7.7.1, trazida pelo
  `Microsoft.Data.SqlClient` 6.1.8, sem vulnerabilidade conhecida.

**Pontos da atividade 5.8:**

- Os casos de uso dos cadastros (empresa: cadastrar, suspender, reativar e cancelar;
  usuário: cadastrar, bloquear, desbloquear e redefinir a senha) ficam na Application da
  Identidade, reutilizáveis por uma API futura. O cadastro de usuário verifica por etapas
  e para na primeira recusa: empresa, senha, dados do usuário e unicidade do e-mail.
- A Api entra no modo comando quando o primeiro argumento não começa com hífen nem com
  barra e não tem `=` (`identidade <comando>`); desde a atividade 5.9, as formas
  `chave=valor` e `/chave` da configuração pela linha de comando abrem o servidor. Nesse
  modo, os argumentos não entram na configuração, os logs ficam a partir de Warning, e o
  servidor HTTP não é iniciado.
- O comando confere a mesma configuração do servidor, inclusive a chave do token, como
  pede o ADR 0005, seção 5.
- Códigos de saída: 0 para o comando aceito, 1 para a recusa por argumento ou por regra e
  2 para a configuração inválida ou o erro inesperado. As mensagens mostram o nome do
  argumento, nunca o valor.
- A senha só é lida num terminal interativo, sem eco; com a entrada redirecionada, o
  comando é recusado. No CA-ID-86, a ausência da senha na saída é comprovada por teste, e
  a ausência de eco no terminal real foi conferida manualmente em 2026-12-29.
- A recusa do índice único numa corrida e o conflito de gravação de uma renovação
  simultânea à redefinição de senha saem como erro inesperado; cada caso de uso grava uma
  vez só, e nada fica pela metade.
- Os testes de processo executam o `ERP.Api.dll` da saída do projeto de teste, no
  ambiente Production, com a configuração por variáveis de ambiente; desde a atividade
  5.9, pelo auxiliar `ProcessoDaApi`, usado também pelo teste do CA-E05-12.
- Uma execução completa dos testes teve uma falha não identificada, que não se repetiu
  nas execuções seguintes; na atividade 5.9, ela voltou, foi identificada no teste do
  CA-E05-12 e corrigida (ver os pontos da 5.9).

**Pontos da atividade 5.9:**

- O teste do CA-E05-12 executa a Api como processo, no ambiente Production. Pelo
  `WebApplicationFactory`, a Api que falha no `app.Run()` libera o container enquanto a
  fábrica o lê, e, sob carga, o teste recebia `ObjectDisposedException` em vez da
  exceção da configuração (7 falhas em 30 execuções; depois da correção, nenhuma em 30).
- O `/security-review` da etapa não teve achados. Do `/code-review`, foram corrigidos na
  branch o encerramento perdido num conflito de gravação (reúso e saída), o modo comando
  com a configuração pela linha de comando e um nome sem `Async`; o login simultâneo à
  redefinição de senha e as renovações sem limite viraram as PENDÊNCIAS 21 e 22; três
  achados de baixo impacto foram descartados, com o motivo registrado.
- Os testes de conflitos seguidos usam um interceptor de gravação do EF Core, registrado
  só no teste pelo `ConfigureDbContext`. O dublê em memória da Application não descarta
  as alterações num conflito e não serve para esses casos.

**Definition of Done** (aprovada em 2026-12-27):

- [x] `dotnet build` e `dotnet test` verdes, sem avisos.
- [x] TESTE-01 passando, e TESTE-07 a TESTE-10 verdes (ADR 0003, seção 4).
- [x] CA-E05-01 a CA-E05-15 validados, com a evidência registrada.
- [x] Requisitos da identidade aprovados; os critérios que não são de interface cobertos
  por testes marcados com `Trait`.
- [x] ADR 0005 com o status *Aceita*, e a tabela de ADRs do `CLAUDE.md` atualizada.
- [x] Migration da Identidade aplicada no SQL Server local e conferida.
- [x] README com a configuração da chave (user-secrets) e os comandos de administração.
- [x] Decisão pendente da Etapa 05 em "Resolvidas"; PENDÊNCIA-18 registrada para a
  Etapa 07; extensão do TESTE-01 registrada nos pontos da Etapa 06.
- [x] Revisão do diff, `/code-review` e `/security-review` feitos antes do merge.
- [x] Etapa integrada à `main`.

---

### Etapa 06 — Casos de uso e API de Pessoas

**Status:** ✅ Concluída em 2027-01-01, com a integração da branch
`etapa/06-casos-de-uso-api-pessoas` na `main`. Iniciada em 2026-12-29; atividades 6.1 a
6.11 concluídas. As correções do fechamento (os pontos da atividade 6.5 e o achado do
`/code-review`) foram aplicadas na própria branch.

**Objetivo:** expor pela API os casos de uso do módulo, atendendo aos critérios de aceitação da
Etapa 01 e aos testes de isolamento entre empresas.

**Dependências:** Etapas 04 e 05.

**Entregáveis** (detalhados em 2026-12-29):

- Respostas às QUESTÕES 12, 14 e 15 nos [requisitos](requisitos/cadastro-pessoas.md),
  com os critérios novos.
- ADR 0006 — Formato das recusas da API.
- ADR 0007 — Armazenamento da foto da pessoa.
- ADR 0008 — Conexão só por HTTPS, incluído em 2026-12-30, na atividade 6.4.
- Ajustes do domínio: a recusa do texto "ISENTO" com a isenção desmarcada e a operação que
  desfaz o vínculo guardado de clientes na exclusão definitiva.
- Casos de uso na `ERP.Pessoas.Application`: cadastro e edição (conforme a PENDÊNCIA-01),
  consulta por id, listagem com paginação e filtros (conforme a PENDÊNCIA-05), exclusão,
  restauração e exclusão definitiva (conforme a PENDÊNCIA-04), e o envio, a leitura e a
  remoção da foto (conforme a PENDÊNCIA-23).
- Repositório e consultas na `ERP.Pessoas.Infrastructure`, e o `PagedResult<T>` no
  `ERP.BuildingBlocks.Application`.
- Endpoints em `api/pessoas`, com as recusas em `ProblemDetails` (formato padrão de erro
  HTTP), e o documento OpenAPI só em desenvolvimento.
- Projeto `ERP.Pessoas.Application.Tests` e testes de integração na Infrastructure e na
  Api.
- Executor do teste de desempenho, fora do `dotnet test`, executado ao fim da etapa
  (RNF-04 dos requisitos).

**Decisões técnicas** (aprovadas em 2026-12-29; o formato das recusas passa ao ADR 0006
na atividade 6.4):

- **Consultas externas (PENDÊNCIA-16):** a consulta de CNPJ (RF-02) e a busca por CEP
  (RF-03) são chamadas pelo frontend, na Etapa 08; a Etapa 06 cobre só a gravação do
  endereço com CEP não encontrado ou com a busca indisponível. Descartado: endpoint da API
  que repassa a consulta.
- **Várias recusas (QUESTÃO-12):** a recusa traz todos os motivos apurados na operação, um
  por campo, na ordem dos campos do contrato; a Application junta as recusas do domínio
  com as que dependem do banco (unicidade e vendedor responsável). Descartados: só o
  primeiro motivo e a verificação por etapas, parando na primeira recusa.
- **Formato das recusas:** o `ProblemDetails` da Identidade (`title` com a primeira
  mensagem e a extensão `erros` com `codigo` e `mensagem`), com o campo opcional `campo`
  (caminho no contrato, como `enderecos[1].cep`); 400 para as recusas de regra, inclusive
  a unicidade, 404 para a pessoa não encontrada e 409 para o conflito de edição (RNF-03);
  as falhas de leitura do JSON saem no mesmo formato; as recusas 401 e 403 das políticas
  continuam sem corpo. Descartados: `ValidationProblemDetails`, 422 para as regras de
  negócio e `ProblemDetails` no 401 e no 403.
- **Propriedades desconhecidas (ADR 0003, seção 2.4):** continuam descartadas, e a omissão
  de um campo obrigatório é recusada pelo próprio contrato. Descartado: recusar com 400,
  que exigiria um ADR que substituísse em parte o ADR 0003.
- **Alteração:** uma requisição com o estado completo da pessoa, que a Application compara
  com a guardada: endereço ou contato com `id` é alterado, sem `id` é incluído, e o que não
  veio é removido; papel que não veio é retirado, e papel retirado que voltou é reincluído;
  um `id` de endereço ou contato que não é da pessoa é recusado. O cadastro usa o mesmo
  contrato, sem `id` nem `versao`. Descartados: endpoints separados por parte e
  `JSON Patch`.
- **Endereço principal (QUESTÃO-14):** com mais de um marcado, vale o último, pela troca
  da RN-22, no cadastro e na alteração. Descartado: recusar.
- **Presença dos campos:** na alteração, todos os campos precisam estar presentes; no
  cadastro, a ausência vale "não informado"; o `null` continua valendo "não informado" nas
  regras. Descartados: todos obrigatórios também no cadastro e o campo ausente na
  alteração mantendo o valor guardado.
- **Versão da pessoa:** `versao` no corpo, como texto (a `rowversion` em Base64),
  devolvida na consulta e obrigatória na alteração; versão diferente da guardada gera 409
  com a mensagem do RNF-03; a exclusão, a restauração e a exclusão definitiva não recebem
  versão. Descartados: os cabeçalhos `ETag` e `If-Match`.
- **Texto "ISENTO" (QUESTÃO-15):** com a isenção desmarcada, é recusado no cadastro e na
  alteração, depois da normalização da RN-02 e sem diferença entre maiúsculas e
  minúsculas, com o erro no campo do RG ou inscrição estadual. Descartados: aceitar como
  valor comum e marcar a isenção automaticamente.
- **Rotas:** `POST /api/pessoas` (201 com `Location`), `GET /api/pessoas/{id}`,
  `PUT /api/pessoas/{id}`, `DELETE /api/pessoas/{id}` (204),
  `POST /api/pessoas/{id}/restauracao` (200, com a lista `avisos`, que leva o aviso da
  RN-27) e `POST /api/pessoas/{id}/exclusao-definitiva` (204); a API não recebe
  confirmação. Descartados: todas as operações do ciclo de vida como ações nomeadas com
  `POST` e o `DELETE` com `?definitiva=true`.
- **Aviso da exclusão definitiva:** `GET /api/pessoas/{id}/exclusao-definitiva` responde
  só se há clientes com vínculo guardado com a pessoa, com as mesmas recusas da exclusão
  definitiva; a execução verifica tudo de novo (RNF-03). Descartados: um campo a mais na
  consulta da pessoa e a confirmação em duas chamadas.
- **OpenAPI:** gerador oficial (`Microsoft.AspNetCore.OpenApi`), com o documento publicado
  só em desenvolvimento e sem tela, descrevendo o token e o formato das recusas; a geração
  do cliente a partir do documento é decisão da Etapa 08. Sem ADR: é fácil de reverter e
  não afeta outros módulos (ADR 0001). Descartados: a tela Scalar, o Swashbuckle e a API
  sem OpenAPI.
- **Listagem:** parâmetros `pagina` (padrão 1), `situacao` (`Todas`, o padrão, `Ativas`,
  `Bloqueadas` ou `Excluidas`), `papel` (ausente vale "Todos os papéis") e `busca`; um
  valor fora das opções ou uma página menor que 1 é recusado com 400; a página além da
  última devolve a última, com o número dela em `pagina` (RF-08); sem resultados, `itens`
  vazio, `pagina` 1 e `totalPaginas` 0; ordenação fixa (RF-09); `PagedResult<T>` no
  `ERP.BuildingBlocks.Application` ([ADR 0002](adr/0002-monolito-modular.md)).
  Descartados: a regra da página aplicada pela interface e o 404 para a página fora do
  intervalo.
- **Tamanho da página:** fixo em 10 na Application, sem parâmetro, e por isso sem limite
  técnico (PENDÊNCIA-05). Descartado: parâmetro `tamanho`, com máximo de 100.
- **Dados da listagem:** brutos: documento sem máscara, com o tipo; celular e telefone
  separados; e-mail; a situação guardada e `excluida` em campo próprio, também na
  consulta; a formatação fica para a Etapa 08. Descartados: dados formatados e a situação
  "Excluída" no próprio campo `situacao`.
- **Respostas:** a consulta, o cadastro e a alteração devolvem a pessoa no formato do
  contrato de alteração, com `id`, `versao`, `excluida` e `papeisRetirados` (dados
  guardados dos papéis retirados, para a reinclusão da RN-29); a pessoa excluída é
  devolvida pela consulta só para leitura (RF-10). Descartados: só `id` e `versao` no
  cadastro e na alteração, e respostas sem corpo.
- **Testes:** por camada ([ADR 0002](adr/0002-monolito-modular.md), seção 4):
  `ERP.Pessoas.Application.Tests`, novo, com fakes, para os handlers;
  `ERP.Pessoas.Infrastructure.Tests`, no LocalDB, para as consultas e a exclusão
  definitiva; `ERP.Api.Tests` para as rotas, os contratos, as recusas, o OpenAPI, os
  testes de isolamento e as operações simultâneas do RNF-03. Descartados: tudo pela API e
  os handlers sobre o LocalDB, sem fakes.
- **TESTE-01:** estendido aos endpoints de Pessoas pela descoberta das rotas de
  `api/pessoas` na tabela de rotas da Api. Descartada: lista fixa de rotas no teste.
- **Rastreabilidade:** como nas Etapas 03 e 05: os critérios são classificados no início
  de cada atividade, os testes dos requisitos marcam `[Trait("CA", "CA-NN")]`, e o
  fechamento confere que os critérios classificados para a etapa têm `Trait` e existem nos
  requisitos; os de interface ficam para a Etapa 08; os testes técnicos se apoiam nos
  CA-E06, sem `Trait`. Descartado: teste automatizado que lê os requisitos.
- **Desempenho (RNF-04):** executor próprio, fora do `dotnet test` e compilado pelo build;
  gera a base de referência num banco dedicado do SQL Server Express local, criado pela
  migration, com a carga em massa fora de `backend/src` e o tamanho conferido contra o
  limite de 10 GB do Express; chama a API em memória e calcula o p95 com no mínimo 100
  medições por operação; o resultado é registrado neste roteiro. Descartados: o
  BenchmarkDotNet e as ferramentas de carga (k6 e NBomber).
- **Chave clusterizada (PENDÊNCIA-17):** decidida pela medição: a base é gerada com a
  chave atual, e a chave só é trocada se um limite do RNF-04 não for atendido ou se a
  fragmentação dos índices clusterizados comprometer a medição; nesse caso, as
  alternativas voltam numa proposta própria, dentro da etapa. Descartados: gerar já o `Id`
  na ordem do SQL Server e trocar já a chave clusterizada.
- **Comprovação:** todo teste novo é comprovado falhando com uma alteração descartável,
  desfeita antes do commit.

**Atividades** (planejamento aprovado em 2026-12-29):

- [x] **6.1** — Planejamento no roteiro · Concluída em 2026-12-29
- [x] **6.2** — Requisitos: QUESTÕES 12, 14 e 15 · Concluída em 2026-12-29
- [x] **6.3** — Ajustes do domínio com TDD · Concluída em 2026-12-29
- [x] **6.4** — Cadastro e consulta por id, com o ADR 0006 aceito antes do código ·
  Concluída em 2026-12-30
- [x] **6.5** — Alteração · Concluída em 2026-12-30
- [x] **6.6** — Exclusão, restauração e exclusão definitiva · Concluída em 2026-12-31
- [x] **6.7** — Foto da pessoa (PENDÊNCIA-23), incluída em 2026-12-29 · Concluída em
  2026-12-31
- [x] **6.8** — Listagem · Concluída em 2026-12-31
- [x] **6.9** — OpenAPI · Concluída em 2026-12-31
- [x] **6.10** — Desempenho e PENDÊNCIA-17 · Concluída em 2026-12-31
- [x] **6.11** — Fechamento · Concluída em 2027-01-01

Os critérios de aceitação técnicos da etapa (CA-E06-01 a CA-E06-29) são verificados nas
atividades 6.4 a 6.11. O CA-E06-18 foi incluído em 2026-12-29, na atividade 6.4; o
CA-E06-19, em 2026-12-31, na atividade 6.6; os CA-E06-20 a CA-E06-26, em 2026-12-31, na
atividade 6.7; o CA-E06-27, em 2026-12-31, na atividade 6.8; e os CA-E06-28 e CA-E06-29,
em 2027-01-01, na atividade 6.11. O CA-E06-14 foi ajustado em
2026-12-31, na atividade 6.9: em Production, a rota do documento responde 404 com um token
válido e 401 sem token, como qualquer rota inexistente, pela política de fallback (ADR
0005). Na atividade 6.4, em 2026-12-30, foram validados:

- **CA-E06-01:** o cadastro com o nome vazio, o e-mail inválido e o CNPJ de outra pessoa
  da empresa recebe 400 em `ProblemDetails`, com o `title` igual à primeira mensagem e os
  três erros, com o `campo`, na ordem dos campos, sem nada gravado; os testes da
  Identidade continuam verdes, com os erros sem `campo`.
- **CA-E06-02:** o JSON malformado e o texto numa data recebem 400 no mesmo formato, o
  segundo com o `campo`, sem a extensão `errors` e sem nada gravado.
- **CA-E06-03, só a última cláusula:** o cadastro sem os campos com padrão é aceito, com
  os padrões do domínio; a alteração fica para a atividade 6.5.
- **CA-E06-04:** com o relógio às 23h30 em Brasília, o nascimento no dia seguinte é
  recusado pela RN-06, e o do próprio dia é aceito.
- **CA-E06-05:** o cadastro responde 201, com o `Location` da consulta e a pessoa no
  contrato de alteração; o `GET` do `Location` devolve o mesmo corpo, e nenhum dos dois
  tem campo de empresa.
- **CA-E06-06, nas rotas da atividade:** cada rota de `api/pessoas`, lida da tabela de
  rotas, responde 401 e 403 nos cinco casos do TESTE-01, e o teste falha sem nenhuma
  rota; uma rota anônima descartável fez o teste falhar e foi removida antes do commit.
- **CA-E06-18:** o erro do CEP do segundo endereço e o do e-mail do primeiro contato
  trazem o `campo` `enderecos[1].cep` e `contatos[0].email`, sem erro dos itens válidos.
- **TESTE-02, na consulta:** a pessoa de outra empresa, excluída ou não, recebe o mesmo
  404 da inexistente e continua intacta.
- **TESTE-04, no cadastro, e TESTE-06:** a empresa enviada no corpo e no cabeçalho é
  ignorada, e a pessoa fica na empresa do token; o CNPJ de outra empresa é aceito, e o da
  mesma empresa é recusado.

Os 50 critérios dos requisitos classificados para a atividade têm `Trait` e existem nos
requisitos.

Na atividade 6.5, em 2026-12-30, foram validados:

- **CA-E06-03, a parte da alteração:** a alteração sem a `situacao`, a `versao`, um campo
  dos dados de um papel ou o `id` de um endereço recebe 400 no formato do CA-E06-01, com o
  `campo` do que faltou, sem nada gravado.
- **CA-E06-06, com a rota da alteração:** o `PUT` de `api/pessoas/{id}` entrou no teste
  pela tabela de rotas, sem mudança no teste.
- **CA-E06-07:** a alteração altera o endereço enviado com o `id`, remove o outro, inclui
  o novo com um `id` gerado, remove o contato e retira o Fornecedor, com os dados
  guardados em `papeisRetirados`; a alteração seguinte reinclui o Fornecedor com os dados
  enviados; cada resposta traz os `id` atuais e uma versão nova.
- **CA-E06-08:** o `id` de um endereço da pessoa B enviado na alteração da pessoa A recebe
  400 com o `campo` do endereço, sem nada gravado em A nem em B.
- **CA-E06-09:** das duas alterações com a mesma versão, a primeira é gravada com uma
  versão nova, e a segunda recebe 409 com a mensagem do RNF-03, sem nada gravado; a
  `versao` que não é Base64 válido recebe 400 com o `campo` `versao`.
- **TESTE-02, na alteração:** a alteração da pessoa de outra empresa, excluída ou não,
  recebe o mesmo 404 da inexistente, e a pessoa continua intacta.
- **TESTE-04, na alteração:** a empresa enviada no corpo e no cabeçalho é ignorada, e a
  pessoa continua na empresa do token.

Os 42 critérios dos requisitos classificados para a atividade têm `Trait` e existem nos
requisitos. O CA-450 (indicação do vendedor responsável simultânea à exclusão da pessoa
vendedora) passou para a atividade 6.6, que cria a exclusão.

Na atividade 6.6, em 2026-12-31, foram validados:

- **CA-E06-06, com as rotas do ciclo de vida:** o `DELETE` de `api/pessoas/{id}`, os
  `POST` de `api/pessoas/{id}/restauracao` e de `api/pessoas/{id}/exclusao-definitiva` e
  o `GET` de `api/pessoas/{id}/exclusao-definitiva` entraram no teste pela tabela de
  rotas, sem mudança no teste; uma dessas rotas declarada anônima, de forma descartável,
  fez o teste falhar.
- **CA-E06-10:** a exclusão, a exclusão repetida, a restauração, a restauração repetida e
  a exclusão definitiva depois de outra exclusão respondem 204, 400, 200, 400 e 204, com
  as recusas no formato único; a restauração responde com a lista `avisos`, vazia quando
  não há aviso; a exclusão definitiva da pessoa não excluída recebe 400.
- **CA-E06-11:** a consulta prévia diz sim para a pessoa vendedora excluída com um
  cliente de vínculo guardado e não para a sem cliente, só com esse dado e sem alterar
  nada; a pessoa não excluída recebe 400, e a de outra empresa e a inexistente, 404.
- **CA-E06-19** (vendedor responsável protegido na restauração): no LocalDB, com dois
  contextos intercalados, a restauração do cliente que encontra a pessoa vendedora
  excluída ou sem o papel depois da leitura volta sem vendedor responsável, com o aviso;
  a exclusão que perde para a restauração é recusada porque a pessoa vendedora possui
  clientes vinculados, e a retirada do papel Vendedor, pelo conflito de edição; na
  Application, uma segunda mudança na pessoa vendedora recusa a restauração com o
  conflito de edição.
- **TESTE-02, completo:** a exclusão, a restauração, a exclusão definitiva e a consulta
  prévia da pessoa de outra empresa, excluída ou não, recebem o mesmo 404 da inexistente,
  e a pessoa continua intacta.

Os 45 critérios dos requisitos classificados para a atividade têm `Trait` e existem nos
requisitos; os CA-312 e CA-313 têm também o `Trait` na Api, pelo TESTE-02. Ficam para a
Etapa 08 os CA-292 e CA-310 (confirmação, que a API não recebe) e o texto do aviso dos
CA-368 e CA-369; a listagem e a busca do CA-443, para a atividade 6.8; o CA-456, para a
atividade 6.10.

Na atividade 6.7, em 2026-12-31, foram validados:

- **CA-E06-06, com as rotas da foto:** o `PUT`, o `GET` e o `DELETE` de
  `api/pessoas/{id}/foto` entraram no teste pela tabela de rotas, sem mudança no teste; o
  controller da foto declarado anônimo, de forma descartável, fez o teste falhar.
- **CA-E06-20:** o envio de uma imagem PNG e a troca por uma JPEG respondem 204, e o `GET`
  da foto devolve os mesmos bytes com `image/png` e, depois, `image/jpeg`; a consulta traz
  `temFoto` verdadeiro depois do envio e falso depois das duas remoções, que respondem 204;
  o `GET` da foto então responde 404 com o código da foto ausente, diferente do da pessoa
  não encontrada.
- **CA-E06-21:** a imagem PNG enviada com o `Content-Type` `image/jpeg` e sem
  `Content-Type` é aceita e lida como `image/png`.
- **CA-E06-22:** o corpo de 10 MB recebe 400 com a recusa de tamanho da RN-08, no formato
  único, com 2.097.153 bytes lidos pela Api, contados no servidor, e nada gravado; o corpo
  vazio recebe 400 com a recusa de formato.
- **CA-E06-23:** a foto da pessoa excluída é lida; o envio e a remoção recebem 400 com a
  recusa da pessoa excluída, e a foto continua a mesma.
- **CA-E06-24:** no LocalDB, a exclusão definitiva apaga a foto em cascata; com a remoção
  da pessoa recusada pelo banco, a foto continua guardada.
- **CA-E06-25:** no LocalDB, nenhum comando SQL da consulta por id seleciona o conteúdo da
  foto, e a resposta traz `temFoto` verdadeiro.
- **CA-E06-26:** no LocalDB, com dois contextos intercalados, o envio da foto que perde
  para a exclusão definitiva recebe o 404 da pessoa, e nenhuma foto fica guardada.
- **TESTE-02, na foto:** o envio, a leitura e a remoção da foto da pessoa de outra
  empresa, excluída ou não, recebem o mesmo 404 da inexistente, e a foto continua a mesma.

Os 6 critérios dos requisitos classificados para a atividade (CA-34 a CA-36 e CA-464 a
CA-466) têm `Trait` e existem nos requisitos; os CA-34, CA-35, CA-36 e CA-465 têm também o
`Trait` na Api. O CA-37 (pré-visualização da foto no formulário) fica para a Etapa 08.

Na atividade 6.8, em 2026-12-31, foram validados:

- **CA-E06-06, com a rota da listagem:** o `GET` de `api/pessoas` entrou no teste pela
  tabela de rotas, sem mudança no teste; a action declarada anônima, de forma
  descartável, fez o teste falhar.
- **CA-E06-12:** com 25 pessoas, a listagem sem parâmetros traz 10 itens, `pagina` 1,
  `totalPaginas` 3 e `totalItens` 25; a página 7 devolve a página 3, com 5 itens e
  `pagina` 3; `tamanho=50` é ignorado; `situacao=Fantasma` e `pagina=0` recebem 400 no
  formato do CA-E06-01, com o `campo`; `pagina=abc` recebe a recusa da leitura, com o
  `campo` `pagina`; a busca sem resultados traz `itens` vazio, `pagina` 1 e
  `totalPaginas` 0.
- **CA-E06-13:** a pessoa bloqueada e excluída aparece com o filtro `Excluidas`, com o
  documento sem máscara e o tipo, o celular e o telefone em campos separados e sem
  máscara, o e-mail, `situacao` `Bloqueada` e `excluida` verdadeiro, sem nenhum campo de
  empresa na resposta.
- **CA-E06-27:** `situacao=1`, `situacao=Ativas,Bloqueadas` e `papel=Gerente` recebem 400,
  com o `campo` `situacao` ou `papel`; `situacao=ativas&papel=cliente` devolve a mesma
  resposta de `Ativas` e `Cliente`.
- **TESTE-03:** a listagem da empresa B, sem filtros, com a busca, com o papel e com os
  três juntos, nas duas páginas, traz exatamente as 12 pessoas de B, com 2 páginas e 12
  no total, ao lado de 15 pessoas da empresa A com o mesmo termo; a pessoa excluída da
  empresa A não aparece no filtro `Excluidas` da empresa B.

Os 37 critérios dos requisitos classificados para a atividade (CA-374, CA-375, CA-383 a
CA-387, CA-391 a CA-403, CA-406 a CA-417, CA-419, CA-421 a CA-423 e a listagem e a
busca do CA-443) têm `Trait` e existem nos requisitos; o filtro, a busca e a ordem são
provados no LocalDB, a regra da página na Application, e o CA-443 também na Api. Ficam
para a Etapa 08 os CA-376 a CA-382, CA-388 a CA-390, CA-404, CA-405, CA-418 e CA-420 e
a navegação entre as páginas dos CA-415 a CA-417.

Na atividade 6.9, em 2026-12-31, foram validados:

- **CA-E06-14:** em Development, o documento `/openapi/v1.json` é devolvido sem token, com
  todas as rotas de `api/pessoas` e de `api/identidade`, lidas da tabela de rotas, o esquema
  `Bearer`, exigido só nas rotas de Pessoas, e as recusas em `application/problem+json`, com
  o `ProblemDetails` e a extensão `erros`; em Production, a rota responde 404 com um token
  válido e 401 sem token, sem corpo; o documento mapeado também em Production, de forma
  descartável, fez o teste falhar.
- **Descrição do contrato:** os códigos de resposta de cada rota; o sucesso com corpo só em
  `application/json`; os parâmetros `pagina`, `situacao`, `papel` e `busca`, com as opções
  do RF-05 e do RF-07; e a foto binária em `image/png`, `image/jpeg` e `image/webp`, no
  envio e na leitura.

Nenhum critério dos requisitos foi classificado para a atividade: eles não tratam do
documento OpenAPI.

Na atividade 6.10, em 2026-12-31, os CA-452 a CA-456 (RNF-04) foram medidos pelo executor
de desempenho (README, "Medição de desempenho"), sobre a base de referência gerada do zero
e conferida por tabela e por empresa (1.000.000 de pessoas, 100.000 delas excluídas;
3,95 GB de dados), com os índices como ficam depois da carga, a API em memória em
Production e o SQL Server 2022 Express local. Percentil 95 da medição final:

- **CA-452:** 41,2 ms na página 1 e 94,4 ms na última página; atendido.
- **CA-453:** 90,3 ms na página 1 e 157,3 ms na última página; atendido.
- **CA-454:** 6,8 ms; atendido.
- **CA-455:** 23,9 ms no cadastro e 14,9 ms na alteração; atendido.
- **CA-456:** 16,0 ms na exclusão, 24,4 ms na restauração e 18,8 ms na exclusão
  definitiva; atendido.

A primeira medição, com o código da atividade 6.8, não atendeu o CA-452 (560,7 ms na
última página) nem o CA-453 (655,4 ms na página 1 e 4.568,6 ms na última). Com os índices
reconstruídos, sem fragmentação, os dois continuaram fora do limite (995,7 ms e
3.743,2 ms na última página): a fragmentação não era a causa (PENDÊNCIA-17). As correções
entraram na própria atividade:

- **Listagem:** o índice do nome passou a ter só as pessoas não excluídas e as colunas da
  listagem incluídas, e a página é lida só no índice, sem ir à tabela.
- **Busca:** a pessoa grava um texto de busca, calculado pelo domínio, com o nome e o
  apelido sem maiúsculas, sem acentos e sem cedilha, separados para que um termo não junte
  os dois; o termo é tratado da mesma forma e comparado numa coluna de collation binária,
  incluída no índice da listagem. O documento só entra na comparação quando o termo, sem a
  máscara, tem só dígitos, como o documento guardado (RN-14). Os testes de busca da
  Infrastructure, que já existiam, não mudaram e continuam verdes: o resultado do RF-06 é
  o mesmo. Diferença aceita: letras que a collation iguala e a decomposição Unicode não,
  como "ß" e "ss".

Os CA-452 a CA-456 são verificados pelo executor, fora do `dotnet test`, e não têm
`Trait`. O CA-456, deixado para esta atividade pela 6.6, está entre eles. Com a medição,
foram validados:

- **CA-E06-15:** o build compila o executor, em `backend/tools`, com as regras de estilo,
  e o `dotnet test` não o executa, o que foi conferido de novo na atividade 6.11; o
  TESTE-08 continua verde.
- **CA-E06-16:** a base de referência foi conferida por contagem, com o tamanho acima;
  cada operação teve 100 medições, depois de 10 aquecimentos, e o relatório traz o
  percentil 95 de cada critério, o ambiente e a data.
- **CA-E06-17:** a fragmentação dos índices clusterizados e os percentis 95 estão nesta
  seção e na PENDÊNCIA-17, em "Resolvidas", com a chave atual mantida.

Na atividade 6.11, em 2027-01-01, foram validados:

- **CA-E06-28:** o item nulo nas listas `enderecos` e `contatos` do cadastro e da
  alteração recebe 400 no formato do CA-E06-01, com `Requisicao.ValorInvalido` e o
  `campo` da posição de cada item nulo, sem nada gravado nem alterado; a lista nula e a
  lista vazia continuam valendo "nenhum item".
- **CA-E06-29:** a `versao` vazia, só com espaços ou nula recebe a mesma recusa da versão
  que não é Base64 (CA-E06-09), com o `campo` `versao`, sem nada alterado; a alteração
  sem o campo `versao` continua recusada pela leitura.

Os CA-514 a CA-517, incluídos na RN-16 dos requisitos na atividade 6.11, têm `Trait` nos
testes da Application e existem nos requisitos. Cada teste novo foi comprovado falhando
antes da correção, ou com uma alteração descartável.

**Decisões pendentes:** as QUESTÕES 12, 14 e 15 dos requisitos e a recusa de propriedades
desconhecidas (ADR 0003, seção 2.4) foram decididas em 2026-12-29 (ver as decisões
técnicas); as respostas às questões foram registradas nos
[requisitos](requisitos/cadastro-pessoas.md) na atividade 6.2, em 2026-12-29. A
PENDÊNCIA-16, decidida em 2026-12-29, está em "Resolvidas", e o limite técnico da
PENDÊNCIA-05 foi registrado nela. A PENDÊNCIA-17 foi resolvida pela medição em
2026-12-31, na atividade 6.10, e está em "Resolvidas". A PENDÊNCIA-23 (foto da pessoa),
surgida na atividade 6.4, foi decidida em 2026-12-29 e está em "Resolvidas"; o código
entrou na atividade 6.7, concluída em 2026-12-31.

**Ponto da atividade 3.7:** no domínio, a situação não informada vale ativa; o contrato
da requisição de alteração da pessoa exige a situação, para que a omissão não desbloqueie
a pessoa. Avaliar o mesmo para os demais campos com padrão (indicador de contribuinte e
consumidor final). Desde a atividade 6.5, o contrato da alteração exige todos os campos,
inclusive a situação, o indicador de contribuinte e o consumidor final (CA-E06-03).

**Pontos da atividade 3.8** (`/code-review` da Etapa 03):

- Alterar ou reincluir um papel substitui todos os dados dele pelos enviados, e um campo
  não enviado volta ao padrão: por exemplo, o vendedor volta a ativo e o frete padrão do
  fornecedor, a nenhum. O contrato exige os dados completos do papel, e, na reinclusão, a
  Application carrega os dados guardados (RN-29).
- Quando a restauração desfaz o vínculo com o vendedor responsável, a Application monta
  o aviso da RN-27; é ela que informa ao domínio se o vendedor ainda exerce o papel.
  Desde a atividade 6.6, a restauração devolve o aviso na lista `avisos`.

**Pontos do planejamento da Etapa 04:**

- O contrato de alteração leva a versão da pessoa (`rowversion`), e o conflito vira a
  mensagem do RNF-03.
- A exclusão definitiva limpa a referência dos clientes ao vendedor removido na mesma
  gravação (CA-365 e CA-372).
- A regra entre pessoas da RN-16 sob operações simultâneas (CA-450 e CA-451) pode usar a
  versão da pessoa vendedora. Desde a atividade 6.5, o cadastro e a alteração que criam
  um vínculo novo gravam a pessoa vendedora junto, sem mudar os seus dados, com a
  condição de versão; o conflito nela repete a operação uma vez, com a recusa da RN-16 se
  o vendedor deixou de ser apto (CA-451). Desde a atividade 6.6, a exclusão da pessoa
  vendedora também grava com a condição de versão, e a restauração de um cliente protege
  a pessoa vendedora da mesma forma; o conflito repete a operação uma vez, o que cobre o
  CA-450 e o CA-E06-19.

**Ponto da atividade 4.2:** o `ERP.Pessoas.Application` passa a referenciar o
`ERP.BuildingBlocks.Application` junto com o `PagedResult`, primeiro tipo dele que o
módulo consome.

**Ponto da atividade 4.5:** a exclusão definitiva precisa de uma operação do domínio que
desfaça o vínculo guardado de clientes excluídos ou com o papel Cliente retirado (RN-28).
Desde a atividade 6.3, a operação existe (`Pessoa.DesfazerVinculoGuardadoComVendedor`), e,
desde a atividade 6.6, a Application a usa na exclusão definitiva.

**Ponto do planejamento da Etapa 05:** o TESTE-01 (ADR 0003, seção 4), comprovado na
Etapa 05 com um endpoint só de teste, é estendido aos endpoints do Cadastro de Pessoas.
Desde a atividade 6.4, o teste lê as rotas de `api/pessoas` da tabela de rotas da Api
(CA-E06-06), e as rotas das atividades seguintes entram nele sem mudança no teste.

**Pontos da atividade 6.4:**

- O [ADR 0006](adr/0006-formato-das-recusas-da-api.md) registra o formato das recusas da
  API, com o tipo e o campo do erro no `ERP.SharedKernel` e a conversão única na
  `ERP.Api`, usada também pela Identidade; foi aceito em 2026-12-29, antes do código.
- O [ADR 0008](adr/0008-conexao-so-por-https.md) registra a recusa, com 400 no formato
  único, de toda requisição sem HTTPS, sem redirecionamento, em todos os módulos e no
  `/health` (RNF-02 e CA-442 dos requisitos); foi aceito em 2026-12-30, antes do código.

**Pontos da atividade 6.5**, decididos e corrigidos na atividade 6.11, em 2027-01-01:

- Pela ordem das operações da alteração, uma pessoa só cliente que, na mesma alteração,
  inclui o papel Vendedor e se indica como vendedor responsável era recusada, porque
  ainda não era vendedora quando o Cliente era aplicado. Desde a atividade 6.11, vale o
  papel Vendedor como fica depois da alteração ([RN-16](requisitos/cadastro-pessoas.md),
  "Quando é verificado", e CA-514 a CA-517): a inclusão e a alteração do Vendedor são
  aplicadas antes do Cliente, e a retirada, depois.
- Um item nulo dentro de uma lista do corpo (por exemplo, `"enderecos": [null]`)
  respondia 500 no cadastro e na alteração. Desde a atividade 6.11, a recusa fica no
  contrato, na Api, antes do caso de uso, com um erro para cada item nulo (CA-E06-28); o
  domínio e a Application não mudaram.

**Ponto da atividade 6.7:** o corpo do envio da foto com mais de 30.000.000 bytes (limite
padrão do servidor HTTP do ASP.NET Core) recebe 413 do próprio servidor, sem o formato do
[ADR 0006](adr/0006-formato-das-recusas-da-api.md); abaixo disso, a Api lê no máximo um
byte além do limite da RN-08, e a recusa vem do domínio. O limite do servidor foi mantido
para protegê-lo de corpos enormes.

**Ponto da atividade 6.8:** os filtros `situacao` e `papel` chegam como texto e aceitam
só o nome de uma opção, sem diferença de maiúsculas; o número, a combinação de opções e
o nome desconhecido são recusados com o `campo` (CA-E06-27). Por isso, o documento
OpenAPI (atividade 6.9) precisa listar as opções de cada filtro e dizer que o `papel`
ausente vale "Todos os papéis", sem uma opção `Todos`. Desde a atividade 6.9, o documento
lista as opções de `situacao` e `papel`, lidas dos enums que a Application usa para
aceitá-las, e diz que o `papel` ausente vale todos os papéis.

**Pontos da atividade 6.11:**

- O `/security-review` da etapa não teve achados. Do `/code-review`, foi corrigida na
  branch a `versao` nula da alteração, que recebia a recusa da leitura em vez da regra da
  versão (CA-E06-29); ficaram sem ação, com o motivo registrado: a foto gravada na pessoa
  recém-excluída (corrida aceita na atividade 6.7), a migration do texto de busca sem
  preencher as linhas existentes (sem dados de produção, atividade 6.10), a restauração
  que responde com o conflito de edição na segunda tentativa (decidido na atividade 6.6) e
  o nome `PagedResult<T>` sem o sufixo `Dto` (definido no
  [ADR 0002](adr/0002-monolito-modular.md)).
- A `versao` do contrato da alteração é declarada anulável, mas continua obrigatória: sem
  o `?`, o `[Required]` implícito do ASP.NET Core recusaria o `null` antes da action.

**Definition of Done** (aprovada em 2026-12-29):

- [x] `dotnet build` e `dotnet test` verdes, sem avisos.
- [x] TESTE-01 a TESTE-10 passando, exceto o TESTE-05, que não se aplica (ADR 0003,
  seção 4).
- [x] CA-E06-01 a CA-E06-29 validados, com a evidência registrada.
- [x] Critérios de aceitação da Etapa 01 cobertos, exceto os de interface (Etapa 08): os
  classificados para a etapa têm `Trait` e existem nos requisitos.
- [x] QUESTÕES 12, 14 e 15 respondidas nos requisitos, com os critérios novos.
- [x] ADRs 0006, 0007 e 0008 com o status *Aceita*, e a tabela de ADRs do `CLAUDE.md`
  atualizada.
- [x] CA-452 a CA-456 atendidos, com o resultado no roteiro; PENDÊNCIA-17 em
  "Resolvidas".
- [x] PENDÊNCIA-16 em "Resolvidas" e o limite técnico da PENDÊNCIA-05 registrado.
- [x] README com a versão do pacote do OpenAPI e o comando do executor de desempenho.
- [x] Revisão do diff, `/code-review` e `/security-review` feitos antes do merge.
- [x] Etapa integrada à `main`.

---

### Etapa 07 — Fundação do frontend

**Status:** ✅ Concluída em 2027-01-02, com a integração da branch
`etapa/07-fundacao-frontend` na `main`. Iniciada em 2027-01-01; atividades 7.1 a 7.7
concluídas. As correções do fechamento (dois achados do `/code-review`) foram aplicadas na
própria branch.

**Objetivo:** criar a base da aplicação Angular, com estrutura, autenticação e navegação.

**Dependências:** Etapa 05.

**Entregáveis** (detalhados em 2027-01-01):

- ADR 0009 — Sessão no navegador.
- Token de renovação em cookie na Api (login, renovação e saída), com os testes
  ajustados.
- Projeto Angular `erp-web` em `frontend/`, criado via `npx`, com a versão major fixada,
  o Angular Material, o ESLint e o Prettier.
- Estrutura core/shared/features.
- Login.
- Interceptor que anexa o token (e nunca a empresa).
- Guards e layout.
- Comandos do frontend no `CLAUDE.md` e no README.

**Decisões técnicas** (aprovadas em 2027-01-01; a sessão no navegador está no
[ADR 0009](adr/0009-sessao-no-navegador.md), aceito em 2027-01-01):

- **Versão (PENDÊNCIA-12):** Angular 22, a versão ativa em 2027-01-01 (22.3.4, sem versão
  23 publicada), com o major fixado no `npx @angular/cli@22` e no `^22` do
  `package.json`, e o `package-lock.json` versionado. Descartados: versões exatas, sem
  `^`, e esperar o Angular 23.
- **Projeto:** workspace direto em `frontend/`, com o nome `erp-web`, sem Git próprio e
  sem SSR, e estilos em SCSS. Descartado: workspace em `frontend/erp-web/`.
- **Configuração (PENDÊNCIA-11):** o `.editorconfig` gerado pelo `ng new` é apagado, e
  vale o da raiz; o `.prettierrc` gerado é mantido; ESLint pelo `angular-eslint`, com as
  regras recomendadas do Angular e do typescript-eslint; `npm run lint`, com zero avisos,
  e `npm run format:check` são verificações obrigatórias, como o estilo no build do
  backend; o `.gitignore` gerado fica em `frontend/`, e a `.vscode/` gerada é apagada.
  Descartados: manter o `.editorconfig` gerado, o Prettier só no editor, o projeto sem
  ESLint e a `.vscode/` no repositório.
- **Biblioteca de componentes (PENDÊNCIA-10):** Angular Material, com o tema
  personalizado do Material 3 em SCSS; o campo com máscara e o envio da foto, que ele não
  tem, são decididos na Etapa 08. Descartados: PrimeNG, com licença comercial desde a
  versão 21 e chave de licença renovada todo ano; só o CDK, com estilos próprios; e CSS
  com um tema pronto.
- **Sessão no navegador (PENDÊNCIA-18):** token de acesso só na memória; token de
  renovação em cookie `HttpOnly`, `Secure` e `SameSite=Strict`, restrito a
  `/api/identidade`, gravado pela Api no login e na renovação, fora do corpo, e lido na
  renovação e na saída, que exigem um cabeçalho próprio contra CSRF; as renovações de abas
  diferentes são feitas uma de cada vez (`navigator.locks`), para que a rotação não
  encerre a sessão (RN-ID-12). A mudança fica na Api, sem alterar as regras da sessão; a
  Application da Identidade só passa a informar o fim da sessão, usado no prazo do
  cookie. O ADR 0009 completa o
  [ADR 0005](adr/0005-identidade-e-autenticacao.md), que deixou a guarda para esta etapa,
  e registra a premissa de que, na publicação, o frontend e a API ficam na mesma origem
  ou no mesmo site. Descartados: os dois tokens só na memória e o token de renovação no
  `sessionStorage` ou no `localStorage`.
- **Conexão no desenvolvimento:** proxy do `ng serve` de `/api` para
  `https://localhost:7118`, sem CORS na API; o `ng serve` roda em `http://localhost:4200`,
  e o trecho até a API é HTTPS ([ADR 0008](adr/0008-conexao-so-por-https.md)).
  Descartados: CORS na API e HTTPS no `ng serve` com o certificado do .NET exportado.
- **Estado e estrutura:** serviço da sessão com signals, sem biblioteca de estado; pastas
  `core/` (sessão, HTTP, guards e layout), `shared/` e `features/` (login e início, com
  lazy loading); locale `pt-BR`. Descartado: NgRx.
- **Interceptor:** anexa o token só às chamadas relativas a `/api/`, exceto
  `api/identidade/*`, e nunca anexa a empresa; renova sob demanda, quando o token vence em
  menos de 30 segundos e uma vez depois de um 401, com uma única repetição da requisição;
  com a renovação recusada, a sessão é limpa e o usuário vai para o login. Descartado:
  token em toda requisição e renovação por temporizador.
- **Rotas e layout:** `/login` aberta; as demais rotas dentro do layout, com o guard que
  tenta restaurar a sessão pelo cookie e guarda o endereço pedido, aceito depois só se for
  rota interna; barra com o nome do usuário, a razão social da empresa e Sair; menu
  lateral; o login mostra a mensagem da recusa da API, sem repetir as regras da RF-ID-01.
  Descartado: layout só com a barra até a Etapa 08.
- **Testes:** Vitest com `TestBed` e o `HttpTestingController`, no `ng test`, e cada teste
  cita o critério CA-E07 que cobre; ponta a ponta na Etapa 09; o fluxo real é verificado
  manualmente (CA-E07-15). Descartado: testes de ponta a ponta já nesta etapa.
- **Comprovação:** todo teste novo, do backend e do frontend, é comprovado falhando com
  uma alteração descartável, desfeita antes do commit.

**Atividades** (planejamento aprovado em 2027-01-01):

- [x] **7.1** — Planejamento no roteiro · Concluída em 2027-01-01
- [x] **7.2** — ADR 0009 (sessão no navegador), com o status *Proposta*, aceito antes do
  código · Concluída em 2027-01-01
- [x] **7.3** — Token de renovação em cookie na Api · Concluída em 2027-01-01
  - A Application informa o fim da sessão, usado só no prazo do cookie; o corpo do login
    e da renovação passa a ser o `AcessoConcedidoResponse`, da Api, sem o token de
    renovação.
  - Convenção do `Response` acrescentada ao `CLAUDE.md`.
- [x] **7.4** — Criação e configuração do projeto · Concluída em 2027-01-01
  - Roboto servida pelo próprio ERP, sem o Google Fonts; a origem dos ícones fica para
    a atividade 7.6.
  - ESLint com os conjuntos gerados pelo `angular-eslint` e nenhum aviso aceito.
  - Real (`BRL`) como moeda padrão, junto com o locale `pt-BR`.
  - Scripts de instalação de quatro dependências indiretas negados no `package.json`.
- [x] **7.5** — Sessão e interceptor · Concluída em 2027-01-01
  - Inclui o proxy do `ng serve`, previsto para a 7.4 e não feito nela.
  - A renovação é compartilhada pelas chamadas da mesma aba; só as recusas da API
    encerram a sessão, e com o servidor indisponível ela continua.
  - A mensagem da recusa vai para o login no estado da navegação, fora do endereço.
  - Sem `navigator.locks`, a renovação é feita sem o bloqueio entre abas (gatilho de
    revisão do ADR 0009).
- [x] **7.6** — Login, guards e layout · Concluída em 2027-01-02
  - Ícones em SVG do pacote `@material-symbols/svg-400`, servidos pelo próprio ERP: o
    build copia só os ícones listados no `angular.json`, sem o Google Fonts.
  - O endereço pedido vai no parâmetro `retorno` do login e só é aceito quando é rota
    interna; com o servidor indisponível, o guard leva ao login com a mensagem própria.
  - Menu lateral fixo, com o item "Início"; o menu em telas estreitas, o tema e uma
    página "não encontrada" ficam para a Etapa 08, e um endereço inexistente leva ao
    início.
  - Formulário reativo no login, sem as regras da RF-ID-01 no frontend.
- [x] **7.7** — Fechamento · Concluída em 2027-01-02
  - O Sair passa pelo bloqueio entre abas e espera a renovação em andamento.
  - A renovação recusada com 403 leva ao login com a mensagem da API; só o 401 vai sem
    mensagem.

Os critérios de aceitação técnicos da etapa (CA-E07-01 a CA-E07-15) são verificados nas
atividades 7.3 a 7.7.

Na atividade 7.3, em 2027-01-01, foram validados:

- **CA-E07-03:** o login aceito grava o cookie `erp-renovacao` com `HttpOnly`, `Secure`,
  `SameSite=Strict`, `Path=/api/identidade` e o prazo no fim da sessão, e o corpo traz só
  o token de acesso, o prazo dele, o nome do usuário e a razão social da empresa; as
  recusas do login não gravam o cookie.
- **CA-E07-04:** a renovação sem corpo, só com o cookie e o cabeçalho próprio, troca o
  cookie sem estender o prazo; o cookie anterior, apresentado de novo, é recusado e
  encerra a sessão, e a renovação sem o cookie recebe a recusa da sessão encerrada.
- **CA-E07-05:** a saída responde 204 e apaga o cookie com o mesmo `Path`, e a renovação
  com o token anterior é recusada; sem o cookie, ou com um valor nunca emitido, a saída
  também responde 204.
- **CA-E07-06:** sem o cabeçalho próprio, a renovação e a saída recebem 400 com o erro
  `Requisicao.CabecalhoDeSessaoAusente`, sem `Set-Cookie`, e o mesmo token continua
  renovando.

Cada critério foi comprovado com uma alteração descartável no controller, desfeita antes
do commit: o cookie sem `HttpOnly` ou sem prazo, o DTO no corpo, a renovação e a saída
sem conferir o cabeçalho e a saída sem apagar o cookie.

Na atividade 7.4, em 2027-01-01, foram validados:

- **CA-E07-01:** os pacotes `@angular/*` estão no major 22, o `package-lock.json` está
  versionado, o `frontend/` não tem Git próprio nem SSR, e o build, os testes, o lint e
  a conferência da formatação terminam sem erro e sem aviso.
- **CA-E07-02:** aspas duplas e uma linha acima de 100 caracteres reprovam o
  `format:check`, e um `any` explícito e um aviso reprovam o `lint`; não existem
  `frontend/.editorconfig` nem `frontend/.vscode/`, e o `.angular/cache` é ignorado.
- **CA-E07-14:** datas, números e valores em reais saem no formato `pt-BR`
  (`31/12/2026`, `1.234,56` e `R$ 1.234,56`).

Cada critério foi comprovado com uma alteração descartável, desfeita antes do commit:
o locale retirado, e o código fora do formato e das regras do ESLint.

Na atividade 7.5, em 2027-01-01, foram validados:

- **CA-E07-07:** só as chamadas a `/api/`, fora de `/api/identidade/`, levam o token, e
  nenhuma recebe a empresa, outro cabeçalho ou parâmetro do interceptor; os endereços
  externos e os sem a barra inicial saem sem o token.
- **CA-E07-08:** o token que vence em menos de 30 segundos é renovado antes da chamada;
  depois de um 401, a chamada é renovada e repetida uma só vez, e o segundo 401 chega a
  quem chamou.
- **CA-E07-09**, na parte do interceptor: a renovação recusada limpa a sessão e leva ao
  login com o `title` da recusa; a tela que o mostra é da atividade 7.6.
- **CA-E07-10:** duas instâncias do bloqueio entre abas, com o mesmo gerenciador, fazem
  a renovação uma de cada vez, com o nome `erp-renovacao`.

Cada critério foi comprovado com uma alteração descartável, desfeita antes do commit:
o token para qualquer endereço, a renovação fora do bloqueio, a repetição em laço e a
navegação ausente, entre outras.

Na atividade 7.6, em 2027-01-01, foram validados:

- **CA-E07-09**, na parte de tela: a mensagem recebida no estado da navegação aparece
  no login, e um valor que não é texto é ignorado.
- **CA-E07-11:** sem sessão na memória, o guard renova pelo cookie e abre a rota; com a
  renovação recusada, leva ao login com o endereço pedido no `retorno`, e com o servidor
  indisponível, também com a mensagem própria; depois do login aceito, volta ao endereço
  pedido, e `//exemplo.com`, `/\exemplo.com`, `https://exemplo.com` e um valor ausente
  levam ao início; com sessão, `/login` e um endereço inexistente levam ao início.
- **CA-E07-12:** o Entrar fica desabilitado até a resposta; a recusa mostra o `title`
  da API, inclusive no 429, e a API fora do ar mostra a mensagem de servidor
  indisponível; o e-mail vazio é enviado e recusado pela API.
- **CA-E07-13:** a barra mostra o nome do usuário, a razão social da empresa e o Sair,
  e o menu tem o item "Início"; o Sair chama a saída da API, limpa a memória e vai para
  o login, também quando a chamada falha ou o servidor não responde.

Cada critério foi comprovado com uma alteração descartável, desfeita antes do commit:
a regra do retorno aceitando `//` e `/\`, as rotas sem os guards, o Entrar sem o
`disabled` e o Sair sem a saída pela API, entre outras.

Na atividade 7.7, em 2027-01-02, foram validados:

- **CA-E07-15:** com a API e o `ng serve` rodando, o login no navegador abriu o layout; a
  página recarregada e uma segunda aba continuaram com a sessão; depois de mais de 15
  minutos, as duas seguiram funcionando, com a renovação aceita; depois do Sair, a rota
  protegida levou ao login; o `document.cookie` não mostrou o token de renovação, e as
  requisições não levaram a empresa. Verificação manual, feita pelo desenvolvedor.
- **CA-E07-11**, com a correção do fechamento: a renovação recusada com 403 leva ao login
  com o `retorno` e a mensagem da API.
- **CA-E07-13**, com a correção do fechamento: o Sair pedido durante uma renovação espera
  ela terminar, e a sessão não volta.

Os dois testes novos foram comprovados falhando antes da correção.

**Pontos da atividade 7.7:**

- O `/security-review` da etapa não teve achados.
- Do `/code-review`, foram corrigidos na branch o Sair desfeito por uma renovação em
  andamento e o login sem a mensagem do 403; não se confirmou, no `ng serve` sem a API, a
  resposta 500 do proxy (ele responde 502, já tratado como servidor indisponível); ficaram
  para a Etapa 08 o `retorno` na ida ao login pelo interceptor (PENDÊNCIA-24) e o relógio
  da máquina adiantado (PENDÊNCIA-25).

**Decisões pendentes:** nenhuma; a PENDÊNCIA-10, a PENDÊNCIA-11, a PENDÊNCIA-12 e a
PENDÊNCIA-18 foram decididas em 2027-01-01 e estão em "Resolvidas".

**Ponto da atividade 5.6:** o token de renovação vai e volta no corpo JSON. A etapa decide
onde o frontend o guarda, por exemplo só em memória, e reavalia o cookie `HttpOnly`.
Decidido no planejamento, em 2027-01-01: cookie `HttpOnly` (decisões técnicas, "Sessão no
navegador"). Aplicado na Api na atividade 7.3, em 2027-01-01.

**Definition of Done** (aprovada em 2027-01-01):

- [x] `dotnet build` e `dotnet test` verdes, sem avisos.
- [x] `ng build`, `npm test`, `npm run lint` e `npm run format:check` verdes, sem avisos.
- [x] CA-E07-01 a CA-E07-15 validados, com a evidência registrada.
- [x] ADR 0009 com o status *Aceita* antes do código da atividade 7.3, e a tabela de ADRs
  do `CLAUDE.md` atualizada.
- [x] PENDÊNCIA-10, PENDÊNCIA-11, PENDÊNCIA-12 e PENDÊNCIA-18 em "Resolvidas".
- [x] `CLAUDE.md` e README com os comandos do frontend; README com o Angular Material na
  stack; seção 8 deste roteiro com as verificações do frontend.
- [x] Revisão do diff, `/code-review` e `/security-review` feitos antes do merge.
- [x] Etapa integrada à `main`.

---

### Etapa 08 — Funcionalidade Pessoas no frontend

**Status:** 🔵 Em andamento, na branch `etapa/08-funcionalidade-pessoas-frontend`.
Iniciada em 2027-01-02; atividades 8.1 a 8.3 concluídas.

**Objetivo:** implementar no frontend os fluxos do Cadastro de Pessoas definidos na Etapa 01.

**Dependências:** Etapas 06 e 07.

**Entregáveis** (detalhados em 2027-01-02):

- Sessão: o `retorno` na ida ao login pelo interceptor e o prazo do token pelo tempo
  restante (PENDÊNCIA-24 e PENDÊNCIA-25).
- Layout: menu em telas estreitas, item "Pessoas" e página "não encontrada".
- `PessoasClient`, com os tipos e as chamadas da API de Pessoas escritos à mão.
- Listagem com busca, filtros, paginação e estado no endereço.
- Exclusão, restauração e exclusão definitiva pela listagem, com confirmação.
- Formulário de cadastro, edição e consulta só de leitura da pessoa excluída, com os
  papéis, os endereços, os contatos, as máscaras e a foto.
- Busca por CEP e consulta de CNPJ (RF-02 e RF-03).
- Testes de componentes e serviços com Vitest.

**Decisões técnicas** (aprovadas em 2027-01-02):

- **Telas e rotas:** `/pessoas` (listagem), `/pessoas/nova` (cadastro) e `/pessoas/:id`
  (edição e, para a pessoa excluída, consulta só de leitura, sem Salvar, como pede o
  RF-10; a pessoa inexistente ou de outra empresa mostra "pessoa não encontrada"), na
  pasta `features/pessoas/`, com lazy loading. As ações do ciclo de vida ficam na
  listagem, com diálogo de confirmação (`MatDialog`); depois de salvar, a tela volta à
  listagem, com os filtros anteriores e um aviso curto (`MatSnackBar`). Menu com
  "Início" e "Pessoas"; a tela de início fica como está. Descartados: tela de consulta
  separada do formulário, as ações também no formulário, ficar no formulário depois de
  salvar e o início levando direto a `/pessoas`.
- **Cliente da API:** a escolha deixada pela Etapa 06 ("OpenAPI"): tipos e chamadas de
  `/api/pessoas` e `/api/pessoas/{id}/foto` escritos à mão no `PessoasClient`, só com o
  transporte, como o `IdentidadeClient`. Uma mudança no contrato não vira erro de
  compilação no frontend; gatilho para rever: o segundo módulo no frontend ou um desvio de
  contrato encontrado em uso. Descartados: os tipos gerados pelo `openapi-typescript` e o
  cliente inteiro gerado, como o `ng-openapi-gen`.
- **Recusas ([ADR 0006](adr/0006-formato-das-recusas-da-api.md)):** o formulário tem a
  forma do contrato, e cada motivo 400 com `campo` aparece no seu controle (por exemplo,
  `enderecos[1].cep`); o motivo sem `campo`, ou sem controle, vai para uma lista no topo,
  na ordem recebida, para que nenhum motivo da RN-24 se perca. No 409, a mensagem da API
  fica no topo, o digitado continua, e "Abrir de novo" recarrega a pessoa (RNF-03); no
  404, "pessoa não encontrada" substitui o formulário; com o servidor fora do ar, a
  mensagem própria fica no topo, e o digitado continua. A recusa de uma ação da listagem
  aparece num aviso, e a listagem é recarregada. Descartados: todos os motivos só no
  topo, recarregar a pessoa automaticamente no 409 e a recusa da ação dentro do diálogo.
- **Formulário:** um só formulário para o cadastro e a alteração (PENDÊNCIA-01), em
  página única, com as seções na ordem da seção 5 dos requisitos e dos motivos da RN-24:
  dados da pessoa, documento e dados fiscais, papéis (DECISÃO-01 e RN-15 a RN-20),
  endereços e contatos (RN-21 a RN-23). Rótulos conforme o tipo ("Nome" ou "Razão
  social", "CPF" ou "CNPJ" e os demais) e aviso de revisão na troca de tipo de uma pessoa
  já cadastrada (RN-24). Cada papel tem uma marcação; desmarcado, vai `null` (retirada,
  RN-29), e o papel retirado, remarcado, recebe os dados guardados para revisão. A
  condição de pagamento (RN-16) não aparece, e o valor guardado volta sem mudança na
  alteração. Descartado: abas (`MatTabs`), que escondem o erro de uma aba fechada.
- **Validação no frontend:** só o que não se consegue enviar (data incompleta ou
  inexistente e número que não se lê), com o erro no campo; as regras de negócio
  (obrigatório, tamanho, faixa, formato do e-mail e dígito verificador) ficam com a API,
  como no login da Etapa 07. Descartado: repetir as RN-01 a RN-23 no frontend.
- **Máscaras:** diretiva própria em `shared/mascaras/`, sem pacote e sem calendário
  (custo aceito da PENDÊNCIA-10): CPF ou CNPJ conforme o tipo, CEP, celular e telefone,
  data em DD/MM/AAAA, convertida em AAAA-MM-DD, e valores em pt-BR, convertidos em número
  sem arredondar. Gatilho para rever: um pedido de calendário ou uma máscara nova de regra
  complexa. Descartados: `ngx-mask`, `MatDatepicker` com adaptador de datas e a
  formatação só ao sair do campo.
- **Vendedor responsável:** autocomplete pela listagem (papel Vendedor, situação `Ativas`
  e o termo), com o nome e o documento; na edição, com o papel Vendedor marcado, a opção
  "Esta pessoa" (RN-16). A aptidão é conferida pela API, e o vendedor inativo aparece nas
  opções e é recusado ao salvar. Descartada: lista suspensa com todos os vendedores.
- **Foto ([ADR 0007](adr/0007-armazenamento-da-foto-da-pessoa.md)):** a foto escolhida,
  ou a remoção, é enviada no mesmo Salvar, logo depois da pessoa aceita; com a pessoa
  gravada e a foto recusada, abre o formulário da pessoa gravada, com o motivo no topo.
  Pré-visualização por URL de objeto (CA-37), e a foto guardada é lida com o token, como
  blob; sem conferência de formato ou tamanho no frontend (RN-08), sem redimensionar nem
  comprimir. Descartados: o envio ao escolher o arquivo, a volta à listagem quando só a
  foto falha e a conferência de tamanho e tipo antes da pré-visualização.
- **Consultas externas (RF-02 e RF-03):** busca por CEP no ViaCEP, que sempre devolve o
  código IBGE, e consulta de CNPJ na BrasilAPI, chamadas pelo frontend (PENDÊNCIA-16) em
  HTTPS, sem o token, cada uma num adaptador que devolve um tipo do ERP, para que a troca
  de serviço mude um só arquivo. A busca por CEP roda ao sair do campo, só com o CEP no
  formato da RN-21 e alterado desde a última busca; a consulta de CNPJ, pelo botão
  "Consultar CNPJ", habilitado para a pessoa jurídica (CA-76). Os dados dos sócios não
  são lidos, e a resposta que chega depois de o CEP ou o CNPJ mudar é descartada. Se o
  ERP passar a ter CSP, o `connect-src` libera os dois serviços. Descartados: a BrasilAPI
  também para o CEP (o código IBGE depende do provedor), a CNPJá aberta (fica como
  substituta, trocando só o adaptador), a CNPJ.ws pública (3 consultas por minuto), a
  busca ao completar os oito dígitos e um botão de busca em cada endereço.
- **Listagem:** o estado fica no endereço (`busca`, `situacao`, `papel` e `pagina`), só
  com os valores diferentes do padrão; um valor desconhecido vale o padrão, e o endereço é
  corrigido sem nova entrada no histórico. A busca sai 500 ms depois da última tecla, e os
  filtros, na hora. Tabela (`MatTable`) na ordem da API (RF-09), com os dados formatados
  na tela; `MatPaginator` com "Página X de Y", só anterior e seguinte; as ações de cada
  linha em botões de ícone, com `aria-label` e dica. Descartados: o estado num serviço em
  memória, a busca só com Enter ou botão, a paginação própria e o menu "⋮" por linha.
- **Avisos da restauração (RN-27):** no `MatSnackBar`: sem avisos, "Pessoa restaurada.";
  com avisos, o texto de cada um, com o botão "Fechar", sem sumir sozinho. Descartado: um
  segundo diálogo, depois do de confirmação.
- **Sessão (PENDÊNCIA-24 e PENDÊNCIA-25):** a renovação recusada durante uma chamada leva
  ao login com o `retorno` da tela atual, pela regra do guard da sessão; a sessão guarda
  o prazo do token como tempo restante, calculado pelo cabeçalho `Date` da resposta e
  contado com `performance.now()`, e, sem o `Date`, vale o cálculo atual. Sem mudança na
  API nem no [ADR 0009](adr/0009-sessao-no-navegador.md). Gatilho para rever: a
  publicação atrás de um proxy que remova o `Date`. Descartados: o login num diálogo
  sobre a tela atual, a duração do token informada pela API e o prazo lido de dentro do
  token.
- **Layout:** mantido o da Etapa 07 (barra no topo e menu lateral); abaixo de 960 px, o
  menu fica recolhido, aberto por cima do conteúdo pelo botão da barra, e a razão social
  da empresa some; tema atual (Material 3, paletas `azure` e `blue`), só no modo claro. O
  endereço inexistente mostra "Página não encontrada" dentro do layout, com o guard da
  sessão, o que muda o comportamento do CA-E07-11. As telas de Pessoas não dependem do
  layout: sem largura fixa que conte com o menu, sem cor escrita no código (só as
  variáveis `--mat-sys-*`) e sem nada da barra ou do menu; assim, trocar o layout depois
  é um detalhe de implementação, sem ADR. Descartados: outras quatro estruturas de
  layout, o menu fixo sempre, o modo claro e escuro conforme o sistema, outras paletas e
  cores de marca, e o endereço inexistente levando ao início.
- **Testes:** Vitest com `TestBed` e o `HttpTestingController`, como na Etapa 07; cada
  teste cita por comentário o critério que cobre, CA-E08 ou critério de interface dos
  requisitos; o fechamento confere por busca que cada critério de interface está num
  `.spec.ts` e existe nos requisitos, sem `it.skip`, `describe.skip` nem `.only`; o fluxo
  real, com os serviços externos, é verificado manualmente (CA-E08-20). Descartado: o
  identificador no nome do teste.
- **Comprovação:** todo teste novo é comprovado falhando com uma alteração descartável,
  desfeita antes do commit.

**Atividades** (planejamento aprovado em 2027-01-02):

- [x] **8.1** — Planejamento no roteiro · Concluída em 2027-01-02
- [x] **8.2** — Sessão: o `retorno` na ida ao login pelo interceptor e o prazo do token
  pelo tempo restante · Concluída em 2027-01-02
  - O guard da sessão e o interceptor montam o `retorno` pela mesma função; já no login,
    a renovação recusada não leva a outra navegação.
  - O prazo do token conta pelo cabeçalho `Date` e, sem ele, pelo relógio da máquina.
    Custo aceito: em alguns navegadores, o tempo não conta com o computador suspenso, e a
    primeira chamada depois disso pode receber 401, seguido da renovação e da repetição.
  - A conferência do cabeçalho `Date` no fluxo real fica na verificação manual da 8.10.
- [x] **8.3** — Layout: menu em telas estreitas, página "não encontrada" e o teste do
  CA-E07-11 ajustado · Concluída em 2027-01-02
  - O botão "Abrir menu" abre e fecha o menu, com o `aria-expanded`; abaixo de 960 px, a
    razão social sai da tela.
  - A página "não encontrada" é a última rota dentro do layout, e as rotas de Pessoas
    entram antes dela.
  - Com sessão, o `/login` continua levando ao início (CA-E07-11), e o endereço
    inexistente segue o CA-E08-04.
- [ ] **8.4** — Cliente da API e listagem: `PessoasClient`, rota `/pessoas`, item
  "Pessoas" no menu, filtros, busca, paginação e estado no endereço
- [ ] **8.5** — Ações da listagem: excluir, restaurar e excluir definitivamente, com os
  diálogos de confirmação e a consulta prévia dos vínculos
- [ ] **8.6** — Formulário: dados da pessoa, documento e dados fiscais, endereços e
  contatos; máscaras; cadastro, edição e modo só de leitura; recusas
- [ ] **8.7** — Papéis no formulário: os cinco papéis, a retirada e a reinclusão, e o
  vendedor responsável
- [ ] **8.8** — Foto da pessoa
- [ ] **8.9** — Consultas externas: busca por CEP e consulta de CNPJ
- [ ] **8.10** — Fechamento: verificação manual do fluxo real, conferência da
  rastreabilidade, revisão do diff, `/code-review`, `/security-review` e atualização dos
  documentos

Os critérios de aceitação técnicos da etapa (CA-E08-01 a CA-E08-20) são verificados nas
atividades 8.2 a 8.10.

Os critérios de interface dos [requisitos](requisitos/cadastro-pessoas.md) são
classificados assim, e cada um é citado no teste que o cobre:

- **8.4:** CA-376 a CA-382, CA-388 a CA-390, CA-404, CA-405, CA-418 e CA-420; a navegação
  entre as páginas dos CA-415 a CA-417; a parte de interface dos CA-436 e CA-441.
- **8.5:** CA-292 e CA-310; a parte de interface dos CA-291, CA-309, CA-368 e CA-369
  (confirmação e texto do aviso) e dos CA-362, CA-365 e CA-372.
- **8.6:** CA-275 a CA-277; a parte de interface dos CA-23, CA-24, CA-273 e CA-274; o
  CA-475.
- **8.7:** CA-430.
- **8.8:** CA-37.
- **8.9:** CA-75 a CA-79, CA-203 a CA-211, CA-213, CA-215, CA-216 e CA-494.

São 56 critérios, todos conferidos nos requisitos. Na conferência dos requisitos contra os
`Trait` do backend, no planejamento, os CA-430, CA-436, CA-441 e CA-475 estavam sem teste
e sem etapa no roteiro, e a parte de tela dos CA-362, CA-365 e CA-372 não estava citada;
os sete entraram nesta etapa. No CA-436 e no CA-441, a tela mostra o que a API devolve, e
a separação entre as empresas já é provada pelos testes de isolamento da Etapa 06. Os
critérios da identidade já têm `Trait`, e nenhum fica para esta etapa; os CA-452 a CA-456
(RNF-04) são da nova medição de desempenho (Etapa 09).

**Decisões pendentes:** nenhuma; a PENDÊNCIA-24 e a PENDÊNCIA-25 foram decididas em
2027-01-02 e estão em "Resolvidas".

**Definition of Done** (aprovada em 2027-01-02):

- [ ] `dotnet build` e `dotnet test` verdes, sem avisos, e nenhum arquivo de `backend/`
  alterado na etapa.
- [ ] `ng build`, `npm test`, `npm run lint` e `npm run format:check` verdes, sem avisos.
- [ ] CA-E08-01 a CA-E08-20 validados, com a evidência registrada.
- [ ] Critérios de interface dos requisitos cobertos: cada um citado num `.spec.ts` e
  existente nos requisitos, conferido por busca no fechamento, sem `it.skip`,
  `describe.skip` nem `.only` nos testes.
- [ ] PENDÊNCIA-24 e PENDÊNCIA-25 em "Resolvidas".
- [ ] Revisão do diff, `/code-review` e `/security-review` feitos antes do merge.
- [ ] Etapa integrada à `main`.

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

Os testes de isolamento (TESTE-01 a TESTE-10), com a etapa de implementação de cada um,
estão no [ADR 0003](adr/0003-multi-tenancy.md), seção 4.

---

## 7. Decisões pendentes

**Nenhum item desta seção é uma decisão aprovada.** Quando tomada, a decisão sai daqui e é
registrada:

- num **ADR**, se atender aos critérios do
  [ADR 0001](adr/0001-registrar-decisoes-arquiteturais.md): é difícil de reverter, afeta mais
  de um módulo ou camada, ou alguém provavelmente vai perguntar "por que foi feito assim?";
- caso contrário, no documento da etapa correspondente (por exemplo, nos requisitos).

### Revisão da metodologia de trabalho

**PENDÊNCIA-14 — Skills e biblioteca de prompts reutilizáveis**

- **Descrição:** avaliar, em conjunto, se os procedimentos de [`processo/`](processo/) devem
  ser oferecidos também como Skills do Claude Code e se vale manter uma biblioteca de
  modelos de prompt para iniciar, verificar e fechar atividades.
- **Resolução:** avaliação posterior, em decisão separada.

### Adiadas

**PENDÊNCIA-13 — Row-Level Security do SQL Server**

- **Descrição:** RLS (segurança por linha no banco) como defesa adicional.
- **Resolução:** adiada; só com ADR próprio, quando ocorrer um dos gatilhos de revisão do
  [ADR 0003](adr/0003-multi-tenancy.md).

**PENDÊNCIA-19 — Retenção das sessões da Identidade**

- **Descrição:** cada login cria uma linha em `identidade.Sessoes`, e nada a apaga. A
  renovação examina só as sessões em vigor, então o crescimento não a afeta, mas a tabela
  cresce sem limite.
- **Resolução:** adiada; antes da primeira publicação, com o prazo de retenção definido
  nos requisitos da identidade.
- **Alternativas a avaliar:** exclusão em lote na lista permitida, com teste próprio, ou
  rotina de manutenção no banco.

**PENDÊNCIA-20 — Origem das requisições atrás de proxy reverso**

- **Descrição:** o limite de tentativas de login conta por endereço de origem
  (RNF-ID-01). Atrás de um proxy reverso, o endereço visto pela API é o do proxy, e todas
  as origens dividiriam a mesma contagem.
- **Resolução:** adiada; antes da primeira publicação, com a configuração dos cabeçalhos
  encaminhados e a lista de proxies confiáveis.
- **Origem:** mapeamento da sessão, na atividade 5.5, em 2026-12-28.

**PENDÊNCIA-21 — Sessão criada durante a redefinição de senha**

- **Descrição:** um login que conferiu a senha anterior antes da gravação da redefinição
  grava a sessão depois dela; a renovação não confere a troca de senha, e a sessão vale
  até 12 horas (RN-ID-17).
- **Resolução:** adiada; antes da primeira publicação, com o critério correspondente nos
  requisitos da identidade.
- **Alternativas a avaliar:** data da última troca de senha no usuário, conferida na
  renovação contra a criação da sessão; carimbo de segurança do usuário copiado na
  sessão.
- **Origem:** `/code-review` do fechamento da Etapa 05, em 2026-12-29.

**PENDÊNCIA-22 — Limite das renovações**

- **Descrição:** a renovação e a saída não têm limitador, e a lista de hashes trocados da
  sessão cresce sem limite; a busca pelo hash examina a lista de todas as sessões em
  vigor.
- **Resolução:** adiada; antes da primeira publicação, junto com a PENDÊNCIA-19.
- **Alternativas a avaliar:** limitador nos endpoints de renovação e de saída; intervalo
  mínimo entre renovações no domínio; teto da lista, com a sessão encerrada ao atingi-lo.
- **Origem:** `/code-review` do fechamento da Etapa 05, em 2026-12-29.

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
  técnico está nas decisões técnicas da Etapa 04 (exclusão) e no
  [ADR 0004](adr/0004-exclusao-logica-sem-interceptor.md): filtro nomeado sobre a marca de
  excluída, sem interceptor de exclusão lógica, e exclusão definitiva com cascata nas
  partes.
- **PENDÊNCIA-05 — Filtros, ordenação, paginação e busca sem acento:** resolvida em
  2026-12-21 pelos RF-04 a RF-10 dos [requisitos](requisitos/cadastro-pessoas.md):
  filtros pelo RF-05 e pelo RF-07; busca sem acento pelo RF-06; ordenação pelo RF-09;
  paginação pelo RF-08, por número de página e com tamanho fixo de 10. Como o usuário não
  escolhe o tamanho, não há tamanho máximo no requisito. Também não há limite técnico na
  API, porque o tamanho não é parâmetro (decisões técnicas da Etapa 06, "Tamanho da
  página", em 2026-12-29). O mecanismo está nas decisões técnicas da Etapa 04 (busca e
  ordenação): collation sem acento no nome e no nome fantasia, desempate pelo `Id` e
  paginação por offset.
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
- **PENDÊNCIA-09 — Modelo detalhado de multi-tenancy:** resolvida em 2026-12-25 pelo
  [ADR 0003](adr/0003-multi-tenancy.md): banco compartilhado, com `TenantId` em todas as
  tabelas com dono; uma empresa por usuário (QUESTÃO-01 dos requisitos); empresa vinda
  só do token; empresa enviada pelo cliente ignorada por construção (TESTE-04); filtros
  nomeados, interceptor, chaves compostas e exceções controladas por lista permitida.
- **PENDÊNCIA-06 — Representação dos papéis no domínio e no banco:** resolvida em
  2026-12-25. A parte de domínio foi decidida em 2026-12-22 (ver "Decisões de modelagem"
  da Etapa 03), e a parte do banco, nas decisões técnicas da Etapa 04 (papéis): uma tabela
  por papel, com o próprio `Id`, FK composta `(TenantId, PessoaId)` e índice único
  `(TenantId, PessoaId)` (1:0..1). A hipótese foi confirmada.
- **PENDÊNCIA-15 — Robustez da varredura de `IgnoreQueryFilters()`:** resolvida em
  2026-12-25 nas decisões técnicas da Etapa 04 (exceções controladas) e implementada na
  atividade 4.4: varredura sintática com o Roslyn, que resiste às variações de formatação,
  com a lista permitida comparada sem diferenciar maiúsculas de minúsculas; o TESTE-08
  passou a cobrir todas as exceções controladas (ADR 0003, seção 4).
- **Prazo do token de acesso, renovação e bloqueio imediato (ADR 0003, seção 2.3):**
  resolvida em 2026-12-27 nas decisões técnicas da Etapa 05 ("Prazo e renovação") e no
  [ADR 0005](adr/0005-identidade-e-autenticacao.md), seção 6: token de acesso de 15
  minutos; token de renovação rotativo, guardado como hash, válido por até 12 horas, que
  confere de novo o usuário e a empresa a cada renovação; a saída revoga o token de
  renovação; sem bloqueio imediato, e o token de acesso já emitido vale até expirar. As
  regras para o usuário estão nos [requisitos da identidade](requisitos/identidade.md)
  (RN-ID-11 a RN-ID-13, RF-ID-02 e RF-ID-03).
- **PENDÊNCIA-16 — Etapa das consultas externas (RF-02 e RF-03):** resolvida em
  2026-12-29 nas decisões técnicas da Etapa 06 ("Consultas externas"): a consulta de CNPJ
  e a busca por CEP são chamadas pelo frontend, e os critérios do RF-02 e do RF-03 ficam
  na Etapa 08, exceto a gravação do endereço com CEP não encontrado ou com a busca
  indisponível, coberta na Etapa 06. A hipótese foi confirmada. Alternativa descartada: um
  endpoint da API que repassa a consulta. Custo aceito: o serviço precisa aceitar CORS e
  não ter chave secreta, e trocar de serviço muda o frontend.
- **PENDÊNCIA-23 — Foto da pessoa:** resolvida em 2026-12-29 pelo
  [ADR 0007](adr/0007-armazenamento-da-foto-da-pessoa.md): a foto fica no banco do
  módulo, numa tabela própria; é enviada, lida e removida por rotas próprias, com o corpo
  binário, fora do JSON do cadastro; e o formato e o tamanho são verificados no domínio,
  pela assinatura do arquivo. O código entrou na atividade 6.7, incluída na Etapa 06 e
  concluída em 2026-12-31, que cobriu os CA-34 a CA-36 e CA-464 a CA-466. Alternativas
  descartadas: disco ou
  serviço de armazenamento, coluna na tabela da pessoa, Base64 no JSON e o código ainda na
  atividade 6.4. Custo aceito: o banco cresce com as fotos, e o cadastro com foto faz duas
  requisições.
- **PENDÊNCIA-17 — Chave clusterizada com o `Guid` versão 7:** resolvida em 2026-12-31,
  na atividade 6.10, pela medição (decisões técnicas da Etapa 06, "Chave clusterizada"): a
  chave atual foi mantida, com a pessoa clusterizada por `(TenantId, Id)` e as tabelas
  filhas por `(TenantId, PessoaId, Id)`. Na base gerada, os índices clusterizados ficam
  com cerca de 99% de fragmentação e de 60% a 70% de ocupação das páginas, e os limites do
  RNF-04 foram atendidos assim. Com os índices reconstruídos, a listagem e a busca
  continuaram fora do limite; as correções foram nos índices e na busca, sem trocar a
  chave (atividade 6.10). Alternativas descartadas: gerar o `Id` na ordem do SQL Server e
  trocar a chave clusterizada. Custo aceito: as tabelas ocupam mais páginas do que
  ocupariam com inserções no fim do índice; na primeira medição, o índice clusterizado da
  pessoa tinha 47.448 páginas como gerado e 30.838 reconstruído.
- **PENDÊNCIA-12 — Versão do Angular:** resolvida em 2027-01-01 nas decisões técnicas da
  Etapa 07 ("Versão"): Angular 22, a versão ativa (22.3.4 em 2027-01-01, sem versão 23
  publicada), com o major fixado. A hipótese foi confirmada.
- **PENDÊNCIA-11 — Configuração do frontend:** resolvida em 2027-01-01 nas decisões
  técnicas da Etapa 07 ("Configuração"): o `.editorconfig` gerado pelo `ng new` é
  apagado, e vale o da raiz; o Prettier gerado é mantido, e o ESLint entra pelo
  `angular-eslint`, os dois verificados sem tolerância. Alternativas descartadas: manter
  o `.editorconfig` gerado, o Prettier só no editor e o projeto sem ESLint.
- **PENDÊNCIA-10 — Biblioteca de componentes de interface:** resolvida em 2027-01-01 nas
  decisões técnicas da Etapa 07 ("Biblioteca de componentes"): Angular Material, com o
  tema em SCSS. Alternativa descartada: PrimeNG, que desde a versão 21 tem licença
  comercial, com chave de licença renovada todo ano. Custo aceito: o campo com máscara e
  o envio de arquivo ficam por conta do projeto, na Etapa 08.
- **PENDÊNCIA-18 — Guarda do token de renovação no frontend:** resolvida em 2027-01-01
  nas decisões técnicas da Etapa 07 ("Sessão no navegador") e registrada no
  [ADR 0009](adr/0009-sessao-no-navegador.md): token de acesso na memória e token de
  renovação em cookie
  `HttpOnly`, `Secure` e `SameSite=Strict`, com um cabeçalho próprio contra CSRF.
  Alternativas descartadas: os dois tokens só na memória e o token de renovação no
  `sessionStorage` ou no `localStorage`. Custo aceito: a Api muda nesta etapa, e a
  publicação fica presa à mesma origem ou ao mesmo site.
- **PENDÊNCIA-24 — Endereço pedido na ida ao login pelo interceptor:** resolvida em
  2027-01-02 nas decisões técnicas da Etapa 08 ("Sessão"): a renovação recusada durante
  uma chamada à API leva ao login com o `retorno` da tela atual, pela mesma regra do guard
  da sessão. A alternativa avaliada foi confirmada. Alternativa descartada: o login num
  diálogo sobre a tela atual. Custo aceito: o digitado num formulário se perde na ida ao
  login. O código entrou na atividade 8.2, concluída em 2027-01-02.
- **PENDÊNCIA-25 — Relógio da máquina adiantado:** resolvida em 2027-01-02 nas decisões
  técnicas da Etapa 08 ("Sessão"): a sessão guarda o prazo do token de acesso como tempo
  restante, calculado pelo cabeçalho `Date` da resposta e contado com
  `performance.now()`; sem o `Date`, vale o cálculo atual. A alternativa avaliada foi
  confirmada. Alternativas descartadas: a duração do token informada pela API, que muda o
  contrato e o ADR 0009, e o prazo lido de dentro do token. Custo aceito: a dependência do
  cabeçalho `Date`, com precisão de um segundo. O código entrou na atividade 8.2,
  concluída em 2027-01-02.

---

## 8. Verificação contínua

Uma etapa só é concluída com o build e os testes verdes em **todos os projetos que existirem
naquele momento**:

- **Backend**, a partir da Etapa 02: `dotnet build` e `dotnet test`.
- **Frontend**, só depois de o projeto ser criado na Etapa 07: `ng build`, `npm test`,
  `npm run lint` e `npm run format:check`.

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
