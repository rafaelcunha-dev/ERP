# Requisitos — Cadastro de Pessoas

> **Status:** em elaboração (Etapa 01). \
> **Atividades concluídas:** 1.1 — Visão, fontes e glossário. \
> **Última atualização:** 2026-12-08.

**Índice**

1. [Visão](#1-visão)
2. [Fontes e convenções](#2-fontes-e-convenções)
3. [Glossário](#3-glossário)
4. [Decisões](#4-decisões)
5. [Requisitos](#5-requisitos)
6. [Fora do escopo](#6-fora-do-escopo)
7. [Questões em aberto](#7-questões-em-aberto)
8. [Matriz de rastreabilidade](#8-matriz-de-rastreabilidade)

---

## 1. Visão

Centralizar a identificação e as informações das pessoas com quem a empresa se relaciona,
evitando cadastros duplicados e atendendo às necessidades dos diferentes setores.
*[Referência]*

### Setores atendidos *[Referência]*

- **Financeiro:** dados para cobrança.
- **Vendas:** dados dos clientes para as operações comerciais.
- **Estoque e logística:** dados para entregas.
- **Contabilidade:** dados para a emissão de notas fiscais.

---

## 2. Fontes e convenções

### Origem de cada regra

Toda regra registra a sua origem:

- **[Referência]** — regra de negócio levantada no material de referência de domínio.
- **[Decisão AAAA-MM-DD]** — decisão tomada neste projeto, com a data.
- **[Lei]** — regra legal verificada, com a referência.

A implementação segue a arquitetura e a stack deste projeto ([ADRs](../adr/)).

### Identificadores

- **RF** — requisito funcional: o que o sistema faz.
- **RN** — regra de negócio: uma política da empresa que o sistema aplica.
- **RNF** — requisito não funcional: uma qualidade, como desempenho ou segurança.
- **INV** — invariante: uma regra que o domínio nunca pode violar.
- **DECISÃO-NN** — decisão tomada.
- **QUESTÃO-NN** — questão em aberto.

Os critérios de aceitação usam o formato **Dado / Quando / Então**.

---

## 3. Glossário

**Empresa (tenant)** *[Decisão 2026-12-08]* \
Empresa usuária do ERP, identificada pelo seu CNPJ, com dados isolados das demais.
Não confundir com uma pessoa jurídica cadastrada.

**Pessoa** *[Referência]* \
Registro central de uma pessoa física ou jurídica com a qual a empresa se relaciona.

**Pessoa física e pessoa jurídica** *[Referência]* \
Os dois tipos de Pessoa. O detalhamento fica na atividade 1.2.

**Papel** *[Referência]* \
Função que uma Pessoa exerce para a empresa, como Cliente ou Fornecedor. A lista e os dados
de cada papel ficam na atividade 1.4.

**Usuário do ERP** *[Referência]* \
Quem acessa o sistema. O controle de acesso não faz parte deste módulo (DECISÃO-03).

---

## 4. Decisões

**DECISÃO-01 — Cadastro unificado** *[Referência] [Decisão 2026-12-08]* \
Uma Pessoa central, com papéis.

**DECISÃO-02 — Uma empresa por tenant** *[Decisão 2026-12-08]* \
Cada tenant é uma única empresa (um CNPJ), e não um grupo empresarial.

**DECISÃO-03 — Controle de acesso fora do módulo** *[Referência] [Decisão 2026-12-08]* \
As permissões de acesso ao ERP ficam fora deste módulo. Não se define nesta etapa quem pode
cadastrar ou editar pessoas.

**DECISÃO-04 — Escopo progressivo** *[Decisão 2026-12-08]* \
Os itens que dependem de outros módulos são avaliados nas atividades correspondentes, sem
exclusão antecipada.

---

## 5. Requisitos

> Preenchidos a partir da atividade 1.2.

### 5.1 Pessoa: dados comuns, pessoa física e pessoa jurídica (atividade 1.2)

### 5.2 Documento: CPF e CNPJ (atividade 1.3)

### 5.3 Papéis (atividade 1.4)

### 5.4 Endereços e contatos (atividade 1.5)

### 5.5 Ciclo de vida (atividade 1.6)

### 5.6 Consultas (atividade 1.7)

### 5.7 Requisitos não funcionais (atividade 1.8)

---

## 6. Fora do escopo

- Controle de acesso e permissões dos usuários do ERP (DECISÃO-03).

---

## 7. Questões em aberto

**QUESTÃO-01 — Usuário em uma ou várias empresas** \
O usuário pertence a uma única empresa ou pode ter vínculo com várias? \
*Onde decidir:* marco arquitetural — Multi-tenancy (ADR 0003).

**QUESTÃO-02 — Unicidade do CPF/CNPJ** \
O mesmo CPF ou CNPJ pode se repetir dentro da mesma empresa? \
*Onde investigar e decidir:* atividade 1.3.

**QUESTÃO-03 — Modelo de endereço** \
Campos de endereço na própria Pessoa, uma lista de endereços, ou ambos? \
*Onde decidir:* atividade 1.5.

**QUESTÃO-04 — Itens ligados a outros módulos** \
Condição de pagamento, saldo devedor, acesso do colaborador e do cliente, e integração com
gateway de pagamento. \
*Onde decidir:* atividades 1.4 e 1.8.

---

## 8. Matriz de rastreabilidade

> Montada na atividade 1.9.
