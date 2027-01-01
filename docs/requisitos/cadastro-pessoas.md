# Requisitos — Cadastro de Pessoas

> **Status:** aprovado em 2026-12-21 (Etapa 01). \
> **Atividades concluídas:** 1.1 — Visão, fontes e glossário; 1.2 — Pessoa: dados comuns,
> pessoa física e pessoa jurídica; 1.3 — Documento: CPF e CNPJ; 1.4 — Papéis; 1.5 —
> Endereços e contatos; 1.6 — Ciclo de vida; 1.7 — Consultas; 1.8 — Requisitos não
> funcionais; 1.9 — Consolidação e aprovação; 1.10 — Ajustes da revisão de código. \
> **Última atualização:** 2027-01-01.

**Índice**

1. [Visão](#1-visão)
2. [Fontes e convenções](#2-fontes-e-convenções)
3. [Glossário](#3-glossário)
4. [Decisões](#4-decisões)
5. [Requisitos](#5-requisitos)
6. [Fora do escopo e evoluções futuras](#6-fora-do-escopo-e-evoluções-futuras)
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
- **CA** — critério de aceitação: um exemplo verificável de uma regra.
- **DECISÃO-NN** — decisão tomada.
- **QUESTÃO-NN** — questão em aberto.

Uma regra de negócio que também é invariante recebe os dois identificadores, por exemplo
**RN-01 · INV-01**, sem repetir o seu conteúdo.

Os critérios de aceitação usam o formato **Dado / Quando / Então**. Nos exemplos, `␣`
representa um espaço em branco. "Com os demais dados válidos" significa um cadastro que
atende a todas as outras regras, inclusive o e-mail obrigatório (RN-07).

Cada regra segue o molde de leitura: **quem usa** e **para quê** a informação existe, o
**combinado** (a regra de negócio), as **verificações** (os critérios, com os recusados
🔴 antes dos aceitos 🟢) e o **problema evitado**. Nos critérios, Dado é a situação,
Quando é o que acontece e Então é o resultado. Cada resposta de quem usa, para quê e
problema evitado traz a sua origem. *[Decisão 2026-12-30]*

---

## 3. Glossário

**Empresa (tenant)** *[Decisão 2026-12-08]* \
Empresa usuária do ERP, identificada pelo seu CNPJ, com dados isolados das demais.
Não confundir com uma pessoa jurídica cadastrada.

**Pessoa** *[Referência]* \
Registro central de uma pessoa física ou jurídica com a qual a empresa se relaciona.

**Pessoa física e pessoa jurídica** *[Referência]* \
Os dois tipos de Pessoa. Os dados de cada tipo estão na seção 5.1.

**Papel** *[Referência]* \
Função que uma Pessoa exerce para a empresa, como Cliente ou Fornecedor. A lista e os dados
de cada papel estão na seção 5.3.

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

O título de cada seção indica a atividade em que ela foi definida.

### 5.1 Pessoa: dados comuns, pessoa física e pessoa jurídica (atividade 1.2)

**Identificação**

<hr style="margin: 18px 0;">
<h3 id="rn-01" style="margin: 18px 0;">RN-01 · INV-01 — Tipo de pessoa</h3>
<hr style="margin: 18px 0;">

*[Referência] [Decisão 2026-12-09]*

- **Quem usa:** Contabilidade *[Referência]*; Financeiro *[Decisão 2026-12-30]*.
- **Para quê:** emitir notas fiscais *[Referência]*; realizar cobranças
  *[Decisão 2026-12-30]*.
- **Combinado:** Toda Pessoa tem um tipo, obrigatório, que só pode ser **pessoa física**
  ou **pessoa jurídica**.
- **Problema evitado:** a classificação incorreta da pessoa nas operações
  *[Decisão 2026-12-30]*.

### 🔴 Verificações — Recusada

- 🔴 **CA-02**
  - **Dado** um cadastro,
  - **quando** o tipo não é informado,
  - **então** o cadastro é recusado com a mensagem de que o tipo é obrigatório.
- 🔴 **CA-03**
  - **Dado** um cadastro,
  - **quando** o tipo não é pessoa física nem pessoa jurídica (por exemplo, "X"),
  - **então** o cadastro é recusado com a mensagem de que o tipo é inválido.

### 🟢 Verificações — Aceita

- 🟢 **CA-01**
  - **Dado** um cadastro com os demais dados válidos,
  - **quando** o tipo é pessoa física ou pessoa jurídica,
  - **então** a pessoa é cadastrada com esse tipo.

<hr style="margin: 18px 0;">
<h3 id="rn-02" style="margin: 18px 0;">RN-02 · INV-02 — Nome ou razão social</h3>
<hr style="margin: 18px 0;">

*[Referência] [Decisão 2026-12-09]*

- **Quem usa:** Vendas *[Referência]*; Financeiro, Estoque e logística
  *[Decisão 2026-12-30]*.
- **Para quê:** identificar a pessoa *[Referência]*: o cliente, nas vendas; o pagador, no
  Financeiro; o destinatário, nas entregas *[Decisão 2026-12-30]*.
- **Combinado:** Nome (pessoa física) ou razão social (pessoa jurídica), **obrigatório**.
  - **Normalização**, feita antes da validação e do armazenamento: remove os espaços do
    início e do fim, reduz espaços consecutivos no meio a um único espaço e preserva
    acentos, maiúsculas, minúsculas e os demais caracteres.
  - **Tamanho**, contado após a normalização: no mínimo 3 e no máximo 150 caracteres.
  - *Origem:* o mínimo vem da referência. O máximo e a normalização são decisões do
    projeto; o máximo se baseia no limite técnico da referência.
- **Problema evitado:** a dificuldade para identificar a pessoa nas operações
  *[Decisão 2026-12-30]*.

### 🔴 Verificações — Recusada

- 🔴 **CA-05**
  - **Dado** um cadastro,
  - **quando** o nome não é informado ou contém só espaços,
  - **então** o cadastro é recusado com a mensagem de que o nome é obrigatório.
- 🔴 **CA-06**
  - **Dado** um cadastro,
  - **quando** o nome tem 2 caracteres ("Jo"),
  - **então** o cadastro é recusado com a mensagem de que o mínimo é 3 caracteres.
- 🔴 **CA-08**
  - **Dado** um cadastro,
  - **quando** o nome tem 151 caracteres,
  - **então** o cadastro é recusado com a mensagem de que o máximo é 150 caracteres.
- 🔴 **CA-10**
  - **Dado** um cadastro,
  - **quando** o nome é "␣␣␣Jo␣␣␣",
  - **então** o cadastro é recusado por ter menos de 3 caracteres.

### 🟢 Verificações — Aceita

- 🟢 **CA-04**
  - **Dado** um cadastro com os demais dados válidos,
  - **quando** o nome tem 3 caracteres ("Ana"),
  - **então** a pessoa é cadastrada.
- 🟢 **CA-07**
  - **Dado** um cadastro com os demais dados válidos,
  - **quando** o nome tem 150 caracteres,
  - **então** a pessoa é cadastrada.
- 🟢 **CA-09**
  - **Dado** um cadastro com os demais dados válidos,
  - **quando** o nome é "␣␣Maria␣␣␣Silva␣␣",
  - **então** a pessoa é cadastrada com o nome "Maria Silva".
- 🟢 **CA-11**
  - **Dado** um cadastro com os demais dados válidos,
  - **quando** o nome é "José da SILVA Ção",
  - **então** o nome é guardado exatamente assim.

<hr style="margin: 18px 0;">
<h3 id="rn-03" style="margin: 18px 0;">RN-03 — Nome fantasia ou apelido</h3>
<hr style="margin: 18px 0;">

*[Referência] [Decisão 2026-12-09]*

- **Quem usa:** Vendas *[Decisão 2026-12-30]*.
- **Para quê:** reconhecer a pessoa pelo nome com que ela é conhecida no dia a dia, como o
  nome da loja ou o apelido, quando ele difere do nome ou da razão social
  *[Decisão 2026-12-30]*.
- **Combinado:** Nome fantasia (pessoa jurídica) ou apelido (pessoa física), **opcional**,
  com a normalização da RN-02 e no máximo 150 caracteres, sem mínimo. Vazio após a
  normalização é considerado não informado.
- **Problema evitado:** a dificuldade para encontrar a pessoa conhecida por um nome
  diferente do registrado *[Decisão 2026-12-30]*.

### 🔴 Verificações — Recusada

- 🔴 **CA-16**
  - **Dado** um cadastro,
  - **quando** o campo tem 151 caracteres,
  - **então** o cadastro é recusado com a mensagem de que o máximo é 150 caracteres.

### 🟢 Verificações — Aceita

- 🟢 **CA-12**
  - **Dado** um cadastro com os demais dados válidos,
  - **quando** o campo não é informado,
  - **então** a pessoa é cadastrada sem ele.
- 🟢 **CA-13**
  - **Dado** um cadastro com os demais dados válidos,
  - **quando** o campo é "␣␣␣",
  - **então** a pessoa é cadastrada e o campo fica como não informado.
- 🟢 **CA-14**
  - **Dado** um cadastro com os demais dados válidos,
  - **quando** o campo é "␣Mercadinho␣␣do␣Zé␣",
  - **então** ele é guardado como "Mercadinho do Zé".
- 🟢 **CA-15**
  - **Dado** um cadastro com os demais dados válidos,
  - **quando** o campo tem 150 caracteres,
  - **então** a pessoa é cadastrada.

<hr style="margin: 18px 0;">
<h3 id="rn-04" style="margin: 18px 0;">RN-04 — RG ou inscrição estadual</h3>
<hr style="margin: 18px 0;">

*[Referência] [Decisão 2026-12-09]*

- **Quem usa:** Contabilidade *[Referência]*.
- **Para quê:** emitir notas fiscais para empresas, com a inscrição estadual
  *[Referência]*; identificar a pessoa física pelo RG *[Decisão 2026-12-30]*.
- **Combinado:** RG (pessoa física) ou inscrição estadual (pessoa jurídica),
  **opcional**, com a normalização da RN-02 e no máximo 25 caracteres. Vazio após a
  normalização é considerado não informado.
- **Problema evitado:** a nota fiscal de uma empresa emitida sem a inscrição estadual
  *[Decisão 2026-12-30]*.

### 🔴 Verificações — Recusada

- 🔴 **CA-21**
  - **Dado** um cadastro,
  - **quando** o campo tem 26 caracteres,
  - **então** o cadastro é recusado com a mensagem de que o máximo é 25 caracteres.

### 🟢 Verificações — Aceita

- 🟢 **CA-17**
  - **Dado** um cadastro com os demais dados válidos,
  - **quando** o campo não é informado,
  - **então** a pessoa é cadastrada sem ele.
- 🟢 **CA-18**
  - **Dado** um cadastro com os demais dados válidos,
  - **quando** o campo é "␣␣␣",
  - **então** a pessoa é cadastrada e o campo fica como não informado.
- 🟢 **CA-19**
  - **Dado** um cadastro com os demais dados válidos,
  - **quando** o RG é "␣12.345.678-9␣",
  - **então** ele é guardado como "12.345.678-9".
- 🟢 **CA-20**
  - **Dado** um cadastro com os demais dados válidos,
  - **quando** o campo tem 25 caracteres,
  - **então** a pessoa é cadastrada.

<hr style="margin: 18px 0;">
<h3 id="rn-05" style="margin: 18px 0;">RN-05 — Isenção de inscrição estadual</h3>
<hr style="margin: 18px 0;">

*[Referência] [Decisão 2026-12-29]*

- **Quem usa:** Contabilidade *[Decisão 2026-12-30]*.
- **Para quê:** indicar que a pessoa é isenta de inscrição estadual, sem digitar o campo
  *[Referência]*.
- **Combinado:** Indicador **opcional**, desmarcado por padrão, disponível para os dois
  tipos de pessoa. Quando marcado, o RG ou inscrição estadual fica bloqueado e passa a
  indicar "ISENTO". Quando desmarcado, o campo volta a aceitar digitação, sem conteúdo.
  - **"ISENTO" com a isenção desmarcada** *[Decisão 2026-12-29]*: o RG ou inscrição
    estadual igual a "ISENTO", após a normalização da RN-02 e sem diferença entre
    maiúsculas e minúsculas, é recusado no cadastro e na edição, com a mensagem de que a
    isenção deve ser indicada pela caixa de isenção. Um texto que contém essa palavra
    junto de outros caracteres segue a RN-04.
- **Problema evitado:** a isenção guardada de duas formas, pela caixa ou pelo texto
  "ISENTO" digitado no campo *[Decisão 2026-12-30]*.

### 🔴 Verificações — Recusada

- 🔴 **CA-511**
  - **Dado** um cadastro com a isenção desmarcada,
  - **quando** o RG ou inscrição estadual é "ISENTO", "isento" ou "␣Isento␣",
  - **então** o cadastro é recusado com a mensagem de que a isenção deve ser indicada pela
    caixa de isenção.
- 🔴 **CA-512**
  - **Dada** uma pessoa cadastrada com a isenção desmarcada,
  - **quando** o RG ou inscrição estadual é alterado para "ISENTO" sem marcar a isenção,
  - **então** a alteração é recusada com a mensagem de que a isenção deve ser indicada
    pela caixa de isenção, e a pessoa continua como estava.

### 🟢 Verificações — Aceita

- 🟢 **CA-22**
  - **Dado** um novo cadastro,
  - **então** a isenção vem desmarcada.
- 🟢 **CA-23**
  - **Dado** um cadastro,
  - **quando** a isenção é marcada,
  - **então** o RG ou inscrição estadual passa a "ISENTO" e não pode ser editado.
- 🟢 **CA-24**
  - **Dado** um cadastro com a isenção marcada,
  - **quando** ela é desmarcada,
  - **então** o RG ou inscrição estadual fica vazio e editável.
- 🟢 **CA-513**
  - **Dado** um cadastro com os demais dados válidos e a isenção desmarcada,
  - **quando** o RG ou inscrição estadual é "ISENTO␣IE",
  - **então** a pessoa é cadastrada com o campo "ISENTO␣IE".

<hr style="margin: 18px 0;">
<h3 id="rn-06" style="margin: 18px 0;">RN-06 — Data de nascimento ou fundação</h3>
<hr style="margin: 18px 0;">

*[Referência] [Decisão 2026-12-21]*

- **Quem usa:** Vendas *[Decisão 2026-12-30]*.
- **Para quê:** conhecer a idade da pessoa física ou o tempo de existência da empresa no
  relacionamento comercial *[Decisão 2026-12-30]*.
- **Combinado:** Data de nascimento (pessoa física) ou de fundação (pessoa jurídica),
  **opcional**. Quando informada, fica entre 01/01/1800 e a data atual, inclusive; a data
  atual é a do horário de Brasília.
- **Problema evitado:** uma data impossível no cadastro, como uma data futura
  *[Decisão 2026-12-30]*.

### 🔴 Verificações — Recusada

- 🔴 **CA-471**
  - **Dado** um cadastro,
  - **quando** a data é o dia seguinte à data atual,
  - **então** o cadastro é recusado.
- 🔴 **CA-473**
  - **Dado** um cadastro,
  - **quando** a data é 31/12/1799,
  - **então** o cadastro é recusado.

### 🟢 Verificações — Aceita

- 🟢 **CA-25**
  - **Dado** um cadastro com os demais dados válidos,
  - **quando** a data não é informada,
  - **então** a pessoa é cadastrada sem data.
- 🟢 **CA-26**
  - **Dado** um cadastro com os demais dados válidos,
  - **quando** é informada uma data válida,
  - **então** a pessoa é cadastrada com essa data.
- 🟢 **CA-470**
  - **Dado** um cadastro com os demais dados válidos,
  - **quando** a data é igual à data atual,
  - **então** a pessoa é cadastrada com essa data.
- 🟢 **CA-472**
  - **Dado** um cadastro com os demais dados válidos,
  - **quando** a data é 01/01/1800,
  - **então** a pessoa é cadastrada com essa data.

**Contato**

<hr style="margin: 18px 0;">
<h3 id="rn-07" style="margin: 18px 0;">RN-07 — Dados de contato</h3>
<hr style="margin: 18px 0;">

*[Referência] [Decisão 2026-12-09] [Decisão 2026-12-10] [Decisão 2026-12-12]
[Decisão 2026-12-21] [Decisão 2026-12-23]*

- **Combinado (geral):** Celular e telefone são **opcionais**; o e-mail é
  **obrigatório**. Todos com a normalização da RN-02; vazio após a normalização é
  considerado não informado.

### E-mail

- **Quem usa:** Financeiro, Vendas *[Decisão 2026-12-30]*.
- **Para quê:** enviar cobranças; enviar propostas comerciais *[Decisão 2026-12-30]*.
- **Combinado:**
  - **E-mail:** obrigatório, no máximo 80 caracteres, com validação de formato e único
    na mesma empresa, com a mesma regra de comparação da RN-14 (sem registros excluídos
    e, na alteração, sem o próprio registro). A comparação ignora a diferença entre
    maiúsculas e minúsculas; o e-mail é guardado como informado, após a normalização.
  - **Formato do e-mail** *[Decisão 2026-12-23]*: verificado após a normalização. O
    e-mail tem exatamente um "@", ao menos um caractere antes dele e, depois dele, um
    domínio com ao menos um ponto, que não começa nem termina com ponto; não contém
    espaços.
- **Problema evitado:** problemas de comunicação e de cobrança *[Decisão 2026-12-30]*.

#### 🔴 Verificações — Recusada

- 🔴 **CA-31**
  - **Dado** um cadastro,
  - **quando** o e-mail tem 81 caracteres,
  - **então** o cadastro é recusado.
- 🔴 **CA-40**
  - **Dado** um cadastro,
  - **quando** o e-mail está fora do formato (por exemplo, "ana@"),
  - **então** o cadastro é recusado.
- 🔴 **CA-65**
  - **Dado** um cadastro,
  - **quando** o e-mail não é informado ou contém só espaços,
  - **então** o cadastro é recusado.
- 🔴 **CA-66**
  - **Dada** uma pessoa ativa com o e-mail "ana@empresa.com" na empresa A,
  - **quando** outra pessoa é cadastrada na empresa A com o mesmo e-mail,
  - **então** o cadastro é recusado.
- 🔴 **CA-131**
  - **Dada** uma pessoa ativa com o e-mail "ana@empresa.com" na empresa A,
  - **quando** outra pessoa é cadastrada na empresa A com "Ana@Empresa.com",
  - **então** o cadastro é recusado.
- 🔴 **CA-496**
  - **Dado** um cadastro,
  - **quando** o e-mail não tem "@" (por exemplo, "ana.empresa.com"),
  - **então** o cadastro é recusado.
- 🔴 **CA-497**
  - **Dado** um cadastro,
  - **quando** o e-mail tem mais de um "@" (por exemplo, "ana@x@empresa.com"),
  - **então** o cadastro é recusado.
- 🔴 **CA-498**
  - **Dado** um cadastro,
  - **quando** o e-mail não tem nada antes do "@" (por exemplo, "@empresa.com"),
  - **então** o cadastro é recusado.
- 🔴 **CA-499**
  - **Dado** um cadastro,
  - **quando** o domínio do e-mail não tem ponto (por exemplo, "ana@empresa"),
  - **então** o cadastro é recusado.
- 🔴 **CA-500**
  - **Dado** um cadastro,
  - **quando** o domínio do e-mail começa ou termina com ponto (por exemplo,
    "ana@.empresa.com" ou "ana@empresa.com."),
  - **então** o cadastro é recusado.
- 🔴 **CA-501**
  - **Dado** um cadastro,
  - **quando** o e-mail tem um espaço no meio (por exemplo, "ana␣silva@empresa.com"),
  - **então** o cadastro é recusado.

#### 🟢 Verificações — Aceita

- 🟢 **CA-29**
  - **Dado** um cadastro com os demais dados válidos,
  - **quando** o e-mail é "␣ana@empresa.com␣",
  - **então** ele é guardado como "ana@empresa.com".
- 🟢 **CA-30**
  - **Dado** um cadastro com os demais dados válidos,
  - **quando** o e-mail tem 80 caracteres,
  - **então** é aceito.
- 🟢 **CA-67**
  - **Dada** uma pessoa ativa com o e-mail "ana@empresa.com" na empresa A,
  - **quando** uma pessoa é cadastrada na empresa B com o mesmo e-mail,
  - **então** o cadastro é aceito.
- 🟢 **CA-68**
  - **Dada** uma pessoa excluída com o e-mail "ana@empresa.com" na empresa A,
  - **quando** outra pessoa é cadastrada na empresa A com o mesmo e-mail,
  - **então** o cadastro é aceito.
- 🟢 **CA-69**
  - **Dada** uma pessoa com o e-mail "ana@empresa.com",
  - **quando** ela é alterada mantendo o mesmo e-mail,
  - **então** a alteração é aceita.
- 🟢 **CA-132**
  - **Dado** um cadastro com os demais dados válidos,
  - **quando** o e-mail é "␣Ana@Empresa.com␣",
  - **então** ele é guardado como "Ana@Empresa.com".
- 🟢 **CA-133**
  - **Dada** uma pessoa com o e-mail "ana@empresa.com",
  - **quando** ela é alterada para "ANA@empresa.com",
  - **então** a alteração é aceita e o e-mail passa a ser guardado como
    "ANA@empresa.com".
- 🟢 **CA-495**
  - **Dado** um cadastro com os demais dados válidos,
  - **quando** o e-mail é "ana.silva@empresa.com.br",
  - **então** é aceito.

### Celular e telefone

- **Quem usa:** Financeiro, Vendas *[Referência]*.
- **Para quê:** entrar em contato com a pessoa *[Referência]*.
- **Combinado:**
  - **Celular:** no máximo 15 caracteres.
  - **Telefone:** no máximo 20 caracteres.
  - **Celular e telefone sem máscara:** são guardados sem parênteses, hífen, pontos e
    espaços. Os limites valem para o valor com a máscara, depois da normalização da
    RN-02. Vazio após a remoção da máscara é considerado não informado
    *[Decisão 2026-12-23]*.
- **Problema evitado:** não conseguir entrar em contato com a pessoa
  *[Decisão 2026-12-30]*.

#### 🔴 Verificações — Recusada

- 🔴 **CA-33**
  - **Dado** um cadastro,
  - **quando** o celular tem 16 caracteres,
  - **então** o cadastro é recusado.
- 🔴 **CA-42**
  - **Dado** um cadastro,
  - **quando** o telefone tem 21 caracteres,
  - **então** o cadastro é recusado.

#### 🟢 Verificações — Aceita

- 🟢 **CA-27**
  - **Dado** um cadastro com os demais dados válidos,
  - **quando** celular e telefone não são informados,
  - **então** a pessoa é cadastrada.
- 🟢 **CA-28**
  - **Dado** um cadastro com os demais dados válidos,
  - **quando** o celular ou o telefone é "␣␣␣",
  - **então** ele fica como não informado.
- 🟢 **CA-32**
  - **Dado** um cadastro com os demais dados válidos,
  - **quando** o celular tem 15 caracteres,
  - **então** é aceito.
- 🟢 **CA-41**
  - **Dado** um cadastro com os demais dados válidos,
  - **quando** o telefone tem 20 caracteres,
  - **então** é aceito.
- 🟢 **CA-70**
  - **Dado** um cadastro com os demais dados válidos,
  - **quando** o celular é "(98) 99999-1234",
  - **então** ele é guardado como "98999991234".
- 🟢 **CA-459**
  - **Dado** um cadastro com os demais dados válidos,
  - **quando** o celular é "␣(98) 99999-1234␣" (17 caracteres informados e 15 após a
    normalização),
  - **então** o cadastro é aceito e o celular é guardado como "98999991234".
- 🟢 **CA-460**
  - **Dado** um cadastro com os demais dados válidos,
  - **quando** o celular é "(98)␣␣99999-1234" (16 caracteres informados e 15 após a
    normalização),
  - **então** o cadastro é aceito e o celular é guardado como "98999991234".
- 🟢 **CA-461**
  - **Dado** um cadastro com os demais dados válidos,
  - **quando** o telefone tem 20 caracteres após a normalização e um espaço no início e
    outro no fim (22 informados),
  - **então** o cadastro é aceito.
- 🟢 **CA-502**
  - **Dado** um cadastro com os demais dados válidos,
  - **quando** o celular ou o telefone é "(␣)␣-",
  - **então** ele fica como não informado.

**Dados gerais**

<hr style="margin: 18px 0;">
<h3 id="rn-08" style="margin: 18px 0;">RN-08 — Foto</h3>
<hr style="margin: 18px 0;">

*[Referência] [Decisão 2026-12-21]*

- **Quem usa:** Vendas *[Decisão 2026-12-30]*.
- **Para quê:** reconhecer visualmente a pessoa, ou a marca da empresa, no atendimento
  *[Decisão 2026-12-30]*.
- **Combinado:** Imagem **opcional**, nos formatos PNG, JPEG (extensões .jpg e .jpeg) ou
  WEBP, com no máximo 2 MB (2.097.152 bytes). O formato é verificado pelo conteúdo do
  arquivo, e não apenas pelo nome ou pela extensão.
- **Problema evitado:** um arquivo que não é imagem, ou grande demais, guardado como foto
  da pessoa *[Decisão 2026-12-30]*.

### 🔴 Verificações — Recusada

- 🔴 **CA-36**
  - **Dado** um cadastro,
  - **quando** é enviado outro formato (por exemplo, PDF),
  - **então** o envio é recusado.
- 🔴 **CA-465**
  - **Dado** um cadastro,
  - **quando** é enviada uma foto PNG com 2.097.153 bytes,
  - **então** o envio é recusado.
- 🔴 **CA-466**
  - **Dado** um cadastro,
  - **quando** é enviado um arquivo PDF renomeado para "foto.png",
  - **então** o envio é recusado.

### 🟢 Verificações — Aceita

- 🟢 **CA-34**
  - **Dado** um cadastro com os demais dados válidos,
  - **quando** a foto não é enviada,
  - **então** a pessoa é cadastrada sem foto.
- 🟢 **CA-35**
  - **Dado** um cadastro,
  - **quando** é enviada uma imagem PNG, JPEG (.jpg ou .jpeg) ou WEBP,
  - **então** ela é aceita.
- 🟢 **CA-464**
  - **Dado** um cadastro com os demais dados válidos,
  - **quando** é enviada uma foto PNG com 2.097.152 bytes,
  - **então** ela é aceita.

<hr style="margin: 18px 0;">
<h3 id="rf-01" style="margin: 18px 0;">RF-01 — Pré-visualização da foto</h3>
<hr style="margin: 18px 0;">

*[Referência]*

- **Para quê:** conferir a imagem escolhida antes de salvar *[Decisão 2026-12-30]*.
- **Combinado:** Ao selecionar uma imagem, ela é exibida antes de salvar.
- **Problema evitado:** a foto errada salva sem que se perceba *[Decisão 2026-12-30]*.

### 🟢 Verificações — Aceita

- 🟢 **CA-37**
  - **Dado** o formulário de cadastro,
  - **quando** uma imagem válida é selecionada,
  - **então** ela é exibida antes de salvar.

<hr style="margin: 18px 0;">
<h3 id="rn-09" style="margin: 18px 0;">RN-09 — Observações</h3>
<hr style="margin: 18px 0;">

*[Referência] [Decisão 2026-12-21]*

- **Quem usa:** Vendas *[Decisão 2026-12-30]*.
- **Para quê:** registrar sobre a pessoa o que não tem campo próprio no cadastro
  *[Decisão 2026-12-30]*.
- **Combinado:** Texto livre e **opcional**, com no máximo 2.000 caracteres, contados no
  texto como digitado, inclusive espaços e quebras de linha.
- **Problema evitado:** a informação sobre a pessoa guardada fora do sistema, onde os
  outros não a encontram *[Decisão 2026-12-30]*.

### 🔴 Verificações — Recusada

- 🔴 **CA-468**
  - **Dado** um cadastro,
  - **quando** as observações têm 2.001 caracteres,
  - **então** o cadastro é recusado.
- 🔴 **CA-469**
  - **Dado** um cadastro,
  - **quando** as observações têm 1.999 caracteres de texto, um espaço no início e outro
    no fim (2.001 caracteres como digitadas),
  - **então** o cadastro é recusado.

### 🟢 Verificações — Aceita

- 🟢 **CA-38**
  - **Dado** um cadastro com os demais dados válidos,
  - **quando** as observações não são informadas,
  - **então** a pessoa é cadastrada.
- 🟢 **CA-39**
  - **Dado** um cadastro com os demais dados válidos,
  - **quando** as observações são informadas,
  - **então** são guardadas como digitadas.
- 🟢 **CA-467**
  - **Dado** um cadastro com os demais dados válidos,
  - **quando** as observações têm 2.000 caracteres,
  - **então** são aceitas.

<hr style="margin: 18px 0;">
<h3 id="rn-13" style="margin: 18px 0;">RN-13 — Responsável</h3>
<hr style="margin: 18px 0;">

*[Referência] [Decisão 2026-12-09]*

- **Quem usa:** Financeiro, Vendas e Contabilidade *[Referência]*.
- **Para quê:** saber com quem tratar na pessoa, como o responsável pela empresa
  *[Decisão 2026-12-30]*.
- **Combinado:** Campo **opcional**, com a normalização da RN-02 e no máximo 80
  caracteres. Vazio após a normalização é considerado não informado.
- **Problema evitado:** o assunto tratado com quem não responde pela pessoa
  *[Decisão 2026-12-30]*.

### 🔴 Verificações — Recusada

- 🔴 **CA-57**
  - **Dado** um cadastro,
  - **quando** o responsável tem 81 caracteres,
  - **então** o cadastro é recusado.

### 🟢 Verificações — Aceita

- 🟢 **CA-54**
  - **Dado** um cadastro com os demais dados válidos,
  - **quando** o responsável não é informado ou contém só espaços,
  - **então** a pessoa é cadastrada sem responsável.
- 🟢 **CA-55**
  - **Dado** um cadastro com os demais dados válidos,
  - **quando** o responsável é "␣Carlos␣␣Souza␣",
  - **então** ele é guardado como "Carlos Souza".
- 🟢 **CA-56**
  - **Dado** um cadastro com os demais dados válidos,
  - **quando** o responsável tem 80 caracteres,
  - **então** é aceito.

**Dados fiscais**

<hr style="margin: 18px 0;">
<h3 id="rn-10" style="margin: 18px 0;">RN-10 — Indicador de contribuinte</h3>
<hr style="margin: 18px 0;">

*[Referência] [Decisão 2026-12-23]*

- **Quem usa:** Contabilidade *[Referência]*.
- **Para quê:** emitir a nota fiscal conforme a situação da pessoa perante a legislação
  *[Referência]*.
- **Combinado:** Contribuinte de ICMS, contribuinte isento ou não contribuinte. Padrão:
  **não contribuinte**. Quando não informado, vale o padrão; um valor diferente desses
  três é recusado.
- **Problema evitado:** a nota fiscal emitida com a situação fiscal errada da pessoa
  *[Decisão 2026-12-30]*.

### 🔴 Verificações — Recusada

- 🔴 **CA-503**
  - **Dado** um cadastro,
  - **quando** o indicador de contribuinte não é contribuinte de ICMS, contribuinte isento
    nem não contribuinte (por exemplo, "X"),
  - **então** o cadastro é recusado com a mensagem de que o indicador de contribuinte é
    inválido.

### 🟢 Verificações — Aceita

- 🟢 **CA-43**
  - **Dado** um novo cadastro,
  - **então** o indicador vem como "não contribuinte".
- 🟢 **CA-44**
  - **Dado** um cadastro,
  - **quando** se escolhe "contribuinte de ICMS" ou "contribuinte isento",
  - **então** o valor é guardado.

<hr style="margin: 18px 0;">
<h3 id="rn-11" style="margin: 18px 0;">RN-11 — Consumidor final</h3>
<hr style="margin: 18px 0;">

*[Referência]*

- **Quem usa:** Contabilidade *[Referência]*.
- **Para quê:** emitir a nota fiscal conforme a situação da pessoa perante a legislação
  *[Referência]*, separando a venda ao consumidor final da venda para revenda
  *[Decisão 2026-12-30]*.
- **Combinado:** Sim ou não (revenda). Padrão: **sim**.
- **Problema evitado:** a venda para revenda tratada na nota fiscal como venda ao
  consumidor final, ou o contrário *[Decisão 2026-12-30]*.

### 🟢 Verificações — Aceita

- 🟢 **CA-45**
  - **Dado** um novo cadastro,
  - **então** o consumidor final vem como "sim".
- 🟢 **CA-46**
  - **Dado** um cadastro,
  - **quando** se escolhe "não",
  - **então** o valor é guardado como revenda.

<hr style="margin: 18px 0;">
<h3 id="rn-12" style="margin: 18px 0;">RN-12 — Demais dados fiscais</h3>
<hr style="margin: 18px 0;">

*[Referência] [Decisão 2026-12-09] [Decisão 2026-12-23]*

- **Quem usa:** Contabilidade *[Referência]*.
- **Para quê:** emitir a nota fiscal e enviar o XML dela por e-mail *[Referência]*.
- **Combinado:** Todos **opcionais**, com a normalização da RN-02. Vazio após a
  normalização é considerado não informado.
  - **Inscrição municipal:** no máximo 30 caracteres.
  - **Inscrição SUFRAMA:** no máximo 20 caracteres.
  - **E-mail para o XML da nota fiscal:** no máximo 100 caracteres, com o formato da
    RN-07.
  - **ID estrangeiro:** no máximo 20 caracteres.
- **Problema evitado:** o XML da nota fiscal enviado para um e-mail inválido
  *[Decisão 2026-12-30]*.

### 🔴 Verificações — Recusada

- 🔴 **CA-49**
  - **Dado** um cadastro,
  - **quando** a inscrição municipal tem 31 caracteres,
  - **então** o cadastro é recusado;
  - **e**, com 30 caracteres, ela é aceita.
- 🔴 **CA-50**
  - **Dado** um cadastro,
  - **quando** a inscrição SUFRAMA tem 21 caracteres,
  - **então** o cadastro é recusado;
  - **e**, com 20 caracteres, ela é aceita.
- 🔴 **CA-51**
  - **Dado** um cadastro,
  - **quando** o e-mail para o XML tem 101 caracteres,
  - **então** o cadastro é recusado;
  - **e**, com 100 caracteres, ele é aceito.
- 🔴 **CA-52**
  - **Dado** um cadastro,
  - **quando** o e-mail para o XML está fora do formato (por exemplo, "nfe@"),
  - **então** o cadastro é recusado.
- 🔴 **CA-53**
  - **Dado** um cadastro,
  - **quando** o ID estrangeiro tem 21 caracteres,
  - **então** o cadastro é recusado;
  - **e**, com 20 caracteres, ele é aceito.

### 🟢 Verificações — Aceita

- 🟢 **CA-47**
  - **Dado** um cadastro com os demais dados válidos,
  - **quando** nenhum desses dados é informado,
  - **então** a pessoa é cadastrada.
- 🟢 **CA-48**
  - **Dado** um cadastro com os demais dados válidos,
  - **quando** um desses dados é "␣␣␣",
  - **então** ele fica como não informado.

### 5.2 Documento: CPF e CNPJ (atividade 1.3)

<hr style="margin: 18px 0;">
<h3 id="rn-14" style="margin: 18px 0;">RN-14 — Documento (CPF ou CNPJ)</h3>
<hr style="margin: 18px 0;">

*[Referência] [Decisão 2026-12-10] [Decisão 2026-12-14] [Decisão 2026-12-21]*

- **Quem usa:** Financeiro, Vendas e Contabilidade *[Referência]*.
- **Para quê:** identificar a pessoa pelo documento: a pessoa física responde pelo CPF, e a
  pessoa jurídica, pelo CNPJ *[Referência]*.
- **Combinado:** Um único campo: CPF para pessoa física e CNPJ para pessoa jurídica. É
  **opcional**.
  - **Normalização:** o documento é comparado e guardado sem a máscara (sem pontos, barra,
    hífen e espaços). Vazio após a normalização é considerado não informado.
  - **Somente números:** após a normalização, o documento contém apenas dígitos.
  - **Quantidade de dígitos:** após a normalização, o CPF tem exatamente 11 dígitos e o
    CNPJ, exatamente 14.
  - **Tamanho:** no máximo 14 caracteres para o CPF e 18 para o CNPJ, contados no valor
    com a máscara, depois da normalização da RN-02.
  - **Unicidade:** quando informado, é único dentro da mesma empresa. Registros excluídos
    não entram na comparação, e na alteração o próprio registro também não.
  - **Ordem das verificações:** somente números, quantidade de dígitos, tamanho e, por
    último, unicidade; é exibida a mensagem da primeira regra violada. A unicidade só é
    verificada para um documento que atende às demais regras.
  - **Dígitos verificadores:** não são validados nesta versão; um documento com a
    quantidade correta de dígitos é aceito mesmo que os dígitos verificadores não confiram
    (ver a seção 6).
  - **CNPJ alfanumérico:** não é aceito nesta versão; um CNPJ com letras é recusado pela
    regra de somente números (ver a seção 6).
- **Problema evitado:** o mesmo cliente cadastrado duas vezes na empresa *[Referência]*.

### 🔴 Verificações — Recusada

- 🔴 **CA-61**
  - **Dada** uma pessoa ativa com o CNPJ "12.345.678/0001-90" na empresa A,
  - **quando** outra pessoa jurídica é cadastrada na empresa A com "12345678000190",
  - **então** o cadastro é recusado.
- 🔴 **CA-72**
  - **Dada** uma pessoa física com os demais dados válidos,
  - **quando** o CPF é "529..982.247-25" (15 caracteres e 11 dígitos),
  - **então** o cadastro é recusado com a mensagem de que o CPF tem no máximo 14
    caracteres.
- 🔴 **CA-74**
  - **Dada** uma pessoa jurídica com os demais dados válidos,
  - **quando** o CNPJ é "12..345.678/0001-90" (19 caracteres e 14 dígitos),
  - **então** o cadastro é recusado com a mensagem de que o CNPJ tem no máximo 18
    caracteres.
- 🔴 **CA-265**
  - **Dada** uma pessoa física com os demais dados válidos,
  - **quando** o CPF é "529.982.247-2" (10 dígitos),
  - **então** o cadastro é recusado com a mensagem de que o CPF deve ter 11 dígitos.
- 🔴 **CA-266**
  - **Dada** uma pessoa física com os demais dados válidos,
  - **quando** o CPF é "529982247255" (12 dígitos),
  - **então** o cadastro é recusado com a mensagem de que o CPF deve ter 11 dígitos.
- 🔴 **CA-267**
  - **Dada** uma pessoa jurídica com os demais dados válidos,
  - **quando** o CNPJ é "12.345.678/0001-9" (13 dígitos),
  - **então** o cadastro é recusado com a mensagem de que o CNPJ deve ter 14 dígitos.
- 🔴 **CA-268**
  - **Dada** uma pessoa jurídica com os demais dados válidos,
  - **quando** o CNPJ é "123456780001901" (15 dígitos),
  - **então** o cadastro é recusado com a mensagem de que o CNPJ deve ter 14 dígitos.
- 🔴 **CA-269**
  - **Dada** uma pessoa física com os demais dados válidos,
  - **quando** o CPF é "529.982.247-2A",
  - **então** o cadastro é recusado com a mensagem de que o CPF deve conter somente
    números.
- 🔴 **CA-270**
  - **Dada** uma pessoa jurídica com os demais dados válidos,
  - **quando** o CNPJ é alfanumérico ("12.ABC.345/01DE-35"),
  - **então** o cadastro é recusado com a mensagem de que o CNPJ deve conter somente
    números.
- 🔴 **CA-279**
  - **Dada** uma pessoa jurídica ativa com o CNPJ "12345678000190" na empresa A,
  - **quando** outra pessoa jurídica é cadastrada na empresa A com "12..345.678/0001-90"
    (19 caracteres),
  - **então** o cadastro é recusado com a mensagem de que o CNPJ tem no máximo 18
    caracteres, e não com a de documento já cadastrado.

### 🟢 Verificações — Aceita

- 🟢 **CA-58**
  - **Dado** um cadastro com os demais dados válidos,
  - **quando** o documento não é informado,
  - **então** a pessoa é cadastrada sem documento.
- 🟢 **CA-59**
  - **Dada** uma pessoa física com os demais dados válidos,
  - **quando** o documento é "123.456.789-09",
  - **então** ele é guardado como "12345678909".
- 🟢 **CA-60**
  - **Dada** uma empresa sem pessoas com documento,
  - **quando** duas pessoas são cadastradas sem documento,
  - **então** as duas são aceitas.
- 🟢 **CA-62**
  - **Dada** uma pessoa ativa com o CNPJ "12345678000190" na empresa A,
  - **quando** uma pessoa jurídica é cadastrada na empresa B com o mesmo CNPJ,
  - **então** o cadastro é aceito.
- 🟢 **CA-63**
  - **Dada** uma pessoa excluída com o CPF "12345678909" na empresa A,
  - **quando** outra pessoa física é cadastrada na empresa A com o mesmo CPF,
  - **então** o cadastro é aceito.
- 🟢 **CA-64**
  - **Dada** uma pessoa com o CPF "12345678909",
  - **quando** ela é alterada mantendo o mesmo CPF,
  - **então** a alteração é aceita.
- 🟢 **CA-71**
  - **Dada** uma pessoa física com os demais dados válidos,
  - **quando** o CPF tem 14 caracteres ("529.982.247-25"),
  - **então** é aceito.
- 🟢 **CA-73**
  - **Dada** uma pessoa jurídica com os demais dados válidos,
  - **quando** o CNPJ tem 18 caracteres ("12.345.678/0001-90"),
  - **então** é aceito.
- 🟢 **CA-278**
  - **Dada** uma pessoa física com os demais dados válidos,
  - **quando** o CPF é "123.456.789-00" (11 dígitos, com dígitos verificadores que não
    conferem),
  - **então** o cadastro é aceito.
- 🟢 **CA-457**
  - **Dada** uma pessoa física com os demais dados válidos,
  - **quando** o CPF é "␣529.982.247-25␣" (16 caracteres informados e 14 após a
    normalização),
  - **então** o cadastro é aceito e o CPF é guardado como "52998224725".
- 🟢 **CA-458**
  - **Dada** uma pessoa jurídica com os demais dados válidos,
  - **quando** o CNPJ é "␣12.345.678/0001-90␣" (20 caracteres informados e 18 após a
    normalização),
  - **então** o cadastro é aceito e o CNPJ é guardado como "12345678000190".

<hr style="margin: 18px 0;">
<h3 id="rf-02" style="margin: 18px 0;">RF-02 — Consulta de CNPJ</h3>
<hr style="margin: 18px 0;">

*[Referência] [Decisão 2026-12-10] [Decisão 2026-12-21]*

- **Para quê:** preencher os dados da empresa a partir do CNPJ *[Referência]*, sem
  digitá-los um a um *[Decisão 2026-12-30]*.
- **Combinado:** Para pessoa jurídica, o usuário pode consultar o CNPJ informado num
  serviço externo. A consulta só preenche o formulário: nada é gravado até o usuário
  salvar o cadastro.
  - **Disponível:** só para pessoa jurídica.
  - **Pré-condição:** o CNPJ precisa ter 14 números.
  - **Dados preenchidos:** razão social, nome fantasia, telefone e o endereço principal
    (CEP, logradouro, número, bairro, cidade, UF e código IBGE do município), conforme as
    RN-21 e RN-22 · INV-03.
  - **Pessoa jurídica sem endereço:** a consulta cria o endereço principal no formulário
    com os dados retornados e o nome do local vazio, que o usuário preenche antes de
    salvar (RN-21).
  - **Falhas:** CNPJ não encontrado, falha de comunicação ou limite de consultas do
    serviço geram um aviso, e o formulário não é alterado.
- **Problema evitado:** os erros de digitação nos dados da empresa *[Decisão 2026-12-30]*.

### 🔴 Verificações — Recusada

- 🔴 **CA-76**
  - **Dada** uma pessoa jurídica com o CNPJ "12.345.678/0001",
  - **quando** a consulta é pedida,
  - **então** ela não é feita e o aviso "Digite um CNPJ válido com 14 números." é
    exibido.
- 🔴 **CA-78**
  - **Dada** uma pessoa jurídica com um CNPJ inexistente,
  - **quando** a consulta é pedida,
  - **então** o aviso "CNPJ não encontrado" é exibido e o formulário não é alterado.
- 🔴 **CA-79**
  - **Dada** uma pessoa jurídica,
  - **quando** o serviço de consulta está indisponível ou recusa por excesso de consultas,
  - **então** um aviso para tentar mais tarde é exibido e o formulário não é alterado.

### 🟢 Verificações — Aceita

- 🟢 **CA-75**
  - **Dada** uma pessoa jurídica,
  - **quando** o formulário é exibido,
  - **então** a consulta de CNPJ está disponível;
  - **e**, dada uma pessoa física, ela não está disponível.
- 🟢 **CA-77**
  - **Dada** uma pessoa jurídica com um CNPJ existente,
  - **quando** a consulta é pedida,
  - **então** razão social, nome fantasia, telefone e os dados do endereço principal são
    preenchidos no formulário com os dados retornados, e nada é gravado até o cadastro
    ser salvo.
- 🟢 **CA-494**
  - **Dada** uma pessoa jurídica sem endereço e com um CNPJ existente,
  - **quando** a consulta é pedida,
  - **então** o endereço principal é criado no formulário com os dados retornados e o
    nome do local vazio, e nada é gravado até o cadastro ser salvo.

### 5.3 Papéis (atividade 1.4)

**Regra geral**

<hr style="margin: 18px 0;">
<h3 id="rn-15" style="margin: 18px 0;">RN-15 — Regra geral dos papéis</h3>
<hr style="margin: 18px 0;">

*[Referência] [Decisão 2026-12-12] [Decisão 2026-12-14] [Decisão 2026-12-15]*

- **Quem usa:** os setores de cada papel (RN-16 a RN-20) *[Decisão 2026-12-30]*.
- **Para quê:** separar quem a pessoa é de como a empresa se relaciona com ela
  *[Referência]*.
- **Combinado:** Um papel é um relacionamento da empresa com a pessoa, e não um tipo de
  pessoa.
  - Papéis: Cliente, Fornecedor, Vendedor, Transportadora e Colaborador.
  - Uma pessoa pode ter nenhum, um ou vários papéis ao mesmo tempo.
  - Incluir ou retirar um papel não altera os dados da pessoa (seção 5.1).
  - Cada papel tem os seus próprios dados. A retirada e a reinclusão de um papel seguem a
    RN-29.
  - **Situação dos papéis** *[Referência] [Decisão 2026-12-15]*: só o papel Vendedor tem
    situação própria (RN-18). Os papéis Cliente, Fornecedor, Transportadora e Colaborador
    não têm situação própria: para eles valem a situação da Pessoa (RN-25) e a retirada do
    papel (RN-29).
- **Problema evitado:** a pessoa cadastrada de novo, com os dados repetidos, a cada novo
  relacionamento com a empresa *[Referência]*.

### 🟢 Verificações — Aceita

- 🟢 **CA-80**
  - **Dado** um cadastro com os demais dados válidos,
  - **quando** nenhum papel é informado,
  - **então** a pessoa é cadastrada.
- 🟢 **CA-81**
  - **Dada** uma pessoa,
  - **quando** ela recebe os papéis Cliente e Fornecedor,
  - **então** ela passa a exercer os dois papéis ao mesmo tempo.
- 🟢 **CA-82**
  - **Dada** uma pessoa fornecedora,
  - **quando** ela passa a ser cliente também,
  - **então** o nome, o documento e os demais dados comuns continuam os mesmos.
- 🟢 **CA-83**
  - **Dada** uma pessoa com os papéis Cliente e Fornecedor,
  - **quando** o papel Cliente é retirado,
  - **então** os dados comuns e o papel Fornecedor, com os seus dados, são preservados.

**Cliente**

<hr style="margin: 18px 0;">
<h3 id="rn-16" style="margin: 18px 0;">RN-16 — Papel Cliente</h3>
<hr style="margin: 18px 0;">

*[Referência] [Decisão 2026-12-12] [Decisão 2026-12-15]*

- **Quem usa:** Vendas *[Referência]*; Financeiro *[Decisão 2026-12-30]*.
- **Para quê:** guardar o relacionamento comercial da empresa com a pessoa: limite de
  crédito, desconto, condição de pagamento e vendedor responsável *[Referência]*.
- **Combinado:** Guarda o relacionamento comercial de venda com a pessoa. Todos os dados
  são opcionais.
  - **Limite de crédito (R$):** quanto a empresa aceita vender a prazo. Padrão 0,00. De
    0,00 a 9.999.999.999.999,99, com até 2 casas decimais. O máximo é um limite técnico
    adotado pelo projeto, e não uma política comercial.
  - **Desconto fixo (%):** desconto aplicado por padrão. Padrão 0,00. De 0,00 a 100,00,
    com até 2 casas decimais. A aplicação do desconto numa venda é definida no módulo de
    Vendas.
  - **Condição de pagamento padrão:** atalho para a venda; vazio significa "livre
    (escolher na venda)". As condições são cadastradas no módulo de Vendas.
  - **Bloqueio automático por atraso:** marcação, desligada por padrão. O efeito do
    bloqueio pertence aos módulos de Financeiro e Vendas.
  - **Vendedor responsável:** opcional; no máximo um por cliente. A própria pessoa pode
    ser o seu vendedor responsável, se tiver os papéis Cliente e Vendedor. *[Referência]
    [Decisão 2026-12-12]*
    - **Quem pode ser indicado** *[Decisão 2026-12-15]*: uma pessoa da mesma empresa,
      ativa (RN-25) e não excluída (RN-26), que exerça o papel Vendedor com a situação
      ativo (RN-18); um papel Vendedor retirado não atende a essa exigência (RN-29).
    - **Quando é verificado** *[Decisão 2026-12-15]*: quando o vendedor responsável é
      indicado ou substituído, inclusive na reinclusão do papel Cliente, em que o vendedor
      guardado é verificado de novo (RN-29). Manter o mesmo vendedor responsável não é
      substituição. Quando a própria pessoa é indicada, vale o papel Vendedor como fica
      depois da alteração, que é avaliada pelo resultado de todas as mudanças enviadas
      (RN-24): a pessoa pode incluir ou ativar o papel Vendedor e se indicar na mesma
      operação. *[Decisão 2027-01-01]*
    - **Vínculos existentes** *[Decisão 2026-12-15]*: a inativação do vendedor e o
      bloqueio da pessoa vendedora não desfazem o vínculo, e o cliente pode ser alterado
      normalmente, mantendo o mesmo vendedor responsável. Já a retirada do papel Vendedor
      e a exclusão da pessoa vendedora encerram o relacionamento e, por isso, são
      recusadas enquanto houver cliente vinculado em atividade: uma pessoa não excluída,
      com o papel Cliente exercido, que tenha o vendedor como responsável. A recusa indica
      que o vendedor possui clientes vinculados; o usuário substitui ou remove o vendedor
      responsável desses clientes antes. O vínculo da própria pessoa conta na retirada do
      papel Vendedor e pode ser desfeito na mesma operação; não conta na exclusão, porque
      a própria pessoa é excluída junto. Os vínculos guardados de clientes excluídos ou
      com o papel Cliente retirado não impedem a retirada nem a exclusão; na reinclusão do
      papel Cliente, o vendedor guardado é verificado de novo (item "Quando é
      verificado"); na restauração do cliente, segue-se a RN-27; na exclusão definitiva do
      vendedor, a RN-28.
  - As observações continuam como dado da Pessoa (RN-09). Saldo devedor, gateway de
    pagamento e acesso do cliente estão na QUESTÃO-04. O cliente não tem situação própria
    (RN-15).
- **Problema evitado:** dados comerciais de cliente guardados em quem não é cliente, como
  um fornecedor ou uma transportadora *[Referência]*.

### 🔴 Verificações — Recusada

- 🔴 **CA-87**
  - **Dado** um cliente,
  - **quando** o limite de crédito é −0,01,
  - **então** o cadastro é recusado.
- 🔴 **CA-88**
  - **Dado** um cliente,
  - **quando** o limite de crédito é 10.000.000.000.000,00,
  - **então** o cadastro é recusado;
  - **e**, com 9.999.999.999.999,99, ele é aceito.
- 🔴 **CA-90**
  - **Dado** um cliente,
  - **quando** o desconto fixo é −0,01 ou 100,01,
  - **então** o cadastro é recusado.
- 🔴 **CA-92**
  - **Dado** um cliente,
  - **quando** o vendedor responsável indicado é uma pessoa sem o papel Vendedor,
  - **então** o cadastro é recusado.
- 🔴 **CA-93**
  - **Dado** um cliente,
  - **quando** o vendedor responsável indicado é de outra empresa,
  - **então** o cadastro é recusado.
- 🔴 **CA-336**
  - **Dada** a pessoa B, cujo papel Vendedor foi retirado, na mesma empresa do cliente A,
  - **quando** B é indicada como vendedor responsável de A,
  - **então** o cadastro é recusado.
- 🔴 **CA-337**
  - **Dada** a pessoa B excluída, com o papel Vendedor, na mesma empresa do cliente A,
  - **quando** B é indicada como vendedor responsável de A,
  - **então** o cadastro é recusado.
- 🔴 **CA-338**
  - **Dado** o vendedor B inativo, de uma pessoa ativa, na mesma empresa do cliente A sem
    vendedor responsável,
  - **quando** B é indicado como vendedor responsável de A,
  - **então** a alteração é recusada e A continua sem vendedor responsável.
- 🔴 **CA-339**
  - **Dada** a pessoa B bloqueada, com o papel Vendedor ativo, na mesma empresa do cliente
    A sem vendedor responsável,
  - **quando** B é indicada como vendedor responsável de A,
  - **então** a alteração é recusada e A continua sem vendedor responsável.
- 🔴 **CA-340**
  - **Dada** a pessoa A, cujo papel Cliente foi retirado quando tinha o vendedor
    responsável B, e a pessoa B, cujo papel Vendedor foi retirado depois,
  - **quando** o papel Cliente de A é incluído de novo sem alterar o vendedor
    responsável,
  - **então** a alteração é recusada, o papel Cliente de A continua retirado e os
    dados guardados continuam com o vendedor responsável B.
- 🔴 **CA-343**
  - **Dado** o cliente A com o vendedor responsável C, ativo, e o vendedor B inativo, na
    mesma empresa,
  - **quando** o vendedor responsável de A é substituído por B,
  - **então** a alteração é recusada e A continua com o vendedor responsável C.
- 🔴 **CA-348**
  - **Dada** a pessoa A, cujo papel Cliente foi retirado quando tinha o vendedor
    responsável B, e o vendedor B, inativado depois,
  - **quando** o papel Cliente de A é incluído de novo sem alterar o vendedor
    responsável,
  - **então** a alteração é recusada, o papel Cliente de A continua retirado e os
    dados guardados continuam com o vendedor responsável B.
- 🔴 **CA-349**
  - **Dada** a pessoa A, cujo papel Cliente foi retirado quando tinha o vendedor
    responsável B, e a pessoa B, bloqueada depois,
  - **quando** o papel Cliente de A é incluído de novo sem alterar o vendedor
    responsável,
  - **então** a alteração é recusada, o papel Cliente de A continua retirado e os
    dados guardados continuam com o vendedor responsável B.
- 🔴 **CA-516**
  - **Dada** a pessoa A, ativa e não excluída, com o papel Cliente sem vendedor
    responsável e com o papel Vendedor exercido com a situação ativo,
  - **quando**, na mesma alteração, o Vendedor é alterado para inativo e A é indicada
    como o seu próprio vendedor responsável,
  - **então** a alteração inteira é recusada com o motivo do vendedor responsável, e A
    continua com o Vendedor ativo e sem vendedor responsável.
- 🔴 **CA-517**
  - **Dada** a pessoa A, ativa e não excluída, só com o papel Cliente, sem vendedor
    responsável,
  - **quando**, na mesma alteração, o papel Vendedor é incluído com a situação inativo e
    A é indicada como o seu próprio vendedor responsável,
  - **então** a alteração inteira é recusada com o motivo do vendedor responsável, e A
    continua só com o papel Cliente, sem vendedor responsável.

### 🟢 Verificações — Aceita

- 🟢 **CA-84**
  - **Dada** uma pessoa,
  - **quando** ela recebe o papel Cliente sem dados comerciais,
  - **então** o cliente fica com limite 0,00, desconto 0,00, sem condição de pagamento,
    sem bloqueio automático e sem vendedor responsável.
- 🟢 **CA-85**
  - **Dada** uma pessoa com o papel Cliente,
  - **quando** o limite "1.500,00" e o desconto "5,00" são informados,
  - **então** eles são guardados no papel Cliente.
- 🟢 **CA-86**
  - **Dado** um cliente,
  - **quando** o limite de crédito é 0,00,
  - **então** é aceito.
- 🟢 **CA-89**
  - **Dado** um cliente,
  - **quando** o desconto fixo é 0,00 ou 100,00,
  - **então** é aceito.
- 🟢 **CA-91**
  - **Dado** o cliente A,
  - **quando** o vendedor responsável indicado é a pessoa B, da mesma empresa de A,
    ativa e não excluída, que exerce o papel Vendedor com a situação ativo,
  - **então** é aceito.
- 🟢 **CA-94**
  - **Dada** uma pessoa com o papel Cliente,
  - **quando** nenhum vendedor responsável é indicado,
  - **então** o cliente é cadastrado.
- 🟢 **CA-95**
  - **Dada** a pessoa A, ativa e não excluída, com o papel Cliente e com o papel
    Vendedor exercido com a situação ativo,
  - **quando** A é indicada como o seu próprio vendedor responsável, na mesma empresa,
  - **então** é aceito.
- 🟢 **CA-341**
  - **Dada** a pessoa A, cujo papel Cliente foi retirado quando tinha o vendedor
    responsável B; a pessoa B, cujo papel Vendedor foi retirado depois; e a pessoa C, da
    mesma empresa de A, ativa e não excluída, que exerce o papel Vendedor com a
    situação ativo,
  - **quando** o papel Cliente de A é incluído de novo com o vendedor responsável
    trocado por C,
  - **então** a alteração é aceita e A volta a ser cliente com o vendedor responsável
    C.
- 🟢 **CA-342**
  - **Dada** a pessoa A, cujo papel Cliente foi retirado quando tinha o vendedor
    responsável B, e a pessoa B, cujo papel Vendedor foi retirado depois,
  - **quando** o papel Cliente de A é incluído de novo sem vendedor responsável,
  - **então** a alteração é aceita e A volta a ser cliente sem vendedor responsável.
- 🟢 **CA-344**
  - **Dado** o cliente A com o vendedor responsável B, que foi inativado depois da
    indicação,
  - **quando** o limite de crédito de A é alterado mantendo B como vendedor
    responsável,
  - **então** a alteração é aceita e A continua com o vendedor responsável B.
- 🟢 **CA-345**
  - **Dado** o cliente A com o vendedor responsável B, cuja pessoa foi bloqueada depois
    da indicação,
  - **quando** o limite de crédito de A é alterado mantendo B como vendedor
    responsável,
  - **então** a alteração é aceita e A continua com o vendedor responsável B.
- 🟢 **CA-346**
  - **Dado** o cliente A com o vendedor responsável B, ativo,
  - **quando** B é alterado para inativo,
  - **então** a alteração é aceita e A continua com o vendedor responsável B.
- 🟢 **CA-347**
  - **Dado** o cliente A com o vendedor responsável B, ativo, de uma pessoa ativa,
  - **quando** a pessoa B é bloqueada,
  - **então** a alteração é aceita e A continua com o vendedor responsável B.
- 🟢 **CA-514**
  - **Dada** a pessoa A, ativa e não excluída, só com o papel Cliente, sem vendedor
    responsável,
  - **quando**, na mesma alteração, o papel Vendedor é incluído com a situação ativo e A
    é indicada como o seu próprio vendedor responsável,
  - **então** a alteração é aceita, e A passa a exercer o papel Vendedor e a ser o seu
    próprio vendedor responsável.
- 🟢 **CA-515**
  - **Dada** a pessoa A, ativa e não excluída, com o papel Cliente sem vendedor
    responsável e com o papel Vendedor exercido com a situação inativo,
  - **quando**, na mesma alteração, o Vendedor é alterado para ativo e A é indicada como
    o seu próprio vendedor responsável,
  - **então** a alteração é aceita, e A fica com o Vendedor ativo e como o seu próprio
    vendedor responsável.

**Fornecedor**

<hr style="margin: 18px 0;">
<h3 id="rn-17" style="margin: 18px 0;">RN-17 — Papel Fornecedor</h3>
<hr style="margin: 18px 0;">

*[Referência] [Decisão 2026-12-12] [Decisão 2026-12-15]*

- **Quem usa:** Estoque e logística, pelo prazo de entrega e pelo frete; Financeiro, pela
  chave PIX *[Decisão 2026-12-30]*.
- **Para quê:** escolher o fornecedor numa cotação, como o de menor prazo de entrega, e
  pagá-lo pela chave PIX *[Referência]*.
- **Combinado:** Guarda como a empresa compra da pessoa. Todos os dados são opcionais.
  - **Prazo de entrega (dias):** número inteiro, padrão 0. De 0 a 2.147.483.647; o máximo
    é um limite técnico adotado pelo projeto, e não uma política de compras.
  - **Pedido mínimo (R$):** padrão 0,00. De 0,00 a 9.999.999.999.999,99, com até 2 casas
    decimais; o máximo é um limite técnico. O tratamento de compras abaixo do pedido
    mínimo é definido no módulo de Compras.
  - **Frete padrão:** Nenhum, CIF (frete por conta do fornecedor, que entrega na empresa)
    ou FOB (frete por conta da empresa, que retira ou contrata o transporte). Padrão
    Nenhum.
  - **Chave PIX:** até 150 caracteres. Só os espaços do início e do fim são removidos;
    vazio após isso é considerado não informado. Sem validação de formato (seção 6).
  - O fornecedor não tem situação própria (RN-15).
- **Problema evitado:** dados de fornecimento guardados em quem não é fornecedor
  *[Referência]*.

### 🔴 Verificações — Recusada

- 🔴 **CA-98**
  - **Dado** um fornecedor,
  - **quando** o frete informado não é Nenhum, CIF ou FOB,
  - **então** o cadastro é recusado.
- 🔴 **CA-100**
  - **Dado** um fornecedor,
  - **quando** o prazo de entrega é −1,
  - **então** o cadastro é recusado.
- 🔴 **CA-101**
  - **Dado** um fornecedor,
  - **quando** o prazo de entrega é 2,5,
  - **então** o cadastro é recusado.
- 🔴 **CA-102**
  - **Dado** um fornecedor,
  - **quando** o prazo de entrega é 2.147.483.648,
  - **então** o cadastro é recusado;
  - **e**, com 2.147.483.647, ele é aceito.
- 🔴 **CA-104**
  - **Dado** um fornecedor,
  - **quando** o pedido mínimo é −0,01,
  - **então** o cadastro é recusado.
- 🔴 **CA-105**
  - **Dado** um fornecedor,
  - **quando** o pedido mínimo é 10.000.000.000.000,00,
  - **então** o cadastro é recusado;
  - **e**, com 9.999.999.999.999,99, ele é aceito.
- 🔴 **CA-106**
  - **Dado** um fornecedor,
  - **quando** o pedido mínimo é 500,555,
  - **então** o cadastro é recusado.
- 🔴 **CA-109**
  - **Dado** um fornecedor,
  - **quando** a chave PIX tem 151 caracteres,
  - **então** o cadastro é recusado.

### 🟢 Verificações — Aceita

- 🟢 **CA-96**
  - **Dada** uma pessoa,
  - **quando** ela recebe o papel Fornecedor sem dados de fornecimento,
  - **então** o fornecedor fica com prazo 0, pedido mínimo 0,00, frete "Nenhum" e sem
    chave PIX.
- 🟢 **CA-97**
  - **Dada** uma pessoa com o papel Fornecedor,
  - **quando** são informados prazo 7, pedido mínimo "500,00", frete "CIF" e a chave PIX
    "empresa@exemplo.com",
  - **então** esses dados são guardados no papel Fornecedor.
- 🟢 **CA-99**
  - **Dado** um fornecedor,
  - **quando** o prazo de entrega é 0,
  - **então** é aceito.
- 🟢 **CA-103**
  - **Dado** um fornecedor,
  - **quando** o pedido mínimo é 0,00,
  - **então** é aceito.
- 🟢 **CA-107**
  - **Dado** um fornecedor,
  - **quando** a chave PIX é "␣empresa@exemplo.com␣",
  - **então** ela é guardada como "empresa@exemplo.com".
- 🟢 **CA-108**
  - **Dado** um fornecedor,
  - **quando** a chave PIX contém só espaços,
  - **então** ela fica como não informada.
- 🟢 **CA-476**
  - **Dado** um fornecedor,
  - **quando** a chave PIX tem 150 caracteres,
  - **então** é aceita.

**Vendedor**

<hr style="margin: 18px 0;">
<h3 id="rn-18" style="margin: 18px 0;">RN-18 — Papel Vendedor</h3>
<hr style="margin: 18px 0;">

*[Referência] [Decisão 2026-12-12] [Decisão 2026-12-14] [Decisão 2026-12-15] [Decisão
2026-12-21]*

- **Quem usa:** Vendas *[Referência]*.
- **Para quê:** saber quem realizou cada venda e acompanhar metas, comissões e desempenho
  *[Referência]*.
- **Combinado:** Representa a empresa comercialmente e permite saber quem conduziu cada
  venda e acompanhar metas, comissões e desempenho. É independente do papel Colaborador:
  um representante externo pode ser vendedor sem ser colaborador, e um colaborador pode
  não ser vendedor. Todos os dados são opcionais.

  Dados *[Referência]*: código, nome de exibição, comissão padrão (%) (padrão 0,00), meta
  mensal (R$) (padrão 0,00), vendedor ativo (padrão ativo), data de admissão e data de
  inativação. A situação do vendedor segue o item Situação; o efeito da inativação sobre
  os clientes vinculados está na RN-16.

  Decisões do projeto *[Decisão 2026-12-12]*:

  - **Código:** até 30 caracteres; só os espaços do início e do fim são removidos; vazio
    após isso é considerado não informado. Quando informado, é único entre os vendedores
    da mesma empresa. A comparação ignora a diferença entre maiúsculas e minúsculas, e o
    código é guardado como foi informado. Na alteração, o próprio registro não entra na
    comparação. O código de um vendedor inativo continua reservado: inativação não é
    exclusão nem retirada.
  - **Código de pessoa excluída ou de papel retirado** *[Decisão 2026-12-14]*: não entram
    na comparação os códigos de pessoas excluídas (RN-26) nem os de papéis Vendedor
    retirados (RN-29). Na reinclusão do papel, o código guardado passa pela mesma
    verificação; se ele pertencer a outro vendedor da mesma empresa, a reinclusão é
    recusada (RN-29).
  - **Nome de exibição:** normalização da RN-02; até 120 caracteres.
  - **Comissão padrão:** de 0,00 a 100,00, com até 2 casas decimais. O cálculo da
    comissão é definido no módulo de Vendas.
  - **Meta mensal:** de 0,00 a 9.999.999.999.999,99, com até 2 casas decimais; o máximo é
    um limite técnico, e não uma política comercial.
  - **Datas:** a data de admissão e a data de inativação, quando informadas, ficam entre
    01/01/1900 e 31/12 do ano seguinte ao ano atual, inclusive, com o ano atual no
    horário de Brasília; a data de inativação não pode ser anterior à data de admissão.
  - **Situação** *[Decisão 2026-12-15]*: a marcação "vendedor ativo" define a situação do
    vendedor, ativo ou inativo, e pode ser alterada nos dois sentidos. A data de
    inativação é um registro opcional: não altera a situação, nem é exigida para o
    vendedor inativo, e um vendedor ativo pode tê-la. O vendedor inativo continua
    exercendo o papel: inativação não é retirada (RN-29). A situação do vendedor é
    independente da situação da Pessoa (RN-25); os efeitos da inativação em outros
    módulos estão na QUESTÃO-11.
- **Problema evitado:** tratar como vendedor quem só trabalha na empresa, ou deixar de
  fora o representante externo que vende sem ser funcionário *[Referência]*.

### 🔴 Verificações — Recusada

- 🔴 **CA-112**
  - **Dado** um vendedor com o código "V01" na empresa A,
  - **quando** outro vendedor da empresa A recebe o código "V01",
  - **então** o cadastro é recusado.
- 🔴 **CA-114**
  - **Dado** um vendedor,
  - **quando** o código tem 31 caracteres,
  - **então** o cadastro é recusado.
- 🔴 **CA-116**
  - **Dado** um vendedor,
  - **quando** o nome de exibição tem 121 caracteres,
  - **então** o cadastro é recusado.
- 🔴 **CA-118**
  - **Dado** um vendedor,
  - **quando** a comissão é −0,01 ou 100,01,
  - **então** o cadastro é recusado.
- 🔴 **CA-120**
  - **Dado** um vendedor,
  - **quando** a meta mensal é −0,01,
  - **então** o cadastro é recusado.
- 🔴 **CA-121**
  - **Dado** um vendedor,
  - **quando** a meta mensal é 10.000.000.000.000,00,
  - **então** o cadastro é recusado;
  - **e**, com 9.999.999.999.999,99, ela é aceita.
- 🔴 **CA-123**
  - **Dado** um vendedor com admissão em 01/03/2026,
  - **quando** a inativação é 28/02/2026,
  - **então** o cadastro é recusado.
- 🔴 **CA-125**
  - **Dado** um vendedor,
  - **quando** a comissão é 5,555,
  - **então** o cadastro é recusado.
- 🔴 **CA-126**
  - **Dado** um vendedor,
  - **quando** a meta mensal é 1.000,555,
  - **então** o cadastro é recusado.
- 🔴 **CA-127**
  - **Dado** um vendedor com o código "V01" na empresa A,
  - **quando** outro vendedor da empresa A recebe o código "v01",
  - **então** o cadastro é recusado.
- 🔴 **CA-130**
  - **Dado** um vendedor inativo com o código "V01" na empresa A,
  - **quando** outro vendedor da empresa A recebe "V01",
  - **então** o cadastro é recusado.
- 🔴 **CA-320**
  - **Dada** a pessoa A, cujo papel Vendedor foi retirado quando tinha o código "V01", e
    o vendedor B, que recebeu depois o código "V01" na mesma empresa,
  - **quando** o papel Vendedor de A é incluído de novo sem alterar o código,
  - **então** a alteração é recusada com a mensagem de que o código de vendedor já
    pertence a outro vendedor, o papel Vendedor de A continua retirado e os dados
    guardados continuam com o código "V01".
- 🔴 **CA-323**
  - **Dada** a pessoa A, cujo papel Vendedor foi retirado quando tinha o código "V01", e
    o vendedor B, que recebeu depois o código "v01" na mesma empresa,
  - **quando** o papel Vendedor de A é incluído de novo sem alterar o código,
  - **então** a alteração é recusada com a mensagem de que o código de vendedor já
    pertence a outro vendedor, o papel Vendedor de A continua retirado e os dados
    guardados continuam com o código "V01".
- 🔴 **CA-483**
  - **Dado** um vendedor,
  - **quando** a data de admissão é 31/12/1899,
  - **então** o cadastro é recusado.
- 🔴 **CA-485**
  - **Dado** um vendedor,
  - **quando** a data de admissão é 01/01 do segundo ano após o ano atual,
  - **então** o cadastro é recusado.
- 🔴 **CA-487**
  - **Dado** um vendedor sem data de admissão,
  - **quando** a data de inativação é 31/12/1899,
  - **então** o cadastro é recusado.
- 🔴 **CA-489**
  - **Dado** um vendedor sem data de admissão,
  - **quando** a data de inativação é 01/01 do segundo ano após o ano atual,
  - **então** o cadastro é recusado.

### 🟢 Verificações — Aceita

- 🟢 **CA-110**
  - **Dada** uma pessoa,
  - **quando** ela recebe o papel Vendedor sem dados,
  - **então** o vendedor fica ativo, com comissão 0,00, meta 0,00, sem código, sem nome
    de exibição e sem datas.
- 🟢 **CA-111**
  - **Dada** uma pessoa com o papel Vendedor e sem o papel Colaborador,
  - **quando** ela é cadastrada,
  - **então** é aceita.
- 🟢 **CA-113**
  - **Dado** um vendedor com o código "V01" na empresa A,
  - **quando** um vendedor da empresa B recebe o código "V01",
  - **então** é aceito.
- 🟢 **CA-115**
  - **Dado** um vendedor,
  - **quando** o nome de exibição é "␣Marcos␣␣Vendas␣",
  - **então** ele é guardado como "Marcos Vendas".
- 🟢 **CA-117**
  - **Dado** um vendedor,
  - **quando** a comissão é 0,00 ou 100,00,
  - **então** é aceita.
- 🟢 **CA-119**
  - **Dado** um vendedor,
  - **quando** a meta mensal é 0,00,
  - **então** é aceita.
- 🟢 **CA-122**
  - **Dado** um vendedor com admissão em 01/03/2026,
  - **quando** a inativação é 01/03/2026,
  - **então** é aceita.
- 🟢 **CA-124**
  - **Dado** um vendedor,
  - **quando** o código contém só espaços,
  - **então** ele fica como não informado;
  - **e** dois vendedores sem código na mesma empresa são aceitos.
- 🟢 **CA-128**
  - **Dada** uma pessoa excluída com o papel Vendedor e o código "V01" na empresa A,
  - **quando** outro vendedor da empresa A recebe "V01",
  - **então** é aceito.
- 🟢 **CA-129**
  - **Dado** um vendedor com o código "V01",
  - **quando** ele é alterado mantendo o mesmo código,
  - **então** a alteração é aceita.
- 🟢 **CA-318**
  - **Dada** uma pessoa cujo papel Vendedor foi retirado quando tinha o código "V01" na
    empresa A,
  - **quando** outro vendedor da empresa A recebe "V01",
  - **então** é aceito.
- 🟢 **CA-319**
  - **Dada** uma pessoa cujo papel Vendedor foi retirado quando tinha o código "V01", sem
    outro vendedor com esse código na mesma empresa,
  - **quando** o papel Vendedor é incluído de novo sem alterar o código,
  - **então** a alteração é aceita e ela volta a ser vendedora com o código "V01".
- 🟢 **CA-321**
  - **Dada** a pessoa A, cujo papel Vendedor foi retirado quando tinha o código "V01", e
    o vendedor B, que recebeu depois o código "V01" na mesma empresa,
  - **quando** o papel Vendedor de A é incluído de novo com o código alterado para
    "V02", que nenhum outro vendedor da empresa usa,
  - **então** a alteração é aceita e A volta a ser vendedora com o código "V02".
- 🟢 **CA-322**
  - **Dada** a pessoa A, cujo papel Vendedor foi retirado quando tinha o código "V01", e
    o vendedor B, que recebeu depois o código "V01" na mesma empresa,
  - **quando** o papel Vendedor de A é incluído de novo com o código removido,
  - **então** a alteração é aceita e A volta a ser vendedora sem código.
- 🟢 **CA-328**
  - **Dado** um vendedor ativo sem data de inativação,
  - **quando** ele é alterado para inativo sem informar a data,
  - **então** a alteração é aceita e ele fica inativo, sem data de inativação.
- 🟢 **CA-329**
  - **Dado** um vendedor inativo com a data de inativação 10/03/2026,
  - **quando** ele é alterado para ativo sem alterar a data,
  - **então** a alteração é aceita e ele fica ativo, com a data 10/03/2026 mantida.
- 🟢 **CA-330**
  - **Dado** um vendedor ativo sem data de admissão,
  - **quando** a data de inativação informada, dentro da faixa da RN-18, é anterior ou
    posterior à data atual,
  - **então** a alteração é aceita e ele continua ativo.
- 🟢 **CA-331**
  - **Dada** uma pessoa com o papel Vendedor ativo, com o código "V01" e a comissão
    padrão 5,00,
  - **quando** o vendedor é alterado para inativo,
  - **então** a alteração é aceita e a pessoa continua com o papel Vendedor, inativo,
    com o código "V01" e a comissão 5,00.
- 🟢 **CA-477**
  - **Dado** um vendedor,
  - **quando** o código tem 30 caracteres,
  - **então** é aceito.
- 🟢 **CA-478**
  - **Dado** um vendedor,
  - **quando** o nome de exibição tem 120 caracteres,
  - **então** é aceito.
- 🟢 **CA-482**
  - **Dado** um vendedor,
  - **quando** a data de admissão é 01/01/1900,
  - **então** é aceita.
- 🟢 **CA-484**
  - **Dado** um vendedor,
  - **quando** a data de admissão é 31/12 do ano seguinte ao ano atual,
  - **então** é aceita.
- 🟢 **CA-486**
  - **Dado** um vendedor sem data de admissão,
  - **quando** a data de inativação é 01/01/1900,
  - **então** é aceita.
- 🟢 **CA-488**
  - **Dado** um vendedor sem data de admissão,
  - **quando** a data de inativação é 31/12 do ano seguinte ao ano atual,
  - **então** é aceita.

**Transportadora**

<hr style="margin: 18px 0;">
<h3 id="rn-19" style="margin: 18px 0;">RN-19 — Papel Transportadora</h3>
<hr style="margin: 18px 0;">

*[Referência] [Decisão 2026-12-12]*

- **Quem usa:** Estoque e logística *[Referência]*.
- **Para quê:** falar com o responsável pela entrega e acompanhar o rastreio das
  mercadorias *[Referência]*.
- **Combinado:** Registra quem entrega as mercadorias e liga o sistema à logística da
  empresa. Telefone, endereço e CNPJ continuam na Pessoa. Todos os dados são opcionais,
  sem valor padrão.

  Dados *[Referência]*: contato responsável (gerente ou operacional) e site de rastreio.

  Decisões do projeto *[Decisão 2026-12-12]*:

  - **Contato responsável:** normalização da RN-02; até 100 caracteres; vazio após a
    normalização é considerado não informado.
  - **Site de rastreio:** só os espaços do início e do fim são removidos; até 150
    caracteres; vazio após isso é considerado não informado; sem validação de formato de
    URL (seção 6).
- **Problema evitado:** dados de entrega guardados em quem não é transportadora
  *[Referência]*.

### 🔴 Verificações — Recusada

- 🔴 **CA-137**
  - **Dada** uma transportadora,
  - **quando** o contato responsável tem 101 caracteres,
  - **então** o cadastro é recusado.
- 🔴 **CA-139**
  - **Dada** uma transportadora,
  - **quando** o site tem 151 caracteres,
  - **então** o cadastro é recusado.

### 🟢 Verificações — Aceita

- 🟢 **CA-134**
  - **Dada** uma pessoa,
  - **quando** ela recebe o papel Transportadora sem dados,
  - **então** a transportadora fica sem contato responsável e sem site de rastreio.
- 🟢 **CA-135**
  - **Dada** uma pessoa com o papel Transportadora,
  - **quando** são informados o contato "Roberto (Gerente de Frota)" e o site
    "www.jadlog.com.br/rastreio",
  - **então** eles são guardados no papel Transportadora.
- 🟢 **CA-136**
  - **Dada** uma transportadora,
  - **quando** o contato responsável é "␣Roberto␣␣Silva␣",
  - **então** ele é guardado como "Roberto Silva".
- 🟢 **CA-138**
  - **Dada** uma transportadora,
  - **quando** o site é "␣www.jadlog.com.br/rastreio␣",
  - **então** ele é guardado como "www.jadlog.com.br/rastreio".
- 🟢 **CA-140**
  - **Dada** uma transportadora,
  - **quando** o site contém só espaços,
  - **então** ele fica como não informado.
- 🟢 **CA-479**
  - **Dada** uma transportadora,
  - **quando** o contato responsável tem 100 caracteres,
  - **então** é aceito.
- 🟢 **CA-480**
  - **Dada** uma transportadora,
  - **quando** o site tem 150 caracteres,
  - **então** é aceito.

**Colaborador**

<hr style="margin: 18px 0;">
<h3 id="rn-20" style="margin: 18px 0;">RN-20 — Papel Colaborador</h3>
<hr style="margin: 18px 0;">

*[Referência] [Decisão 2026-12-12] [Decisão 2026-12-15] [Decisão 2026-12-21]*

- **Quem usa:** Financeiro *[Decisão 2026-12-30]*.
- **Para quê:** registrar quem trabalha para a empresa e os dados desse trabalho: cargo,
  salário e data de admissão *[Referência]*.
- **Combinado:** Quem trabalha para a empresa e a ajuda a operar no dia a dia (caixa,
  estoquista, comprador, auxiliar administrativo, gerente). Representa uma relação
  operacional, e não de compra ou venda. O colaborador não é, por si só, um usuário do
  sistema. Todos os dados são opcionais, sem valor padrão.

  Dados *[Referência]*: cargo ou função, salário e data de admissão.

  Decisões do projeto *[Decisão 2026-12-12]*:

  - **Cargo:** normalização da RN-02; até 150 caracteres; vazio após a normalização é
    considerado não informado.
  - **Salário:** sem valor padrão (vazio é considerado não informado); de 0,00 a
    9.999.999.999.999,99, com até 2 casas decimais; o máximo é um limite técnico. É um
    dado pessoal de natureza confidencial (não é dado pessoal sensível na classificação
    do art. 5º, II, da LGPD); a proteção está no RNF-02, e quem pode vê-lo, na
    QUESTÃO-13.
  - **Data de admissão:** precisa ser uma data válida, entre 01/01/1900 e 31/12 do ano
    seguinte ao ano atual, inclusive, com o ano atual no horário de Brasília.
  - **Dados de acesso** (usuário, senha e módulos liberados): fora deste módulo
    (DECISÃO-03); insumos registrados na QUESTÃO-04.
  - O colaborador não tem situação própria (RN-15); a observação é dado da Pessoa (RN-09).
- **Problema evitado:** dados de trabalho guardados em quem não é colaborador, como um
  cliente ou um fornecedor *[Referência]*.

### 🔴 Verificações — Recusada

- 🔴 **CA-145**
  - **Dado** um colaborador,
  - **quando** o cargo tem 151 caracteres,
  - **então** o cadastro é recusado.
- 🔴 **CA-147**
  - **Dado** um colaborador,
  - **quando** o salário é −0,01,
  - **então** o cadastro é recusado.
- 🔴 **CA-148**
  - **Dado** um colaborador,
  - **quando** o salário é 10.000.000.000.000,00,
  - **então** o cadastro é recusado;
  - **e**, com 9.999.999.999.999,99, ele é aceito.
- 🔴 **CA-149**
  - **Dado** um colaborador,
  - **quando** o salário é 2.500,555,
  - **então** o cadastro é recusado.
- 🔴 **CA-151**
  - **Dado** um colaborador,
  - **quando** a data de admissão é 30/02/2026,
  - **então** o cadastro é recusado.
- 🔴 **CA-491**
  - **Dado** um colaborador,
  - **quando** a data de admissão é 31/12/1899,
  - **então** o cadastro é recusado.
- 🔴 **CA-493**
  - **Dado** um colaborador,
  - **quando** a data de admissão é 01/01 do segundo ano após o ano atual,
  - **então** o cadastro é recusado.

### 🟢 Verificações — Aceita

- 🟢 **CA-141**
  - **Dada** uma pessoa,
  - **quando** ela recebe o papel Colaborador sem dados,
  - **então** o colaborador fica sem cargo, sem salário e sem data de admissão.
- 🟢 **CA-142**
  - **Dada** uma pessoa com o papel Colaborador,
  - **quando** são informados o cargo "Caixa", o salário "2.500,00" e a admissão em
    01/03/2026,
  - **então** eles são guardados no papel Colaborador.
- 🟢 **CA-143**
  - **Dada** uma pessoa com o papel Colaborador,
  - **quando** nenhum usuário de acesso é informado,
  - **então** ela é aceita.
- 🟢 **CA-144**
  - **Dado** um colaborador,
  - **quando** o cargo é "␣Auxiliar␣␣Administrativo␣",
  - **então** ele é guardado como "Auxiliar Administrativo".
- 🟢 **CA-146**
  - **Dado** um colaborador,
  - **quando** o salário não é informado,
  - **então** ele fica como não informado.
- 🟢 **CA-150**
  - **Dado** um colaborador,
  - **quando** a data de admissão é 29/02/2024,
  - **então** é aceita.
- 🟢 **CA-481**
  - **Dado** um colaborador,
  - **quando** o cargo tem 150 caracteres,
  - **então** é aceito.
- 🟢 **CA-490**
  - **Dado** um colaborador,
  - **quando** a data de admissão é 01/01/1900,
  - **então** é aceita.
- 🟢 **CA-492**
  - **Dado** um colaborador,
  - **quando** a data de admissão é 31/12 do ano seguinte ao ano atual,
  - **então** é aceita.

### 5.4 Endereços e contatos (atividade 1.5)

Endereços e contatos pertencem à Pessoa e podem existir várias vezes: os endereços
representam locais (matriz, filial, local de entrega, cobrança); os contatos representam
as pessoas com quem a empresa conversa. *[Referência]*

**Endereços**

<hr style="margin: 18px 0;">
<h3 id="rn-21" style="margin: 18px 0;">RN-21 — Endereços</h3>
<hr style="margin: 18px 0;">

*[Referência] [Decisão 2026-12-12]*

- **Quem usa:** Estoque e logística e Contabilidade *[Referência]*; Financeiro
  *[Decisão 2026-12-30]*.
- **Para quê:** saber onde fica cada local da pessoa e a finalidade dele, como a matriz, a
  filial ou o local de entrega *[Referência]*.
- **Combinado:** A Pessoa possui uma lista de endereços, **opcional**. Os dados de
  endereço não se repetem no cadastro geral da Pessoa. As regras do endereço principal
  estão na RN-22 · INV-03.

  Dados *[Referência]*:

  - **Obrigatórios em cada endereço informado:** nome do local, CEP, logradouro, número,
    bairro, cidade e UF.
  - **Opcionais:** complemento e código IBGE do município.
  - **Tamanho máximo:** nome do local 60, logradouro 150, número 20, complemento 150,
    bairro 100 e cidade 100 caracteres, sem mínimo.
  - **Número:** texto livre; aceita, por exemplo, "S/N", "123-A" e "KM 12".
  - **CEP:** oito dígitos.
  - **UF:** duas letras.

  Decisões do projeto *[Decisão 2026-12-12]*:

  - **Nome do local obrigatório:** identifica a finalidade do endereço (a referência
    diverge entre o formulário, que o exige, e o modelo de dados, que o aceita vazio).
  - **Código IBGE opcional:** a exigência do código para a emissão da nota fiscal pertence
    ao módulo fiscal.
  - **Normalização:** nome do local, logradouro, número, complemento, bairro e cidade
    recebem a normalização da RN-02, e os tamanhos são contados após ela. Vazio após a
    normalização é considerado não informado: nos campos obrigatórios, o endereço é
    recusado; no complemento, fica sem complemento.
  - **CEP:** aceito somente com oito dígitos consecutivos ("01001000") ou no formato
    convencional "00000-000" ("01001-000"); qualquer outro formato é recusado. É guardado
    sem máscara, com os oito dígitos e preservando os zeros à esquerda.
  - **UF:** convertida para maiúsculas; precisa ser uma das 27 unidades federativas (26
    estados e o Distrito Federal).
  - **Código IBGE:** quando informado, exatamente 7 dígitos.
  - **Espaços no CEP, na UF e no código IBGE:** antes da validação, são removidos somente
    os espaços do início e do fim; espaços no meio tornam o valor inválido. No código
    IBGE, vazio após a remoção é considerado não informado.
- **Problema evitado:** os campos "endereço 1", "endereço 2" e "endereço 3" no cadastro da
  pessoa, que o transformam numa bagunça quando surge mais um endereço *[Referência]*.

### 🔴 Verificações — Recusada

- 🔴 **CA-154**
  - **Dada** uma pessoa,
  - **quando** é informado um endereço sem o nome do local e com os demais dados
    válidos,
  - **então** o endereço é recusado com a mensagem de que o nome do local é
    obrigatório.
- 🔴 **CA-155**
  - **Dada** uma pessoa,
  - **quando** é informado um endereço sem o CEP e com os demais dados válidos,
  - **então** o endereço é recusado com a mensagem de que o CEP é obrigatório.
- 🔴 **CA-156**
  - **Dada** uma pessoa,
  - **quando** é informado um endereço sem o logradouro e com os demais dados válidos,
  - **então** o endereço é recusado com a mensagem de que o logradouro é obrigatório.
- 🔴 **CA-157**
  - **Dada** uma pessoa,
  - **quando** é informado um endereço sem o número e com os demais dados válidos,
  - **então** o endereço é recusado com a mensagem de que o número é obrigatório.
- 🔴 **CA-158**
  - **Dada** uma pessoa,
  - **quando** é informado um endereço sem o bairro e com os demais dados válidos,
  - **então** o endereço é recusado com a mensagem de que o bairro é obrigatório.
- 🔴 **CA-159**
  - **Dada** uma pessoa,
  - **quando** é informado um endereço sem a cidade e com os demais dados válidos,
  - **então** o endereço é recusado com a mensagem de que a cidade é obrigatória.
- 🔴 **CA-160**
  - **Dada** uma pessoa,
  - **quando** é informado um endereço sem a UF e com os demais dados válidos,
  - **então** o endereço é recusado com a mensagem de que a UF é obrigatória.
- 🔴 **CA-162**
  - **Dada** uma pessoa,
  - **quando** é informado um endereço com os demais dados válidos e o bairro
    "␣␣␣",
  - **então** o endereço é recusado com a mensagem de que o bairro é obrigatório.
- 🔴 **CA-165**
  - **Dada** uma pessoa,
  - **quando** é informado um endereço com os demais dados válidos e o nome do local
    com 61 caracteres,
  - **então** o endereço é recusado.
- 🔴 **CA-167**
  - **Dada** uma pessoa,
  - **quando** é informado um endereço com os demais dados válidos e o logradouro com
    151 caracteres,
  - **então** o endereço é recusado.
- 🔴 **CA-169**
  - **Dada** uma pessoa,
  - **quando** é informado um endereço com os demais dados válidos e o número com 21
    caracteres,
  - **então** o endereço é recusado.
- 🔴 **CA-171**
  - **Dada** uma pessoa,
  - **quando** é informado um endereço com os demais dados válidos e o complemento com
    151 caracteres,
  - **então** o endereço é recusado.
- 🔴 **CA-173**
  - **Dada** uma pessoa,
  - **quando** é informado um endereço com os demais dados válidos e o bairro com 101
    caracteres,
  - **então** o endereço é recusado.
- 🔴 **CA-175**
  - **Dada** uma pessoa,
  - **quando** é informado um endereço com os demais dados válidos e a cidade com 101
    caracteres,
  - **então** o endereço é recusado.
- 🔴 **CA-179**
  - **Dada** uma pessoa,
  - **quando** é informado um endereço com os demais dados válidos e o CEP "0100-1000",
  - **então** o endereço é recusado com a mensagem de que o CEP é inválido.
- 🔴 **CA-180**
  - **Dada** uma pessoa,
  - **quando** é informado um endereço com os demais dados válidos e o CEP "0100100"
    (sete dígitos) ou "010010000" (nove dígitos),
  - **então** o endereço é recusado com a mensagem de que o CEP é inválido.
- 🔴 **CA-181**
  - **Dada** uma pessoa,
  - **quando** é informado um endereço com os demais dados válidos e o CEP "01001-00A",
  - **então** o endereço é recusado com a mensagem de que o CEP é inválido.
- 🔴 **CA-183**
  - **Dada** uma pessoa,
  - **quando** é informado um endereço com os demais dados válidos e a UF "XX",
  - **então** o endereço é recusado com a mensagem de que a UF é inválida.
- 🔴 **CA-184**
  - **Dada** uma pessoa,
  - **quando** é informado um endereço com os demais dados válidos e a UF "S", "SPP" ou
    "S1",
  - **então** o endereço é recusado com a mensagem de que a UF é inválida.
- 🔴 **CA-186**
  - **Dada** uma pessoa,
  - **quando** é informado um endereço com os demais dados válidos e o código IBGE
    "355030" (seis dígitos) ou "35503080" (oito dígitos),
  - **então** o endereço é recusado com a mensagem de que o código IBGE é inválido.
- 🔴 **CA-187**
  - **Dada** uma pessoa,
  - **quando** é informado um endereço com os demais dados válidos e o código IBGE
    "35503A8",
  - **então** o endereço é recusado com a mensagem de que o código IBGE é inválido.
- 🔴 **CA-189**
  - **Dada** uma pessoa,
  - **quando** é informado um endereço com os demais dados válidos e o CEP
    "01001␣000",
  - **então** o endereço é recusado com a mensagem de que o CEP é inválido.

### 🟢 Verificações — Aceita

- 🟢 **CA-152**
  - **Dado** um cadastro com os demais dados válidos,
  - **quando** nenhum endereço é informado,
  - **então** a pessoa é cadastrada sem endereço.
- 🟢 **CA-153**
  - **Dada** uma pessoa,
  - **quando** é informado um endereço com nome do local "Matriz", CEP "01001-000",
    logradouro "Praça da Sé", número "100", bairro "Sé", cidade "São Paulo" e UF
    "SP", sem complemento e sem código IBGE,
  - **então** o endereço é aceito.
- 🟢 **CA-161**
  - **Dada** uma pessoa,
  - **quando** é informado um endereço com os demais dados válidos e o logradouro
    "␣Rua␣␣das␣Flores␣",
  - **então** o endereço é aceito e o logradouro é guardado como "Rua das Flores".
- 🟢 **CA-163**
  - **Dada** uma pessoa,
  - **quando** é informado um endereço com os demais dados válidos e o complemento
    "␣␣␣",
  - **então** o endereço é aceito sem complemento.
- 🟢 **CA-164**
  - **Dada** uma pessoa,
  - **quando** é informado um endereço com os demais dados válidos e o nome do local
    com 60 caracteres,
  - **então** o endereço é aceito.
- 🟢 **CA-166**
  - **Dada** uma pessoa,
  - **quando** é informado um endereço com os demais dados válidos e o logradouro com
    150 caracteres,
  - **então** o endereço é aceito.
- 🟢 **CA-168**
  - **Dada** uma pessoa,
  - **quando** é informado um endereço com os demais dados válidos e o número com 20
    caracteres,
  - **então** o endereço é aceito.
- 🟢 **CA-170**
  - **Dada** uma pessoa,
  - **quando** é informado um endereço com os demais dados válidos e o complemento com
    150 caracteres,
  - **então** o endereço é aceito.
- 🟢 **CA-172**
  - **Dada** uma pessoa,
  - **quando** é informado um endereço com os demais dados válidos e o bairro com 100
    caracteres,
  - **então** o endereço é aceito.
- 🟢 **CA-174**
  - **Dada** uma pessoa,
  - **quando** é informado um endereço com os demais dados válidos e a cidade com 100
    caracteres,
  - **então** o endereço é aceito.
- 🟢 **CA-176**
  - **Dada** uma pessoa,
  - **quando** é informado um endereço com os demais dados válidos e o número "S/N",
    "123-A" ou "KM 12",
  - **então** o endereço é aceito com o número informado.
- 🟢 **CA-177**
  - **Dada** uma pessoa,
  - **quando** é informado um endereço com os demais dados válidos e o CEP "01001-000",
  - **então** o endereço é aceito e o CEP é guardado como "01001000".
- 🟢 **CA-178**
  - **Dada** uma pessoa,
  - **quando** é informado um endereço com os demais dados válidos e o CEP "01001000",
  - **então** o endereço é aceito e o CEP é guardado como "01001000", com oito
    dígitos e o zero à esquerda preservado.
- 🟢 **CA-182**
  - **Dada** uma pessoa,
  - **quando** é informado um endereço com os demais dados válidos e a UF "sp",
  - **então** o endereço é aceito e a UF é guardada como "SP".
- 🟢 **CA-185**
  - **Dada** uma pessoa,
  - **quando** é informado um endereço com os demais dados válidos e o código IBGE
    "3550308",
  - **então** o endereço é aceito com esse código.
- 🟢 **CA-188**
  - **Dada** uma pessoa,
  - **quando** é informado um endereço com os demais dados válidos e o CEP
    "␣01001-000␣",
  - **então** o endereço é aceito e o CEP é guardado como "01001000".
- 🟢 **CA-190**
  - **Dada** uma pessoa,
  - **quando** é informado um endereço com os demais dados válidos e a UF "␣sp␣",
  - **então** o endereço é aceito e a UF é guardada como "SP".
- 🟢 **CA-191**
  - **Dada** uma pessoa,
  - **quando** é informado um endereço com os demais dados válidos e o código IBGE
    "␣3550308␣",
  - **então** o endereço é aceito e o código é guardado como "3550308".
- 🟢 **CA-192**
  - **Dada** uma pessoa,
  - **quando** é informado um endereço com os demais dados válidos e o código IBGE
    "␣␣␣",
  - **então** o endereço é aceito sem código IBGE.

**Endereço principal**

<hr style="margin: 18px 0;">
<h3 id="rn-22" style="margin: 18px 0;">RN-22 · INV-03 — Endereço principal</h3>
<hr style="margin: 18px 0;">

*[Referência] [Decisão 2026-12-12] [Decisão 2026-12-29]*

- **Quem usa:** Contabilidade, pelo endereço da sede ou fiscal *[Referência]*; Estoque e
  logística e Financeiro, pelo endereço usado por padrão na entrega e na cobrança
  *[Decisão 2026-12-30]*.
- **Para quê:** indicar qual dos endereços da pessoa é usado por padrão *[Referência]*.
- **Combinado:** Quando a Pessoa possui endereços, **exatamente um** deles é o principal:
  o endereço usado por padrão. *[Referência]* para a finalidade; as regras abaixo são
  decisões do projeto *[Decisão 2026-12-12]*.
  - **Inclusão:** o primeiro endereço da Pessoa torna-se o principal automaticamente. Um
    novo endereço entra como secundário, salvo se for marcado como principal; nesse
    caso, aplica-se a troca.
  - **Troca:** marcar outro endereço como principal desmarca o anterior na mesma
    operação.
  - **Mais de um principal na mesma operação** *[Decisão 2026-12-29]*: quando o cadastro
    ou a edição traz mais de um endereço marcado como principal, vale o último marcado,
    na ordem da lista de endereços, pela troca; os demais ficam como secundários.
  - **Desmarcar:** o principal só deixa de ser principal quando outro endereço é marcado
    no seu lugar; desmarcá-lo sem definir outro é recusado.
  - **Remoção:** um endereço secundário pode ser removido. O principal só pode ser
    removido quando é o único endereço; havendo outros, a remoção é recusada até outro
    endereço ser definido como principal.
  - **Consulta de CNPJ (RF-02):** os dados de endereço retornados preenchem o endereço
    principal no formulário, sem salvar; os demais endereços não são alterados.
- **Problema evitado:** uma pessoa com endereços e nenhum principal, ou com mais de um,
  sem saber qual usar *[Decisão 2026-12-30]*.

### 🔴 Verificações — Recusada

- 🔴 **CA-197**
  - **Dada** uma pessoa com o endereço A como principal e o endereço B como secundário,
  - **quando** a marca de principal de A é retirada sem que outro endereço seja marcado
    como principal,
  - **então** a alteração é recusada com a mensagem de que é preciso definir outro
    endereço principal, e A continua como o principal.
- 🔴 **CA-198**
  - **Dada** uma pessoa com um único endereço, que é o principal,
  - **quando** a marca de principal desse endereço é retirada,
  - **então** a alteração é recusada com a mensagem de que a pessoa com endereços precisa
    ter um endereço principal, e o endereço continua como o principal.
- 🔴 **CA-200**
  - **Dada** uma pessoa com o endereço A como principal e o endereço B como secundário,
  - **quando** a remoção de A é pedida,
  - **então** ela é recusada com a mensagem de que é preciso definir outro endereço
    principal antes, e A e B são preservados.

### 🟢 Verificações — Aceita

- 🟢 **CA-193**
  - **Dada** uma pessoa sem endereços,
  - **quando** o primeiro endereço é cadastrado sem a marca de principal,
  - **então** ele é cadastrado como o principal.
- 🟢 **CA-194**
  - **Dada** uma pessoa com o endereço A como principal,
  - **quando** o endereço B é cadastrado sem a marca de principal,
  - **então** B é cadastrado como secundário e A continua como o principal.
- 🟢 **CA-195**
  - **Dada** uma pessoa com o endereço A como principal,
  - **quando** o endereço B é cadastrado com a marca de principal,
  - **então** B passa a ser o principal e A passa a ser secundário.
- 🟢 **CA-196**
  - **Dada** uma pessoa com o endereço A como principal e o endereço B como secundário,
  - **quando** B é marcado como principal,
  - **então** B passa a ser o principal, A passa a ser secundário e a pessoa continua com
    um único endereço principal.
- 🟢 **CA-199**
  - **Dada** uma pessoa com o endereço A como principal e o endereço B como secundário,
  - **quando** B é removido,
  - **então** a remoção é feita e A continua como o principal.
- 🟢 **CA-201**
  - **Dada** uma pessoa com o endereço A como principal e o endereço B como secundário,
  - **quando** B é marcado como principal e depois A é removido,
  - **então** a remoção é feita e B continua como o principal.
- 🟢 **CA-202**
  - **Dada** uma pessoa com um único endereço, que é o principal,
  - **quando** ele é removido,
  - **então** a remoção é feita e a pessoa fica sem endereço.
- 🟢 **CA-203**
  - **Dada** uma pessoa jurídica com o endereço A como principal e o endereço B como
    secundário,
  - **quando** a consulta de CNPJ retorna um endereço,
  - **então** somente os dados de A são substituídos no formulário pelos dados retornados,
    e os dados de B não são alterados.
- 🟢 **CA-509**
  - **Dado** um cadastro com os demais dados válidos,
  - **quando** são informados os endereços A, B e C, nessa ordem, com A e C marcados como
    principal,
  - **então** a pessoa é cadastrada com C como o principal e A e B como secundários.
- 🟢 **CA-510**
  - **Dada** uma pessoa com o endereço A como principal e o endereço B como secundário,
  - **quando** a alteração traz A e B marcados como principal, com A antes de B na lista,
  - **então** a alteração é aceita, B passa a ser o principal e A passa a ser secundário.

**Busca por CEP**

<hr style="margin: 18px 0;">
<h3 id="rf-03" style="margin: 18px 0;">RF-03 — Busca por CEP</h3>
<hr style="margin: 18px 0;">

*[Referência] [Decisão 2026-12-12]*

- **Para quê:** preencher o endereço a partir do CEP *[Referência]*, sem digitar
  logradouro, bairro e cidade *[Decisão 2026-12-30]*.
- **Combinado:** Ao informar o CEP de um endereço, o sistema consulta um serviço externo e
  preenche parte do endereço. A busca é um auxílio de preenchimento, e não uma validação:
  nada é gravado até o usuário salvar.
  - **Disponível:** em qualquer endereço da Pessoa, principal ou secundário.
  - **Pré-condição:** o CEP no formato aceito pela RN-21, após a remoção dos espaços do
    início e do fim. Fora desse formato, a busca não é feita e nenhum aviso é exibido; o
    erro aparece ao salvar.
  - **Dados preenchidos no formulário:** logradouro, bairro, cidade, UF e código IBGE,
    substituindo o que já estava preenchido. Nome do local, número e complemento não são
    alterados. Os campos preenchidos continuam editáveis.
  - **Retorno parcial:** campos que o serviço não retorna, como o logradouro e o bairro de
    um CEP geral de município, ficam vazios; os obrigatórios precisam ser preenchidos
    antes de salvar (RN-21).
  - **CEP não encontrado:** aviso "CEP não encontrado."; o formulário não é alterado, e o
    endereço pode ser preenchido manualmente e salvo.
  - **Falha do serviço:** aviso de que a busca está indisponível e de que o endereço pode
    ser preenchido manualmente; o formulário não é alterado.
  - *Origem:* a busca, os dados preenchidos, a substituição, a pré-condição de oito
    dígitos e o aviso de CEP não encontrado vêm da referência. Permitir salvar o CEP não
    encontrado e o aviso de falha do serviço são decisões do projeto.
- **Problema evitado:** os erros de digitação no endereço *[Decisão 2026-12-30]*.

*Os CEPs e os retornos dos critérios são exemplos, sem depender de um serviço específico.*

### 🔴 Verificações — Recusada

- 🔴 **CA-211**
  - **Dado** um endereço com o CEP "99999-999", que o serviço não encontra,
  - **quando** a busca é feita,
  - **então** o aviso "CEP não encontrado." é exibido e o formulário não é alterado.
- 🔴 **CA-213**
  - **Dado** um endereço com o CEP "01001-000",
  - **quando** o serviço está indisponível e a busca é feita,
  - **então** é exibido o aviso de que a busca está indisponível e de que o endereço
    pode ser preenchido manualmente, e o formulário não é alterado.
- 🔴 **CA-215**
  - **Dado** um endereço com o CEP "0100100", "0100-1000" ou "01001-00A",
  - **quando** o usuário termina de informar o CEP,
  - **então** a busca não é feita, nenhum aviso é exibido e o formulário não é
    alterado.

### 🟢 Verificações — Aceita

- 🟢 **CA-204**
  - **Dado** um endereço com o CEP "01001-000",
  - **quando** a busca por CEP é feita,
  - **então** logradouro "Praça da Sé", bairro "Sé", cidade "São Paulo", UF "SP" e
    código IBGE "3550308" são preenchidos no formulário.
- 🟢 **CA-205**
  - **Dado** um endereço com logradouro "Rua Antiga", bairro "Centro", cidade "Campinas",
    UF "SP" e código IBGE "3509502" já preenchidos,
  - **quando** o CEP é alterado para "01001-000" e a busca é feita,
  - **então** esses campos são substituídos pelos dados retornados.
- 🟢 **CA-206**
  - **Dado** um endereço com nome do local "Matriz", número "100" e complemento "Sala
    2",
  - **quando** a busca por CEP é feita,
  - **então** o nome do local, o número e o complemento não são alterados.
- 🟢 **CA-207**
  - **Dado** um endereço preenchido pela busca por CEP,
  - **quando** o usuário altera o logradouro e salva com os demais dados válidos,
  - **então** o endereço é guardado com o logradouro alterado pelo usuário.
- 🟢 **CA-208**
  - **Dado** um endereço preenchido pela busca por CEP,
  - **quando** o usuário sai do formulário sem salvar,
  - **então** nada é gravado.
- 🟢 **CA-209**
  - **Dado** um endereço com um CEP geral de município, para o qual o serviço retorna
    só cidade, UF e código IBGE,
  - **quando** a busca é feita,
  - **então** cidade, UF e código IBGE são preenchidos, e logradouro e bairro ficam
    vazios.
- 🟢 **CA-210**
  - **Dada** uma pessoa com o endereço A como principal,
  - **quando** um novo endereço B é informado com o CEP "01001-000" e a busca é feita,
  - **então** os campos de B são preenchidos e os dados de A não são alterados.
- 🟢 **CA-212**
  - **Dado** um endereço com o CEP "99999-999", que o serviço não encontra,
  - **quando** os demais dados são preenchidos manualmente de forma válida e o endereço
    é salvo,
  - **então** ele é aceito com o CEP "99999999".
- 🟢 **CA-214**
  - **Dado** um endereço cuja busca por CEP falhou por indisponibilidade do serviço,
  - **quando** os demais dados são preenchidos manualmente de forma válida e o endereço
    é salvo,
  - **então** ele é aceito.
- 🟢 **CA-216**
  - **Dado** um endereço com o CEP "␣01001-000␣",
  - **quando** o usuário termina de informar o CEP,
  - **então** a busca é feita com o CEP "01001000".

**Contatos**

<hr style="margin: 18px 0;">
<h3 id="rn-23" style="margin: 18px 0;">RN-23 — Contatos</h3>
<hr style="margin: 18px 0;">

*[Referência] [Decisão 2026-12-12] [Decisão 2026-12-21]*

- **Quem usa:** Vendas e Financeiro *[Decisão 2026-12-30]*.
- **Para quê:** saber com quem falar dentro da pessoa, em cada setor dela, como compras,
  financeiro ou gerência *[Referência]*.
- **Combinado:** A Pessoa possui uma lista de contatos, **opcional**: as pessoas com quem
  a empresa conversa dentro dela, como o comprador ou o financeiro. Não há contato
  principal. Cada contato pode ser alterado ou removido sem afetar a Pessoa nem os demais
  contatos.

  Dados *[Referência]*:

  - **Nome:** obrigatório, até 100 caracteres.
  - **Departamento:** opcional, até 50 caracteres.
  - **E-mail:** opcional, até 100 caracteres, com validação de formato.
  - **Telefone e celular:** opcionais.

  Decisões do projeto *[Decisão 2026-12-12]*:

  - **Normalização:** nome, departamento e e-mail recebem a normalização da RN-02, e os
    tamanhos são contados após ela. Vazio após a normalização é considerado não
    informado; no nome, o contato é recusado. O nome não tem tamanho mínimo.
  - **E-mail:** guardado como informado, após a normalização. **Não é único:** pode se
    repetir em contatos e no cadastro de pessoas.
  - **Telefone e celular:** com as regras da RN-07: guardados sem parênteses, hífen,
    pontos e espaços; telefone com no máximo 20 e celular com no máximo 15 caracteres,
    contados como na RN-07; sem validação de formato (seção 6).
  - **Contato responsável da transportadora (RN-19):** continua independente dos
    contatos.
- **Problema evitado:** o cadastro da pessoa alterado a cada troca de contato, como o
  comprador que muda de telefone ou o gerente que sai da empresa *[Referência]*.

### 🔴 Verificações — Recusada

- 🔴 **CA-223**
  - **Dada** uma pessoa,
  - **quando** é informado um contato sem o nome e com os demais dados válidos,
  - **então** o contato é recusado com a mensagem de que o nome é obrigatório.
- 🔴 **CA-225**
  - **Dada** uma pessoa,
  - **quando** é informado um contato com o nome "␣␣␣" e os demais dados válidos,
  - **então** o contato é recusado com a mensagem de que o nome é obrigatório.
- 🔴 **CA-228**
  - **Dada** uma pessoa,
  - **quando** é informado um contato com os demais dados válidos e o nome com 101
    caracteres,
  - **então** o contato é recusado.
- 🔴 **CA-232**
  - **Dada** uma pessoa,
  - **quando** é informado um contato com os demais dados válidos e o departamento com
    51 caracteres,
  - **então** o contato é recusado.
- 🔴 **CA-236**
  - **Dada** uma pessoa,
  - **quando** é informado um contato com os demais dados válidos e o e-mail com 101
    caracteres,
  - **então** o contato é recusado.
- 🔴 **CA-237**
  - **Dada** uma pessoa,
  - **quando** é informado um contato com os demais dados válidos e o e-mail "carlos@"
    (fora do formato),
  - **então** o contato é recusado com a mensagem de que o e-mail é inválido.
- 🔴 **CA-245**
  - **Dada** uma pessoa,
  - **quando** é informado um contato com os demais dados válidos e o celular com 16
    caracteres,
  - **então** o contato é recusado.
- 🔴 **CA-247**
  - **Dada** uma pessoa,
  - **quando** é informado um contato com os demais dados válidos e o telefone com 21
    caracteres,
  - **então** o contato é recusado.

### 🟢 Verificações — Aceita

- 🟢 **CA-217**
  - **Dado** um cadastro com os demais dados válidos,
  - **quando** nenhum contato é informado,
  - **então** a pessoa é cadastrada sem contatos.
- 🟢 **CA-218**
  - **Dada** uma pessoa com o contato A,
  - **quando** o contato B é cadastrado com dados válidos,
  - **então** a pessoa passa a ter os contatos A e B, sem contato principal.
- 🟢 **CA-219**
  - **Dada** uma pessoa com os contatos A e B,
  - **quando** o departamento de A é alterado,
  - **então** somente A é alterado, e B e os dados da pessoa não mudam.
- 🟢 **CA-220**
  - **Dada** uma pessoa com os contatos A e B,
  - **quando** A é removido,
  - **então** a remoção é feita, e B e os dados da pessoa são preservados.
- 🟢 **CA-221**
  - **Dada** uma pessoa com um único contato,
  - **quando** ele é removido,
  - **então** a remoção é feita e a pessoa fica sem contatos.
- 🟢 **CA-222**
  - **Dada** uma pessoa,
  - **quando** é informado um contato com o nome "Carlos Silva" e sem departamento,
    e-mail, telefone e celular,
  - **então** o contato é aceito.
- 🟢 **CA-224**
  - **Dada** uma pessoa,
  - **quando** é informado um contato com o nome "␣Carlos␣␣Silva␣",
  - **então** o contato é aceito e o nome é guardado como "Carlos Silva".
- 🟢 **CA-226**
  - **Dada** uma pessoa,
  - **quando** é informado um contato com os demais dados válidos e o nome com 1
    caractere ("A"),
  - **então** o contato é aceito.
- 🟢 **CA-227**
  - **Dada** uma pessoa,
  - **quando** é informado um contato com os demais dados válidos e o nome com 100
    caracteres,
  - **então** o contato é aceito.
- 🟢 **CA-229**
  - **Dada** uma pessoa,
  - **quando** é informado um contato com os demais dados válidos e o departamento
    "␣Compras␣",
  - **então** o contato é aceito e o departamento é guardado como "Compras".
- 🟢 **CA-230**
  - **Dada** uma pessoa,
  - **quando** é informado um contato com os demais dados válidos e o departamento
    "␣␣␣",
  - **então** o contato é aceito sem departamento.
- 🟢 **CA-231**
  - **Dada** uma pessoa,
  - **quando** é informado um contato com os demais dados válidos e o departamento com
    50 caracteres,
  - **então** o contato é aceito.
- 🟢 **CA-233**
  - **Dada** uma pessoa,
  - **quando** é informado um contato com os demais dados válidos e o e-mail
    "␣Carlos@Empresa.com␣",
  - **então** o contato é aceito e o e-mail é guardado como "Carlos@Empresa.com".
- 🟢 **CA-234**
  - **Dada** uma pessoa,
  - **quando** é informado um contato com os demais dados válidos e o e-mail
    "␣␣␣",
  - **então** o contato é aceito sem e-mail.
- 🟢 **CA-235**
  - **Dada** uma pessoa,
  - **quando** é informado um contato com os demais dados válidos e o e-mail com 100
    caracteres,
  - **então** o contato é aceito.
- 🟢 **CA-238**
  - **Dada** uma pessoa com o contato A de e-mail "financeiro@empresa.com",
  - **quando** o contato B é cadastrado na mesma pessoa com o mesmo e-mail,
  - **então** o contato B é aceito.
- 🟢 **CA-239**
  - **Dada** uma pessoa com o e-mail "financeiro@empresa.com",
  - **quando** um contato é cadastrado nessa mesma pessoa com o e-mail
    "financeiro@empresa.com",
  - **então** o contato é aceito.
- 🟢 **CA-240**
  - **Dada** a pessoa Y com um contato de e-mail "financeiro@empresa.com",
  - **quando** um contato é cadastrado na pessoa X, da mesma empresa, com o e-mail
    "financeiro@empresa.com",
  - **então** o contato é aceito.
- 🟢 **CA-241**
  - **Dada** uma pessoa,
  - **quando** é informado um contato com os demais dados válidos e o celular "(98)
    99999-1234",
  - **então** o contato é aceito e o celular é guardado como "98999991234".
- 🟢 **CA-242**
  - **Dada** uma pessoa,
  - **quando** é informado um contato com os demais dados válidos e o telefone "(98)
    3222-1234",
  - **então** o contato é aceito e o telefone é guardado como "9832221234".
- 🟢 **CA-243**
  - **Dada** uma pessoa,
  - **quando** é informado um contato com os demais dados válidos e o celular ou o
    telefone "␣␣␣",
  - **então** o contato é aceito e esse campo fica como não informado.
- 🟢 **CA-244**
  - **Dada** uma pessoa,
  - **quando** é informado um contato com os demais dados válidos e o celular com 15
    caracteres,
  - **então** o contato é aceito.
- 🟢 **CA-246**
  - **Dada** uma pessoa,
  - **quando** é informado um contato com os demais dados válidos e o telefone com 20
    caracteres,
  - **então** o contato é aceito.
- 🟢 **CA-248**
  - **Dada** uma pessoa com o papel Transportadora e o contato responsável "Roberto
    Silva",
  - **quando** um contato com o nome "Roberto Silva" é cadastrado,
  - **então** o contato responsável da transportadora não é alterado.
- 🟢 **CA-249**
  - **Dada** uma pessoa com o papel Transportadora, o contato responsável "Roberto Silva"
    e um contato com o nome "Roberto Silva",
  - **quando** esse contato é removido,
  - **então** o contato responsável da transportadora não é alterado.
- 🟢 **CA-462**
  - **Dada** uma pessoa,
  - **quando** é informado um contato com os demais dados válidos e o celular "␣(98)
    99999-1234␣" (17 caracteres informados e 15 após a normalização),
  - **então** o contato é aceito e o celular é guardado como "98999991234".
- 🟢 **CA-463**
  - **Dada** uma pessoa,
  - **quando** é informado um contato com os demais dados válidos e o telefone com 20
    caracteres após a normalização e um espaço no início e outro no fim (22
    informados),
  - **então** o contato é aceito.

### 5.5 Ciclo de vida (atividade 1.6)

**Cadastro e edição**

<hr style="margin: 18px 0;">
<h3 id="rn-24" style="margin: 18px 0;">RN-24 — Cadastro e edição</h3>
<hr style="margin: 18px 0;">

*[Referência] [Decisão 2026-12-14] [Decisão 2026-12-15] [Decisão 2026-12-29]*

- **Quem usa:** os setores atendidos, ao cadastrar e manter atualizados os dados da
  pessoa *[Decisão 2026-12-30]*.
- **Para quê:** cadastrar e alterar a pessoa num único lugar, com as mesmas regras
  *[Referência]*.
- **Combinado:** O cadastro e a edição de uma pessoa aplicam as mesmas regras (RN-01 a
  RN-23).
  - **Unicidade na edição:** o próprio registro é desconsiderado (já previsto nas RN-07,
    RN-14 e RN-18). *[Referência]*
  - **Pessoa existente da mesma empresa:** só ela pode ser alterada; pessoa de outra
    empresa ou inexistente recebe a mesma resposta, "pessoa não encontrada".
    *[Referência]* para a regra; *[Decisão 2026-12-14]* para a resposta igual.
  - **Pessoa excluída:** não pode ser alterada; precisa ser restaurada antes (RN-27).
    *[Referência] [Decisão 2026-12-14]*
  - **Alteração recusada** *[Decisão 2026-12-15]*: a alteração é avaliada pelo resultado
    de todas as mudanças enviadas na mesma operação; se qualquer uma delas for recusada,
    a alteração inteira é recusada, nenhuma mudança é gravada e a pessoa continua como
    estava. O usuário é informado dos motivos da recusa, conforme "Várias recusas".
  - **Várias recusas** *[Decisão 2026-12-29]*: quando o cadastro, a edição ou a
    restauração (RN-27) é recusado por mais de um motivo, o usuário recebe todos os
    motivos apurados na operação, inclusive os que dependem de outras pessoas, como a
    unicidade (RN-07, RN-14 e RN-18) e o vendedor responsável (RN-16). Cada campo recebe
    um único motivo, o primeiro da sua regra, e os motivos seguem a ordem dos campos
    nestes requisitos (seção 5).
  - **Tipo de pessoa:** pode ser alterado; passam a valer as regras do novo tipo; papéis,
    endereços e contatos são preservados. *[Referência]* para a troca; *[Decisão
    2026-12-14]* para as consequências. Efeitos em módulos futuros: QUESTÃO-07.
  - **Campos de significado duplo na troca de tipo:** RG ou inscrição estadual, apelido
    ou nome fantasia e data de nascimento ou de fundação mantêm os valores, assim como a
    isenção de IE e os indicadores fiscais. *[Referência]*
  - **Aviso de revisão na troca de tipo** *[Decisão 2026-12-14]*: ao alterar o tipo de
    uma pessoa já cadastrada, o formulário exibe um aviso para revisar o RG ou inscrição
    estadual, o apelido ou nome fantasia, a data de nascimento ou de fundação, a isenção
    de IE, o indicador de contribuinte e o consumidor final. O aviso não altera valores
    nem impede salvar. No cadastro de uma pessoa nova, trocar o tipo antes do primeiro
    salvamento não exibe o aviso.
- **Problema evitado:** uma pessoa de outra empresa alterada por engano *[Referência]*;
  uma alteração gravada pela metade ou com um dado que o cadastro recusaria *[Decisão
  2026-12-30]*.

### 🔴 Verificações — Recusada

- 🔴 **CA-251**
  - **Dada** uma pessoa cadastrada,
  - **quando** o nome é alterado para "Al",
  - **então** a alteração é recusada, pela mesma regra aplicada no cadastro (RN-02).
- 🔴 **CA-252**
  - **Dada** a pessoa A com o e-mail "ana@empresa.com" e a pessoa B, na mesma empresa,
  - **quando** o e-mail de B é alterado para "ana@empresa.com",
  - **então** a alteração é recusada.
- 🔴 **CA-253**
  - **Dadas** as pessoas físicas A, com o CPF "12345678909", e B, na mesma empresa,
  - **quando** o CPF de B é alterado para "123.456.789-09",
  - **então** a alteração é recusada.
- 🔴 **CA-254**
  - **Dados** o vendedor A, com o código "V01", e o vendedor B, na mesma empresa,
  - **quando** o código de B é alterado para "V01",
  - **então** a alteração é recusada.
- 🔴 **CA-255**
  - **Dada** uma pessoa da empresa A,
  - **quando** um usuário da empresa B pede a alteração dessa pessoa,
  - **então** a alteração é recusada com a mensagem de que a pessoa não foi encontrada.
- 🔴 **CA-256**
  - **Dada** uma empresa,
  - **quando** é pedida a alteração de uma pessoa que não existe,
  - **então** a alteração é recusada com a mensagem de que a pessoa não foi encontrada.
- 🔴 **CA-257**
  - **Dada** uma pessoa excluída,
  - **quando** a sua alteração é pedida,
  - **então** a alteração é recusada com a mensagem de que a pessoa precisa ser restaurada
    antes.
- 🔴 **CA-259**
  - **Dada** uma pessoa física,
  - **quando** o tipo é alterado para pessoa jurídica com o documento
    "12..345.678/0001-90" (19 caracteres e 14 dígitos),
  - **então** a alteração é recusada com a mensagem de que o CNPJ tem no máximo 18
    caracteres.
- 🔴 **CA-261**
  - **Dada** uma pessoa física com o CPF "123.456.789-09",
  - **quando** o tipo é alterado para pessoa jurídica mantendo esse documento,
  - **então** a alteração é recusada com a mensagem de que o CNPJ deve ter 14 dígitos.
- 🔴 **CA-263**
  - **Dada** uma pessoa jurídica com o CNPJ "12.345.678/0001-90",
  - **quando** o tipo é alterado para pessoa física mantendo esse documento,
  - **então** a alteração é recusada com a mensagem de que o CPF deve ter 11 dígitos,
    porque a quantidade de dígitos é verificada antes do tamanho.
- 🔴 **CA-504**
  - **Dado** um cadastro,
  - **quando** o nome é "Al" e o e-mail é "ana.empresa.com", com os demais dados válidos,
  - **então** o cadastro é recusado com os dois motivos, primeiro o do nome e depois o do
    e-mail, e nada é gravado.
- 🔴 **CA-505**
  - **Dado** um cadastro com os demais dados válidos,
  - **quando** o e-mail é "ana␣silva@empresa", sem ponto no domínio e com um espaço,
  - **então** o cadastro é recusado com um único motivo para o e-mail.
- 🔴 **CA-506**
  - **Dadas** a pessoa A, com o e-mail "ana@empresa.com", e o cadastro de uma pessoa nova
    na mesma empresa,
  - **quando** o cadastro traz o nome "Al" e o e-mail "ana@empresa.com", com os demais
    dados válidos,
  - **então** o cadastro é recusado com os dois motivos, primeiro o do nome e depois o de
    que o e-mail já pertence a outra pessoa, e nada é gravado.
- 🔴 **CA-507**
  - **Dada** uma pessoa cadastrada,
  - **quando** a alteração traz o nome "Al" e um celular com 16 caracteres, com os demais
    dados válidos,
  - **então** a alteração é recusada com os dois motivos, primeiro o do nome e depois o do
    celular, e a pessoa continua como estava.
- 🔴 **CA-508**
  - **Dada** a pessoa física A excluída, com o e-mail "ana@empresa.com" e o CPF
    "12345678909", e a pessoa física B, cadastrada depois na mesma empresa com o mesmo
    e-mail e o mesmo CPF,
  - **quando** a restauração de A é pedida,
  - **então** ela é recusada com os dois motivos, primeiro o de que o e-mail já pertence a
    outra pessoa e depois o de que o documento já pertence a outra pessoa, e A continua
    excluída.

### 🟢 Verificações — Aceita

- 🟢 **CA-250**
  - **Dada** uma pessoa cadastrada,
  - **quando** o nome é alterado para "Maria Souza" com os demais dados válidos,
  - **então** a alteração é aceita e o nome passa a ser "Maria Souza".
- 🟢 **CA-258**
  - **Dada** uma pessoa física,
  - **quando** o tipo é alterado para pessoa jurídica com o documento "12.345.678/0001-90"
    e os demais dados válidos,
  - **então** a alteração é aceita e a pessoa passa a ser jurídica.
- 🟢 **CA-260**
  - **Dada** uma pessoa física com o papel Cliente, um endereço e um contato,
  - **quando** o tipo é alterado para pessoa jurídica com os demais dados válidos,
  - **então** o papel, o endereço e o contato são preservados.
- 🟢 **CA-262**
  - **Dada** uma pessoa jurídica,
  - **quando** o tipo é alterado para pessoa física com o documento "529.982.247-25" e os
    demais dados válidos,
  - **então** a alteração é aceita e a pessoa passa a ser física.
- 🟢 **CA-264**
  - **Dada** uma pessoa jurídica com o papel Fornecedor, um endereço e um contato,
  - **quando** o tipo é alterado para pessoa física com os demais dados válidos,
  - **então** o papel, o endereço e o contato são preservados.
- 🟢 **CA-271**
  - **Dada** uma pessoa física sem documento,
  - **quando** o tipo é alterado para pessoa jurídica com os demais dados válidos,
  - **então** a alteração é aceita e a pessoa continua sem documento.
- 🟢 **CA-272**
  - **Dada** uma pessoa jurídica sem documento,
  - **quando** o tipo é alterado para pessoa física com os demais dados válidos,
  - **então** a alteração é aceita e a pessoa continua sem documento.
- 🟢 **CA-273**
  - **Dada** uma pessoa física com o RG "12.345.678-9", o apelido "Zé", a data de
    nascimento 10/05/1980, o indicador "não contribuinte" e o consumidor final "sim",
  - **quando** o tipo é alterado para pessoa jurídica com o documento "12.345.678/0001-90"
    e a pessoa é salva sem alterar esses campos, após o aviso de revisão,
  - **então** a alteração é aceita, e os valores são mantidos e passam a ser tratados como
    inscrição estadual, nome fantasia e data de fundação.
- 🟢 **CA-274**
  - **Dada** uma pessoa jurídica com a isenção de IE marcada ("ISENTO"), o nome fantasia
    "Mercadinho do Zé", a data de fundação 01/02/2010, o indicador "contribuinte de ICMS"
    e o consumidor final "não",
  - **quando** o tipo é alterado para pessoa física com o documento "529.982.247-25" e a
    pessoa é salva sem alterar esses campos, após o aviso de revisão,
  - **então** a alteração é aceita, os valores são mantidos, a isenção continua marcada e
    os campos passam a ser tratados como RG, apelido e data de nascimento.
- 🟢 **CA-275**
  - **Dada** uma pessoa física já cadastrada,
  - **quando** o tipo é alterado para pessoa jurídica no formulário,
  - **então** é exibido um aviso para revisar o RG ou inscrição estadual, o apelido ou
    nome fantasia, a data de nascimento ou de fundação, a isenção de IE, o indicador de
    contribuinte e o consumidor final.
- 🟢 **CA-276**
  - **Dada** uma pessoa jurídica já cadastrada,
  - **quando** o tipo é alterado para pessoa física no formulário,
  - **então** é exibido o mesmo aviso de revisão.
- 🟢 **CA-277**
  - **Dado** o cadastro de uma pessoa nova ainda não salva,
  - **quando** o tipo é trocado no formulário,
  - **então** nenhum aviso de revisão é exibido.

**Situação da Pessoa**

<hr style="margin: 18px 0;">
<h3 id="rn-25" style="margin: 18px 0;">RN-25 — Situação da Pessoa</h3>
<hr style="margin: 18px 0;">

*[Referência] [Decisão 2026-12-14] [Decisão 2026-12-15]*

- **Quem usa:** os setores atendidos, nos módulos que aplicarem os efeitos do bloqueio
  (QUESTÃO-08) *[Decisão 2026-12-30]*.
- **Para quê:** marcar a pessoa que não deve ser usada nas operações sem excluí-la
  *[Referência]*.
- **Combinado:** Toda Pessoa tem uma situação, **obrigatória**: **ativa** ou **bloqueada**
  (equivale a inativa). Padrão: ativa. *[Referência]*
  - A situação pode ser escolhida no cadastro e alterada na edição, nos dois sentidos.
    *[Referência]*
  - **Bloqueada não é excluída:** a pessoa bloqueada continua cadastrada, pode ser
    alterada e mantém papéis, endereços e contatos. O bloqueio, por si só, não libera os
    seus valores únicos: o e-mail, o documento e o código de vendedor continuam
    reservados, porque a comparação de unicidade só desconsidera pessoas excluídas (RN-07,
    RN-14 e RN-18). O código de vendedor também é liberado pela retirada do papel Vendedor
    (RN-18), esteja a pessoa ativa ou bloqueada. *[Referência] [Decisão 2026-12-14]*
  - **Efeitos do bloqueio:** neste módulo, a situação é só registrada e consultada; os
    efeitos nas operações ficam para os módulos correspondentes (QUESTÃO-08).
    *[Decisão 2026-12-14]*
  - **Situação dos papéis** *[Decisão 2026-12-15]*: a situação da Pessoa e a situação do
    vendedor (RN-18) são independentes: bloquear ou desbloquear a pessoa não altera a
    marcação "vendedor ativo", e alterar essa marcação não altera a situação da pessoa. Os
    demais papéis não têm situação própria (RN-15).
  - Glossário: "bloqueada" equivale a "inativa" (termo usado na referência como
    sinônimo).
- **Problema evitado:** excluir uma pessoa só para impedir o seu uso, tirando-a das
  consultas e liberando os seus valores únicos *[Decisão 2026-12-30]*.

### 🔴 Verificações — Recusada

- 🔴 **CA-284**
  - **Dado** um cadastro,
  - **quando** a situação informada não é ativa nem bloqueada,
  - **então** o cadastro é recusado com a mensagem de que a situação é inválida.
- 🔴 **CA-287**
  - **Dada** uma pessoa bloqueada com o e-mail "ana@empresa.com" na empresa A,
  - **quando** outra pessoa é cadastrada na empresa A com o mesmo e-mail,
  - **então** o cadastro é recusado.
- 🔴 **CA-288**
  - **Dada** uma pessoa física bloqueada com o CPF "12345678909" na empresa A,
  - **quando** outra pessoa física é cadastrada na empresa A com o mesmo CPF,
  - **então** o cadastro é recusado.
- 🔴 **CA-289**
  - **Dada** uma pessoa bloqueada com o papel Vendedor e o código "V01" na empresa A,
  - **quando** outro vendedor da empresa A recebe o código "V01",
  - **então** o cadastro é recusado.
- 🔴 **CA-290**
  - **Dada** uma pessoa ativa,
  - **quando** a situação é alterada para um valor que não é ativa nem bloqueada,
  - **então** a alteração é recusada com a mensagem de que a situação é inválida,
    e a pessoa continua ativa.

### 🟢 Verificações — Aceita

- 🟢 **CA-280**
  - **Dado** um novo cadastro com os demais dados válidos,
  - **quando** a situação não é informada,
  - **então** a pessoa é cadastrada como ativa.
- 🟢 **CA-281**
  - **Dado** um novo cadastro com os demais dados válidos,
  - **quando** a situação informada é bloqueada,
  - **então** a pessoa é cadastrada como bloqueada.
- 🟢 **CA-282**
  - **Dada** uma pessoa ativa,
  - **quando** a situação é alterada para bloqueada,
  - **então** a alteração é aceita e a pessoa fica bloqueada.
- 🟢 **CA-283**
  - **Dada** uma pessoa bloqueada,
  - **quando** a situação é alterada para ativa,
  - **então** a alteração é aceita e a pessoa fica ativa.
- 🟢 **CA-285**
  - **Dada** uma pessoa bloqueada,
  - **quando** o telefone é alterado com os demais dados válidos,
  - **então** a alteração é aceita e a pessoa continua bloqueada.
- 🟢 **CA-286**
  - **Dada** uma pessoa com o papel Cliente, um endereço e um contato,
  - **quando** ela é bloqueada,
  - **então** o papel, o endereço e o contato são preservados.
- 🟢 **CA-332**
  - **Dada** uma pessoa ativa com o papel Vendedor ativo,
  - **quando** a pessoa é bloqueada,
  - **então** a alteração é aceita, a pessoa fica bloqueada e o vendedor continua
    ativo.
- 🟢 **CA-333**
  - **Dada** uma pessoa bloqueada com o papel Vendedor inativo,
  - **quando** a pessoa é desbloqueada,
  - **então** a alteração é aceita, a pessoa fica ativa e o vendedor continua inativo.
- 🟢 **CA-334**
  - **Dada** uma pessoa bloqueada com o papel Vendedor inativo,
  - **quando** o vendedor é alterado para ativo,
  - **então** a alteração é aceita, o vendedor fica ativo e a pessoa continua
    bloqueada.
- 🟢 **CA-335**
  - **Dada** uma pessoa ativa com o papel Vendedor ativo,
  - **quando** o vendedor é alterado para inativo,
  - **então** a alteração é aceita, o vendedor fica inativo e a pessoa continua ativa.
- 🟢 **CA-373**
  - **Dada** uma pessoa bloqueada cujo papel Vendedor foi retirado quando tinha o código
    "V01" na empresa A,
  - **quando** outro vendedor da empresa A recebe "V01",
  - **então** é aceito.

**Exclusão, restauração e exclusão definitiva**

<hr style="margin: 18px 0;">
<h3 id="rn-26" style="margin: 18px 0;">RN-26 — Exclusão da Pessoa</h3>
<hr style="margin: 18px 0;">

*[Referência] [Decisão 2026-12-14] [Decisão 2026-12-15]*

- **Quem usa:** Vendas e Financeiro, cujas vendas e contas continuam ligadas à pessoa
  excluída *[Referência]*.
- **Para quê:** tirar a pessoa das operações sem apagar os seus dados *[Referência]*.
- **Combinado:** A exclusão da Pessoa é **lógica**: a pessoa é marcada como excluída e sai
  das operações, mas todos os seus dados continuam guardados e ela pode ser restaurada
  (RN-27). *[Referência]*
  - **Alcance:** a exclusão é da Pessoa inteira; a retirada de um papel segue a RN-29.
    *[Decisão 2026-12-14]*
  - **Confirmação:** a exclusão só é feita após a confirmação do usuário. *[Referência]*
  - **Dados preservados:** a situação (RN-25), os papéis, os endereços e os contatos são
    mantidos. *[Referência]*
  - **Valores únicos:** o e-mail, o documento e o código de vendedor da pessoa excluída
    deixam de entrar na comparação de unicidade (RN-07, RN-14 e RN-18). *[Referência]
    [Decisão 2026-12-14]*
  - **Pessoa excluída:** não pode ser alterada (RN-24) nem excluída de novo.
    *[Referência] [Decisão 2026-12-14]*
  - **Pessoa vendedora com clientes vinculados:** a exclusão é recusada enquanto houver
    cliente vinculado em atividade (RN-16). *[Decisão 2026-12-15]*
  - **Pessoa de outra empresa ou inexistente:** a exclusão é recusada com a mensagem de
    que a pessoa não foi encontrada. *[Referência] [Decisão 2026-12-14]*
  - **Pessoa com operações registradas:** QUESTÃO-09.
- **Problema evitado:** as vendas e as contas de uma pessoa sem o cadastro dela, ou a
  pessoa impossível de excluir porque já tem operações *[Referência]*.

### 🔴 Verificações — Recusada

- 🔴 **CA-292**
  - **Dada** uma pessoa ativa,
  - **quando** a exclusão é pedida e não confirmada,
  - **então** a pessoa não é excluída.
- 🔴 **CA-295**
  - **Dada** uma pessoa da empresa B,
  - **quando** um usuário da empresa A pede a exclusão dessa pessoa,
  - **então** a exclusão é recusada com a mensagem de que a pessoa não foi encontrada.
- 🔴 **CA-296**
  - **Dada** uma empresa,
  - **quando** é pedida a exclusão de uma pessoa que não existe,
  - **então** a exclusão é recusada com a mensagem de que a pessoa não foi encontrada.
- 🔴 **CA-297**
  - **Dada** uma pessoa excluída,
  - **quando** a exclusão é pedida novamente,
  - **então** ela é recusada com a mensagem de que a pessoa já está excluída.
- 🔴 **CA-353**
  - **Dados** o vendedor B e o cliente A, da mesma empresa, com B como vendedor
    responsável de A, sendo A uma pessoa não excluída, com o papel Cliente exercido,
  - **quando** a exclusão da pessoa B é pedida e confirmada,
  - **então** a exclusão é recusada com a mensagem de que o vendedor possui clientes
    vinculados, B continua não excluída e A continua com o vendedor responsável B.

### 🟢 Verificações — Aceita

- 🟢 **CA-291**
  - **Dada** uma pessoa ativa,
  - **quando** a exclusão é pedida e confirmada,
  - **então** a pessoa passa a ser excluída, com todos os seus dados preservados.
- 🟢 **CA-293**
  - **Dada** uma pessoa com o papel Cliente, um endereço e um contato,
  - **quando** ela é excluída,
  - **então** o papel, o endereço e o contato são preservados com ela.
- 🟢 **CA-294**
  - **Dada** uma pessoa bloqueada,
  - **quando** ela é excluída,
  - **então** a exclusão é feita e a situação bloqueada é preservada.
- 🟢 **CA-354**
  - **Dados** o vendedor B e o cliente A, da mesma empresa, cujo vendedor responsável B
    foi substituído pelo vendedor C (pessoa da mesma empresa, ativa e não excluída, com
    o papel Vendedor exercido e a situação ativo) ou removido, sem outro cliente
    vinculado em atividade a B,
  - **quando** a exclusão da pessoa B é pedida e confirmada,
  - **então** a exclusão é aceita e B passa a ser excluída.
- 🟢 **CA-357**
  - **Dada** a pessoa B, com os papéis Cliente e Vendedor, que é o seu próprio vendedor
    responsável, sem outro cliente vinculado em atividade,
  - **quando** a exclusão de B é pedida e confirmada,
  - **então** a exclusão é aceita e B passa a ser excluída, com os seus dados
    preservados, inclusive o vínculo consigo mesma.
- 🟢 **CA-361**
  - **Dados** o vendedor B e a pessoa A, da mesma empresa, que tem B como vendedor
    responsável e está excluída ou com o papel Cliente retirado, sem outro cliente
    vinculado em atividade a B,
  - **quando** a exclusão da pessoa B é pedida e confirmada,
  - **então** a exclusão é aceita, B passa a ser excluída e os dados guardados de A
    continuam com o vendedor responsável B.

<hr style="margin: 18px 0;">
<h3 id="rn-27" style="margin: 18px 0;">RN-27 — Restauração</h3>
<hr style="margin: 18px 0;">

*[Referência] [Decisão 2026-12-14] [Decisão 2026-12-15] [Decisão 2026-12-29]*

- **Quem usa:** Vendas e Financeiro, quando a pessoa excluída volta a ter operações
  *[Decisão 2026-12-30]*.
- **Para quê:** desfazer a exclusão e trazer a pessoa de volta como estava
  *[Referência]*.
- **Combinado:** Só uma pessoa excluída pode ser restaurada. Ao ser restaurada, ela deixa
  de estar excluída e volta exatamente como estava, salvo o vendedor responsável descrito
  abaixo: com a mesma situação (RN-25), os papéis, os endereços e os contatos.
  *[Referência]*
  - **Conflito de unicidade:** se, enquanto a pessoa estava excluída, outra pessoa da
    mesma empresa passou a usar o mesmo e-mail, documento ou código de vendedor, a
    restauração é recusada com a indicação de cada valor em conflito (RN-24, "Várias
    recusas"), e a pessoa continua excluída. A restauração é aceita depois que o
    conflito é resolvido, com a alteração do valor da outra pessoa, com a exclusão dela
    ou, no caso do código de vendedor, com a retirada do papel Vendedor dela (RN-29).
    *[Decisão 2026-12-14] [Decisão 2026-12-15] [Decisão 2026-12-29]*
  - **Comparação:** os valores são comparados com as regras de cada campo: o e-mail e o
    código de vendedor sem diferença entre maiúsculas e minúsculas (RN-07 e RN-18), e o
    documento sem a máscara (RN-14). *[Decisão 2026-12-15]*
  - **Papel Vendedor já retirado:** o código de um papel Vendedor que já estava retirado
    quando a pessoa foi excluída não entra na verificação de conflito; na restauração, o
    papel continua retirado, e a reinclusão segue a RN-18 e a RN-29. *[Decisão
    2026-12-15]*
  - **Vendedor responsável do cliente restaurado** *[Decisão 2026-12-15]*: vale quando o
    papel Cliente da pessoa restaurada é exercido. O vendedor responsável é avaliado pelo
    seu estado no momento da restauração: se ele estiver com o papel Vendedor retirado ou
    excluído, o vínculo é desfeito, e o usuário é informado de que o cliente ficou sem
    vendedor responsável; se exercer o papel Vendedor e não estiver excluído, o vínculo é
    preservado, mesmo que o vendedor esteja inativo ou a pessoa vendedora bloqueada
    (RN-16). Quando a pessoa restaurada é o seu próprio vendedor responsável, o vínculo
    volta com ela. Se o papel Cliente já estava retirado quando a pessoa foi excluída, ele
    continua retirado, o vendedor guardado não é avaliado na restauração e só é
    verificado na reinclusão do papel (RN-16).
  - **Operação única** *[Decisão 2026-12-15]*: a restauração da pessoa e o desfazimento
    do vínculo com o vendedor responsável, quando houver, são uma única operação: ou tudo
    é gravado, ou nada é gravado, e a pessoa continua excluída, com os seus dados
    guardados como estavam.
  - **Pessoa de outra empresa ou inexistente:** a restauração é recusada com a mensagem
    de que a pessoa não foi encontrada. *[Referência] [Decisão 2026-12-14]*
- **Problema evitado:** a pessoa excluída cadastrada de novo, sem os seus dados, ou
  restaurada com um e-mail, documento ou código de vendedor que já é de outra pessoa
  *[Decisão 2026-12-30]*.

*Premissa dos CA-304 a CA-306: não há outro conflito de unicidade que impeça a
restauração.*

### 🔴 Verificações — Recusada

- 🔴 **CA-300**
  - **Dada** uma pessoa que não está excluída,
  - **quando** a restauração é pedida,
  - **então** ela é recusada com a mensagem de que a pessoa não está excluída.
- 🔴 **CA-301**
  - **Dada** a pessoa A excluída com o e-mail "ana@empresa.com" e a pessoa B, cadastrada
    depois na mesma empresa com o mesmo e-mail,
  - **quando** a restauração de A é pedida,
  - **então** ela é recusada com a mensagem de que o e-mail já pertence a outra pessoa, e
    A continua excluída.
- 🔴 **CA-302**
  - **Dada** a pessoa física A excluída com o CPF "12345678909" e a pessoa física B,
    cadastrada depois na mesma empresa com o mesmo CPF,
  - **quando** a restauração de A é pedida,
  - **então** ela é recusada com a mensagem de que o documento já pertence a outra pessoa,
    e A continua excluída.
- 🔴 **CA-303**
  - **Dada** a pessoa A excluída, com o papel Vendedor e o código "V01", e o vendedor B,
    cadastrado depois na mesma empresa com o código "V01",
  - **quando** a restauração de A é pedida,
  - **então** ela é recusada com a mensagem de que o código de vendedor já pertence a
    outro vendedor, e A continua excluída.
- 🔴 **CA-307**
  - **Dada** uma pessoa excluída da empresa B,
  - **quando** um usuário da empresa A pede a restauração dessa pessoa,
  - **então** a restauração é recusada com a mensagem de que a pessoa não foi encontrada.
- 🔴 **CA-308**
  - **Dada** uma empresa,
  - **quando** é pedida a restauração de uma pessoa que não existe,
  - **então** a restauração é recusada com a mensagem de que a pessoa não foi encontrada.
- 🔴 **CA-326**
  - **Dada** a pessoa A excluída, com o papel Vendedor e o código "V01", e o vendedor B,
    cadastrado depois na mesma empresa com o código "v01",
  - **quando** a restauração de A é pedida,
  - **então** ela é recusada com a mensagem de que o código de vendedor já pertence a
    outro vendedor, e A continua excluída.
- 🔴 **CA-327**
  - **Dada** a pessoa A excluída com o e-mail "ana@empresa.com" e a pessoa B, cadastrada
    depois na mesma empresa com o e-mail "Ana@Empresa.com",
  - **quando** a restauração de A é pedida,
  - **então** ela é recusada com a mensagem de que o e-mail já pertence a outra pessoa, e
    A continua excluída.
- 🔴 **CA-371**
  - **Dada** a pessoa A excluída, com o papel Cliente exercido e o vendedor responsável B,
    que, no momento da restauração, está com o papel Vendedor retirado ou excluída, sem
    outro impedimento à restauração,
  - **quando** a restauração de A é pedida e o desfazimento do vínculo com B falha,
  - **então** nada é gravado, A continua excluída, os dados guardados de A continuam com o
    vendedor responsável B e o usuário é informado de que a restauração não foi feita.

### 🟢 Verificações — Aceita

- 🟢 **CA-298**
  - **Dada** uma pessoa excluída, com a situação ativa, o papel Cliente, um endereço e um
    contato,
  - **quando** ela é restaurada,
  - **então** deixa de estar excluída e volta com a situação ativa, o papel, o endereço e
    o contato.
- 🟢 **CA-299**
  - **Dada** uma pessoa excluída com a situação bloqueada,
  - **quando** ela é restaurada,
  - **então** deixa de estar excluída e continua bloqueada.
- 🟢 **CA-304**
  - **Dada** a pessoa A excluída com o e-mail "ana@empresa.com" e a pessoa B, cadastrada
    depois na mesma empresa com o mesmo e-mail e que depois teve o e-mail alterado para
    "bia@empresa.com" ou foi excluída,
  - **quando** a restauração de A é pedida,
  - **então** a restauração é aceita e A volta com o e-mail "ana@empresa.com".
- 🟢 **CA-305**
  - **Dada** a pessoa física A excluída com o CPF "12345678909" e a pessoa física B,
    cadastrada depois na mesma empresa com o mesmo CPF e que depois teve o CPF alterado
    para "529.982.247-25" ou removido, ou foi excluída,
  - **quando** a restauração de A é pedida,
  - **então** a restauração é aceita e A volta com o CPF "12345678909".
- 🟢 **CA-306**
  - **Dada** a pessoa A excluída, com o papel Vendedor e o código "V01", e a pessoa B, com
    o papel Vendedor, cadastrada depois na mesma empresa com o código "V01" e que depois
    teve o código alterado para "V02" ou removido, ou foi excluída,
  - **quando** a restauração de A é pedida,
  - **então** a restauração é aceita e A volta com o papel Vendedor e o código "V01".
- 🟢 **CA-324**
  - **Dada** a pessoa A excluída, com o papel Vendedor e o código "V01", e a pessoa B,
    cadastrada depois na mesma empresa com o papel Vendedor e o código "V01" e que depois
    teve o papel Vendedor retirado, sem outro conflito de unicidade,
  - **quando** a restauração de A é pedida,
  - **então** a restauração é aceita e A volta com o papel Vendedor e o código "V01".
- 🟢 **CA-325**
  - **Dada** a pessoa A, cujo papel Vendedor foi retirado quando tinha o código "V01" e
    que depois foi excluída, e o vendedor B, que recebeu o código "V01" depois da
    retirada, na mesma empresa, sem outro conflito de unicidade,
  - **quando** a restauração de A é pedida,
  - **então** a restauração é aceita e A volta com o papel Vendedor ainda retirado e o
    código "V01" guardado.
- 🟢 **CA-362**
  - **Dada** a pessoa A excluída, com o papel Cliente exercido e o vendedor responsável B,
    que, no momento da restauração, está com o papel Vendedor retirado ou excluída, sem
    outro impedimento à restauração,
  - **quando** a restauração de A é pedida,
  - **então** a restauração é aceita, A volta com o papel Cliente sem vendedor responsável
    e o usuário é informado de que o cliente ficou sem vendedor responsável.
- 🟢 **CA-363**
  - **Dada** a pessoa A excluída, com o papel Cliente exercido e o vendedor responsável B,
    que, no momento da restauração, exerce o papel Vendedor, não está excluída e está
    inativo ou com a pessoa bloqueada, sem outro impedimento à restauração,
  - **quando** a restauração de A é pedida,
  - **então** a restauração é aceita e A volta com o papel Cliente e o vendedor
    responsável B.
- 🟢 **CA-364**
  - **Dada** a pessoa B excluída, com os papéis Cliente e Vendedor, que é o seu próprio
    vendedor responsável, sem outro impedimento à restauração,
  - **quando** a restauração de B é pedida,
  - **então** a restauração é aceita e B volta como o seu próprio vendedor responsável.
- 🟢 **CA-366**
  - **Dada** a pessoa A excluída, com o papel Cliente exercido e o vendedor responsável B,
    que, enquanto A estava excluída, teve o papel Vendedor retirado e depois reincluído,
    ou foi excluída e depois restaurada, e que, no momento da restauração de A, exerce o
    papel Vendedor com a situação ativo e não está excluída, sem outro impedimento à
    restauração,
  - **quando** a restauração de A é pedida,
  - **então** a restauração é aceita, A volta com o papel Cliente e o vendedor responsável
    B, e o usuário não recebe aviso sobre o vendedor responsável.
- 🟢 **CA-367**
  - **Dada** a pessoa A, cujo papel Cliente foi retirado quando tinha o vendedor
    responsável B e que depois foi excluída, e a pessoa B, que teve o papel Vendedor
    retirado ou foi excluída enquanto A estava excluída, sem outro impedimento à
    restauração,
  - **quando** a restauração de A é pedida,
  - **então** a restauração é aceita, o papel Cliente de A continua retirado, os dados
    guardados continuam com o vendedor responsável B e o usuário não recebe aviso sobre o
    vendedor responsável.

<hr style="margin: 18px 0;">
<h3 id="rn-28" style="margin: 18px 0;">RN-28 — Exclusão definitiva</h3>
<hr style="margin: 18px 0;">

*[Referência] [Decisão 2026-12-14] [Decisão 2026-12-15]*

- **Quem usa:** os setores atendidos, ao remover de vez uma pessoa excluída *[Decisão
  2026-12-30]*.
- **Para quê:** remover de vez uma pessoa que não precisa mais ser guardada
  *[Referência]*, como a eliminação pedida pelo titular (RNF-02) *[Decisão 2026-12-30]*.
- **Combinado:** Só uma pessoa excluída pode ser excluída definitivamente, e só após a
  confirmação do usuário, com o aviso de que a ação não pode ser desfeita e, quando houver
  clientes com vínculo guardado com ela, de que esses vínculos também serão removidos.
  *[Referência] [Decisão 2026-12-15]*
  - **Efeito:** a pessoa e os seus papéis, endereços e contatos são removidos
    permanentemente e não podem ser restaurados. *[Referência]* para a remoção da pessoa;
    *[Decisão 2026-12-14]* para a remoção dos dados ligados a ela.
  - **Vínculos guardados com a pessoa vendedora** *[Decisão 2026-12-15]*: na exclusão
    definitiva, os clientes excluídos ou com o papel Cliente retirado que a tenham como
    vendedor responsável ficam, nos seus dados guardados, sem vendedor responsável. Isso
    vale também quando o papel Vendedor da pessoa excluída já estava retirado (RN-29).
  - **Operação única** *[Decisão 2026-12-15]*: a remoção da pessoa, dos dados ligados a
    ela e dos vínculos guardados é uma única operação: ou tudo é removido, ou nada é
    removido, e a pessoa continua excluída.
  - **Pessoa de outra empresa ou inexistente:** a exclusão definitiva é recusada com a
    mensagem de que a pessoa não foi encontrada. *[Referência] [Decisão 2026-12-14]*
  - **Pessoa com operações registradas:** QUESTÃO-09.
- **Problema evitado:** a remoção de uma pessoa ainda em uso, sem passar antes pela
  exclusão, ou que deixa dados soltos ligados a ela *[Decisão 2026-12-30]*.

### 🔴 Verificações — Recusada

- 🔴 **CA-310**
  - **Dada** uma pessoa excluída,
  - **quando** a exclusão definitiva é pedida e não confirmada,
  - **então** a pessoa continua excluída.
- 🔴 **CA-311**
  - **Dada** uma pessoa ativa ou bloqueada,
  - **quando** a exclusão definitiva é pedida,
  - **então** ela é recusada com a mensagem de que a pessoa precisa ser excluída antes.
- 🔴 **CA-312**
  - **Dada** uma pessoa excluída da empresa B,
  - **quando** um usuário da empresa A pede a exclusão definitiva dessa pessoa,
  - **então** a exclusão definitiva é recusada com a mensagem de que a pessoa não foi
    encontrada.
- 🔴 **CA-313**
  - **Dada** uma empresa,
  - **quando** é pedida a exclusão definitiva de uma pessoa que não existe,
  - **então** a exclusão definitiva é recusada com a mensagem de que a pessoa não foi
    encontrada.
- 🔴 **CA-370**
  - **Dadas** a pessoa B excluída, com o papel Vendedor, e a pessoa A, que tem B como
    vendedor responsável e está excluída ou com o papel Cliente retirado,
  - **quando** a exclusão definitiva de B é confirmada e a remoção de qualquer parte
    da operação falha,
  - **então** nada é removido, B continua excluída, com os seus dados, e os dados
    guardados de A continuam com o vendedor responsável B.

### 🟢 Verificações — Aceita

- 🟢 **CA-309**
  - **Dada** uma pessoa excluída com o papel Cliente, um endereço e um contato,
  - **quando** a exclusão definitiva é pedida e confirmada após o aviso de que a ação
    não pode ser desfeita,
  - **então** a pessoa, o papel, o endereço e o contato são removidos permanentemente e
    não podem ser restaurados.
- 🟢 **CA-365**
  - **Dadas** a pessoa B excluída, com o papel Vendedor, e a pessoa A, da mesma empresa,
    que tem B como vendedor responsável e está excluída ou com o papel Cliente
    retirado,
  - **quando** a exclusão definitiva de B é pedida e confirmada após o aviso de que a
    ação não pode ser desfeita e de que os vínculos guardados com clientes também
    serão removidos,
  - **então** B é removida permanentemente e os dados guardados de A ficam sem vendedor
    responsável.
- 🟢 **CA-368**
  - **Dadas** a pessoa B excluída, com o papel Vendedor, e a pessoa A, que tem B como
    vendedor responsável e está excluída ou com o papel Cliente retirado,
  - **quando** a exclusão definitiva de B é pedida,
  - **então** o aviso de confirmação informa que a ação não pode ser desfeita e que
    os vínculos guardados com clientes também serão removidos.
- 🟢 **CA-369**
  - **Dada** a pessoa B excluída, com o papel Vendedor, sem nenhum cliente com vínculo
    guardado com ela,
  - **quando** a exclusão definitiva de B é pedida,
  - **então** o aviso de confirmação informa que a ação não pode ser desfeita, sem
    mencionar vínculos com clientes.
- 🟢 **CA-372**
  - **Dadas** a pessoa B excluída, cujo papel Vendedor já estava retirado quando ela foi
    excluída, e a pessoa A, da mesma empresa, que tem B como vendedor responsável e
    está excluída ou com o papel Cliente retirado,
  - **quando** a exclusão definitiva de B é pedida e confirmada após o aviso de que a
    ação não pode ser desfeita e de que os vínculos guardados com clientes também
    serão removidos,
  - **então** B é removida permanentemente e os dados guardados de A ficam sem vendedor
    responsável.

**Retirada e reinclusão de papel**

<hr style="margin: 18px 0;">
<h3 id="rn-29" style="margin: 18px 0;">RN-29 — Retirada e reinclusão de papel</h3>
<hr style="margin: 18px 0;">

*[Referência] [Decisão 2026-12-14] [Decisão 2026-12-15]*

- **Quem usa:** os setores de cada papel (RN-16 a RN-20) *[Decisão 2026-12-30]*.
- **Para quê:** encerrar um relacionamento, como o de cliente ou de fornecedor, sem
  excluir a pessoa *[Referência]*.
- **Combinado:** Retirar um papel encerra o relacionamento correspondente sem excluir a
  pessoa. A retirada é **lógica**: a pessoa deixa de exercer o papel, mas os dados do papel
  ficam guardados. *[Referência]*
  - **Papel retirado não é papel exercido:** um papel retirado não é considerado um papel
    atualmente exercido pela pessoa; por exemplo, a pessoa cujo papel Cliente foi
    retirado deixa de ser cliente, embora os dados do papel continuem guardados. Nas
    consultas e listagens, ver o RF-07 e o RF-10. *[Decisão 2026-12-14]*
  - **A pessoa continua cadastrada**, com os seus dados, os demais papéis, os endereços e
    os contatos, mesmo que fique sem nenhum papel (RN-15). *[Referência] [Decisão
    2026-12-14]*
  - **Reinclusão:** incluir de novo um papel retirado recupera os dados guardados, que
    podem ser alterados na mesma operação; valem as regras do papel. *[Referência]
    [Decisão 2026-12-14]*
  - **Reinclusão recusada:** se a reinclusão for recusada, por exemplo por um dado
    inválido, o papel continua retirado e os dados guardados são preservados, sem as
    alterações enviadas. *[Decisão 2026-12-14]*
  - **Condições:** neste módulo, a retirada não depende de outras condições, salvo a do
    papel Vendedor com clientes vinculados (RN-16); as condições ligadas a operações de
    outros módulos ficam na QUESTÃO-10. *[Decisão 2026-12-14] [Decisão 2026-12-15]*
- **Problema evitado:** os dados do papel perdidos na retirada e digitados de novo quando
  o relacionamento volta *[Referência]*.

### 🔴 Verificações — Recusada

- 🔴 **CA-317**
  - **Dada** uma pessoa cujo papel Cliente foi retirado quando tinha o limite de crédito
    "1.500,00" e o desconto fixo "5,00",
  - **quando** o papel Cliente é incluído de novo com o desconto fixo alterado para
    "100,01",
  - **então** a alteração é recusada pela regra do desconto fixo, a mesma aplicada a
    um papel novo (CA-90), o papel Cliente continua retirado e os dados guardados
    continuam com o limite "1.500,00" e o desconto "5,00".
- 🔴 **CA-350**
  - **Dados** o vendedor B e o cliente A, da mesma empresa, com B como vendedor
    responsável de A, sendo A uma pessoa ativa ou bloqueada, não excluída, com o papel
    Cliente exercido,
  - **quando** o papel Vendedor de B é retirado,
  - **então** a alteração é recusada com a mensagem de que o vendedor possui clientes
    vinculados, B continua com o papel Vendedor e A continua com o vendedor responsável
    B.
- 🔴 **CA-351**
  - **Dados** o vendedor B, inativo, e o cliente A, da mesma empresa, não excluído, com
    o papel Cliente exercido e com B como vendedor responsável,
  - **quando** o papel Vendedor de B é retirado,
  - **então** a alteração é recusada com a mensagem de que o vendedor possui clientes
    vinculados, B continua com o papel Vendedor e A continua com o vendedor responsável
    B.
- 🔴 **CA-355**
  - **Dada** a pessoa B, com os papéis Cliente e Vendedor, que é o seu próprio vendedor
    responsável, sem outro cliente vinculado em atividade,
  - **quando** o papel Vendedor de B é retirado sem alterar o vendedor responsável do
    seu papel Cliente,
  - **então** a alteração é recusada com a mensagem de que o vendedor possui clientes
    vinculados, e B continua com o papel Vendedor e como o seu próprio vendedor
    responsável.
- 🔴 **CA-359**
  - **Dadas** a pessoa B, com os papéis Cliente e Vendedor, que é o seu próprio
    vendedor responsável, sem outro cliente vinculado em atividade, e a pessoa C, da
    mesma empresa de B, ativa e não excluída, que exerce o papel Vendedor com a
    situação inativo,
  - **quando** o papel Vendedor de B é retirado e, na mesma operação, o vendedor
    responsável do seu papel Cliente é substituído por C,
  - **então** a alteração inteira é recusada, nenhuma das mudanças enviadas é
    gravada, e B continua com o papel Vendedor e como o seu próprio vendedor
    responsável.

### 🟢 Verificações — Aceita

- 🟢 **CA-314**
  - **Dada** uma pessoa só com o papel Cliente,
  - **quando** o papel Cliente é retirado,
  - **então** ela deixa de ser cliente e continua cadastrada, sem nenhum papel.
- 🟢 **CA-315**
  - **Dada** uma pessoa cujo papel Cliente foi retirado quando tinha o limite de crédito
    "1.500,00" e o desconto fixo "5,00",
  - **quando** o papel Cliente é incluído de novo sem alterar esses dados,
  - **então** ela volta a ser cliente com o limite "1.500,00" e o desconto "5,00".
- 🟢 **CA-316**
  - **Dada** uma pessoa cujo papel Cliente foi retirado quando tinha o limite de crédito
    "1.500,00",
  - **quando** o papel Cliente é incluído de novo com o limite alterado para "2.000,00",
  - **então** ela volta a ser cliente com o limite "2.000,00".
- 🟢 **CA-352**
  - **Dados** o vendedor B e o cliente A, da mesma empresa, cujo vendedor responsável B
    foi substituído pelo vendedor C (pessoa da mesma empresa, ativa e não excluída, com
    o papel Vendedor exercido e a situação ativo) ou removido, sem outro cliente
    vinculado em atividade a B,
  - **quando** o papel Vendedor de B é retirado,
  - **então** a alteração é aceita e B deixa de ser vendedor.
- 🟢 **CA-356**
  - **Dada** a pessoa B, com os papéis Cliente e Vendedor, que é o seu próprio vendedor
    responsável, sem outro cliente vinculado em atividade,
  - **quando** o papel Vendedor de B é retirado e, na mesma operação, o vendedor
    responsável do seu papel Cliente é removido,
  - **então** a alteração é aceita, B deixa de ser vendedor e continua cliente, sem
    vendedor responsável.
- 🟢 **CA-358**
  - **Dadas** a pessoa B, com os papéis Cliente e Vendedor, que é o seu próprio
    vendedor responsável, sem outro cliente vinculado em atividade, e a pessoa C, da
    mesma empresa de B, ativa e não excluída, que exerce o papel Vendedor com a
    situação ativo,
  - **quando** o papel Vendedor de B é retirado e, na mesma operação, o vendedor
    responsável do seu papel Cliente é substituído por C,
  - **então** a alteração é aceita, B deixa de ser vendedor e continua cliente, com o
    vendedor responsável C.
- 🟢 **CA-360**
  - **Dados** o vendedor B e a pessoa A, da mesma empresa, que tem B como vendedor
    responsável e está excluída ou com o papel Cliente retirado, sem outro cliente
    vinculado em atividade a B,
  - **quando** o papel Vendedor de B é retirado,
  - **então** a alteração é aceita, B deixa de ser vendedor e os dados guardados de A
    continuam com o vendedor responsável B.

### 5.6 Consultas (atividade 1.7)

**Listagem**

<hr style="margin: 18px 0;">
<h3 id="rf-04" style="margin: 18px 0;">RF-04 — Listagem de pessoas</h3>
<hr style="margin: 18px 0;">

*[Referência] [Decisão 2026-12-21]*

- **Para quê:** ver num só lugar todas as pessoas da empresa, de qualquer tipo e papel
  *[Referência]*.
- **Combinado:** Uma única listagem reúne as pessoas da empresa do usuário, de qualquer
  tipo, com ou sem papéis. *[Referência]*
  - **Dados exibidos de cada pessoa:**
    - nome ou razão social, com o apelido ou nome fantasia logo abaixo, quando informado;
    - **documento e tipo de pessoa** *[Decisão 2026-12-21]*: o CPF aparece no formato
      000.000.000-00 e o CNPJ no formato 00.000.000/0000-00. A máscara é só de exibição,
      e o documento continua guardado sem ela (RN-14). Sem documento, aparece "Não
      informado". *[Referência]*;
    - celular, ou o telefone quando não há celular, ou "--" quando não há nenhum dos dois;
    - e-mail;
    - situação (RF-05).
  - **Ações:**
    - pessoa não excluída: editar e excluir;
    - pessoa excluída: consultar (só leitura, RF-10), restaurar e excluir definitivamente.
  - **Sem resultados:** a mensagem "Nenhum registro encontrado."
  - **Filtros, busca, paginação e ordenação:** RF-05 a RF-09.
- **Problema evitado:** uma listagem para cada papel, com a mesma pessoa repetida em
  várias delas *[Decisão 2026-12-30]*.

### 🟢 Verificações — Aceita

- 🟢 **CA-374**
  - **Dada** uma empresa com uma pessoa física sem papéis, uma pessoa jurídica com o
    papel Cliente e uma pessoa física com os papéis Fornecedor e Vendedor, todas ativas
    e não excluídas,
  - **quando** a listagem é aberta com o filtro de situação "Todas (ativas e
    bloqueadas)",
  - **então** as três pessoas aparecem na mesma listagem.
- 🟢 **CA-375**
  - **Dadas** pessoas cadastradas nas empresas A e B,
  - **quando** um usuário da empresa A abre a listagem com qualquer opção do filtro de
    situação,
  - **então** só aparecem pessoas da empresa A.
- 🟢 **CA-376**
  - **Dada** a pessoa jurídica ativa com a razão social "Mercado Silva Ltda", o nome
    fantasia "Mercadinho do Zé", o celular "98999991234" e o e-mail
    "contato@mercado.com",
  - **quando** ela aparece na listagem,
  - **então** são exibidos a razão social, o nome fantasia logo abaixo, o tipo "Pessoa
    jurídica", o celular, o e-mail e a situação "Ativa".
- 🟢 **CA-377**
  - **Dada** uma pessoa física sem apelido,
  - **quando** ela aparece na listagem,
  - **então** é exibido só o nome, sem a linha do apelido.
- 🟢 **CA-378**
  - **Dada** uma pessoa sem celular e com o telefone "9832221234",
  - **quando** ela aparece na listagem,
  - **então** o telefone é exibido no lugar do celular.
- 🟢 **CA-379**
  - **Dada** uma pessoa sem celular e sem telefone,
  - **quando** ela aparece na listagem,
  - **então** "--" é exibido no lugar do celular.
- 🟢 **CA-380**
  - **Dada** uma empresa em que nenhuma pessoa atende ao filtro escolhido,
  - **quando** a listagem é aberta com esse filtro,
  - **então** é exibida a mensagem "Nenhum registro encontrado."
- 🟢 **CA-381**
  - **Dada** uma pessoa não excluída exibida na listagem,
  - **então** as ações disponíveis para ela são editar e excluir; restaurar e excluir
    definitivamente não estão disponíveis.
- 🟢 **CA-382**
  - **Dada** uma pessoa excluída exibida na listagem,
  - **então** as ações disponíveis para ela são consultar, restaurar e excluir
    definitivamente; editar e excluir não estão disponíveis.
- 🟢 **CA-388**
  - **Dada** uma pessoa física com o CPF guardado como "52998224725",
  - **quando** ela aparece na listagem,
  - **então** o documento é exibido como "529.982.247-25", com o tipo "Pessoa física".
- 🟢 **CA-389**
  - **Dada** uma pessoa jurídica com o CNPJ guardado como "12345678000190",
  - **quando** ela aparece na listagem,
  - **então** o documento é exibido como "12.345.678/0001-90", com o tipo "Pessoa
    jurídica".
- 🟢 **CA-390**
  - **Dada** uma pessoa sem documento,
  - **quando** ela aparece na listagem,
  - **então** o documento é exibido como "Não informado", com o tipo de pessoa.

**Filtros e busca**

<hr style="margin: 18px 0;">
<h3 id="rf-05" style="margin: 18px 0;">RF-05 — Filtro por situação</h3>
<hr style="margin: 18px 0;">

*[Referência] [Decisão 2026-12-21]*

- **Para quê:** separar as pessoas ativas, as bloqueadas e as excluídas *[Referência]*.
- **Combinado:**
  - **Opções:** "Todas (ativas e bloqueadas)", "Ativas", "Bloqueadas" e "Excluídas".
    Padrão: "Todas (ativas e bloqueadas)".
  - **Pessoas excluídas:** só aparecem na opção "Excluídas", qualquer que seja a situação
    guardada (RN-25), e são exibidas com a situação "Excluída".
- **Problema evitado:** as pessoas excluídas misturadas às que estão em uso
  *[Referência]*.

### 🟢 Verificações — Aceita

- 🟢 **CA-383**
  - **Dada** a abertura da listagem sem filtro de situação escolhido,
  - **então** o filtro vem como "Todas (ativas e bloqueadas)".
- 🟢 **CA-384**
  - **Dadas**, na mesma empresa, a pessoa A ativa, a pessoa B bloqueada, a pessoa C
    excluída quando estava ativa e a pessoa D excluída quando estava bloqueada,
  - **quando** o filtro é "Todas (ativas e bloqueadas)",
  - **então** aparecem A e B, e não aparecem C e D.
- 🟢 **CA-385**
  - **Dadas** as mesmas pessoas A, B, C e D do CA-384,
  - **quando** o filtro é "Ativas",
  - **então** só A aparece.
- 🟢 **CA-386**
  - **Dadas** as mesmas pessoas A, B, C e D do CA-384,
  - **quando** o filtro é "Bloqueadas",
  - **então** só B aparece, com a situação "Bloqueada".
- 🟢 **CA-387**
  - **Dadas** as mesmas pessoas A, B, C e D do CA-384,
  - **quando** o filtro é "Excluídas",
  - **então** só C e D aparecem, as duas com a situação "Excluída".

<hr style="margin: 18px 0;">
<h3 id="rf-06" style="margin: 18px 0;">RF-06 — Busca por texto</h3>
<hr style="margin: 18px 0;">

*[Referência] [Decisão 2026-12-21]*

- **Para quê:** achar uma pessoa pelo nome, pelo apelido ou pelo documento, num único
  campo *[Referência]*.
- **Combinado:** Um único campo de busca localiza pessoas pelo nome ou razão social, pelo
  apelido ou nome fantasia e pelo documento. *[Referência]*
  - **Normalização do termo:** a mesma da RN-02. Um termo vazio depois da normalização
    equivale a não buscar. *[Decisão 2026-12-21]*
  - **Nome e apelido:** a pessoa é encontrada quando o termo aparece em qualquer parte do
    nome ou razão social, ou do apelido ou nome fantasia. A comparação não diferencia
    maiúsculas de minúsculas nem letras com e sem acento, inclusive "ç" e "c". O termo é
    procurado inteiro, e não palavra por palavra. *[Decisão 2026-12-21]*
  - **Documento:** o termo é comparado sem a máscara (sem pontos, barra, hífen e
    espaços), como o documento é guardado (RN-14), e também pode estar em qualquer parte
    dele. Se o termo ficar vazio depois de retirada a máscara, o documento não entra na
    comparação. *[Decisão 2026-12-21]*
  - **Combinação:** a busca é aplicada junto com o filtro de situação (RF-05) e com o
    filtro de papel (RF-07). Aparecem só as pessoas que atendem a todos. *[Referência]*
    para a situação e *[Decisão 2026-12-21]* para o papel.
  - **Limpar pesquisa:** quando há termo de busca ou um filtro diferente do padrão, uma
    ação limpa o termo e volta os filtros ao padrão. *[Referência]*
- **Problema evitado:** a pessoa não encontrada por causa de um acento, de uma maiúscula
  ou da máscara do documento *[Decisão 2026-12-30]*.

### 🟢 Verificações — Aceita

- 🟢 **CA-391**
  - **Dadas**, na mesma empresa, as pessoas "Maria Silva" e "João Souza",
  - **quando** a busca é "silva",
  - **então** só "Maria Silva" aparece.
- 🟢 **CA-392**
  - **Dada** a pessoa "José Conceição",
  - **quando** a busca é "jose conceicao",
  - **então** ela aparece.
- 🟢 **CA-393**
  - **Dada** a pessoa "Jose Conceicao", cadastrada sem acentos,
  - **quando** a busca é "José",
  - **então** ela aparece.
- 🟢 **CA-394**
  - **Dada** a pessoa jurídica com a razão social "Mercado Silva Ltda" e o nome fantasia
    "Mercadinho do Zé",
  - **quando** a busca é "mercadinho",
  - **então** ela aparece.
- 🟢 **CA-395**
  - **Dada** a pessoa "Maria da Silva",
  - **quando** a busca é "Maria Silva",
  - **então** ela não aparece, porque o termo é procurado inteiro.
- 🟢 **CA-396**
  - **Dada** a pessoa "Maria Silva",
  - **quando** a busca é "␣␣maria␣␣␣silva␣",
  - **então** ela aparece.
- 🟢 **CA-397**
  - **Dada** uma empresa com pessoas ativas,
  - **quando** a busca contém só espaços,
  - **então** a listagem é exibida como se não houvesse busca, com todas as pessoas que
    atendem aos filtros escolhidos.
- 🟢 **CA-398**
  - **Dadas** a pessoa física com o CPF "12345678909" e a pessoa jurídica com o CNPJ
    "12345678000190",
  - **quando** a busca é "123.456.789-09",
  - **então** a pessoa física aparece;
  - **quando** a busca é "12.345.678/0001-90",
  - **então** a pessoa jurídica aparece.
- 🟢 **CA-399**
  - **Dada** a pessoa física com o CPF "12345678909",
  - **quando** a busca é "456789",
  - **então** ela aparece.
- 🟢 **CA-400**
  - **Dada** uma empresa com pessoas com documento, cujos nomes e apelidos não contêm
    "." nem "-",
  - **quando** a busca é ".-",
  - **então** nenhuma dessas pessoas aparece, e é exibida a mensagem "Nenhum registro
    encontrado."
- 🟢 **CA-401**
  - **Dadas**, na mesma empresa, a pessoa A, ativa, "Maria Silva", e a pessoa B,
    excluída, "Maria Souza",
  - **quando** a busca é "maria" com o filtro de situação "Todas (ativas e
    bloqueadas)",
  - **então** só A aparece.
- 🟢 **CA-402**
  - **Dadas** as mesmas pessoas A e B do CA-401,
  - **quando** a busca é "maria" com o filtro de situação "Excluídas",
  - **então** só B aparece.
- 🟢 **CA-403**
  - **Dadas** a pessoa "Maria Silva" na empresa A e a pessoa "Maria Silva" na empresa B,
  - **quando** um usuário da empresa A busca "maria",
  - **então** só aparece a pessoa da empresa A.
- 🟢 **CA-404**
  - **Dada** a listagem com o termo "maria", o filtro de situação "Bloqueadas" e o
    filtro de papel "Cliente",
  - **quando** a pesquisa é limpa,
  - **então** o termo fica vazio, o filtro de situação volta para "Todas (ativas e
    bloqueadas)", o filtro de papel volta para "Todos os papéis" e aparecem todas as
    pessoas desses filtros.
- 🟢 **CA-405**
  - **Dada** a listagem sem termo de busca e com os filtros no padrão,
  - **então** a ação de limpar a pesquisa não é exibida.

<hr style="margin: 18px 0;">
<h3 id="rf-07" style="margin: 18px 0;">RF-07 — Filtro por papel</h3>
<hr style="margin: 18px 0;">

*[Decisão 2026-12-21]*

- **Para quê:** ver só as pessoas de um papel, como os clientes ou os fornecedores
  *[Decisão 2026-12-30]*.
- **Combinado:**
  - **Opções:** "Todos os papéis", Cliente, Fornecedor, Vendedor, Transportadora e
    Colaborador. Escolhe-se uma opção por vez. Padrão: "Todos os papéis".
  - **"Todos os papéis":** não restringe a listagem e inclui as pessoas sem nenhum papel.
  - **Papel escolhido:** aparecem só as pessoas que exercem o papel atualmente.
    - Um papel retirado não conta (RN-29).
    - O vendedor inativo conta, porque continua exercendo o papel (RN-18).
    - Na opção "Excluídas" do RF-05, vale o papel que a pessoa exercia quando foi
      excluída, porque os papéis são preservados (RN-26).
  - **Combinação:** o filtro é aplicado junto com o filtro de situação e com a busca.
- **Problema evitado:** procurar os clientes ou os fornecedores no meio de todas as
  pessoas da listagem única *[Decisão 2026-12-30]*.

### 🟢 Verificações — Aceita

- 🟢 **CA-406**
  - **Dada** a abertura da listagem sem filtro de papel escolhido,
  - **então** o filtro vem como "Todos os papéis".
- 🟢 **CA-407**
  - **Dadas**, na mesma empresa, a pessoa A só com o papel Cliente, a pessoa B com
    os papéis Cliente e Fornecedor e a pessoa C sem papéis, todas ativas,
  - **quando** o filtro de papel é "Todos os papéis",
  - **então** A, B e C aparecem.
- 🟢 **CA-408**
  - **Dadas** as mesmas pessoas A, B e C do CA-407,
  - **quando** o filtro de papel é "Cliente",
  - **então** só A e B aparecem.
- 🟢 **CA-409**
  - **Dadas** as mesmas pessoas A, B e C do CA-407,
  - **quando** o filtro de papel é "Fornecedor",
  - **então** só B aparece.
- 🟢 **CA-410**
  - **Dada** a pessoa D, ativa, cujo papel Cliente foi retirado,
  - **quando** o filtro de papel é "Cliente",
  - **então** D não aparece.
- 🟢 **CA-411**
  - **Dada** a pessoa E, ativa, com o papel Vendedor inativo,
  - **quando** o filtro de papel é "Vendedor",
  - **então** E aparece.
- 🟢 **CA-412**
  - **Dadas**, na mesma empresa, a pessoa F, ativa, a pessoa G, bloqueada, e a
    pessoa H, excluída, todas com o papel Cliente,
  - **quando** o filtro de papel é "Cliente" e o de situação é "Bloqueadas",
  - **então** só G aparece.
- 🟢 **CA-413**
  - **Dadas** as mesmas pessoas F, G e H do CA-412,
  - **quando** o filtro de papel é "Cliente" e o de situação é "Excluídas",
  - **então** só H aparece.
- 🟢 **CA-414**
  - **Dadas**, na mesma empresa, a pessoa "Maria Silva", com o papel Cliente, e a
    pessoa "Maria Souza", com o papel Fornecedor,
  - **quando** a busca é "maria" e o filtro de papel é "Fornecedor",
  - **então** só "Maria Souza" aparece.

**Paginação e ordenação**

<hr style="margin: 18px 0;">
<h3 id="rf-08" style="margin: 18px 0;">RF-08 — Paginação</h3>
<hr style="margin: 18px 0;">

*[Referência] [Decisão 2026-12-21]*

- **Para quê:** mostrar a listagem em partes de 10 pessoas *[Referência]*.
- **Combinado:**
  - **Tamanho:** 10 pessoas por página. O usuário não escolhe o tamanho. *[Referência]*
  - **Navegação:** a listagem indica a página atual e o total de páginas, e permite ir
    para a página anterior e para a seguinte, quando existirem. *[Decisão 2026-12-21]*
  - **Alcance:** a paginação é aplicada depois da busca, dos filtros e da ordenação. Cada
    pessoa encontrada aparece em exatamente uma página. *[Decisão 2026-12-21]*
  - **Mudança da busca ou de um filtro:** a listagem volta para a página 1. *[Decisão
    2026-12-21]*
  - **Página que deixou de existir:** se a página atual deixar de existir, por exemplo
    depois de uma exclusão, a listagem exibe a última página existente. *[Decisão
    2026-12-21]*
  - **Sem resultados:** nenhuma navegação de páginas é exibida, só a mensagem do RF-04.
- **Problema evitado:** a listagem lenta e longa demais, com todas as pessoas da empresa
  de uma vez *[Decisão 2026-12-30]*.

### 🟢 Verificações — Aceita

- 🟢 **CA-415**
  - **Dada** uma empresa com 25 pessoas que atendem aos filtros escolhidos,
  - **quando** a listagem é aberta,
  - **então** a página 1 exibe 10 pessoas, indica "página 1 de 3" e não oferece
    página anterior.
- 🟢 **CA-416**
  - **Dadas** as mesmas 25 pessoas do CA-415,
  - **quando** o usuário navega pelas páginas 1, 2 e 3,
  - **então** elas exibem 10, 10 e 5 pessoas, cada uma das 25 aparece em exatamente uma
    página e a página 3 não oferece página seguinte.
- 🟢 **CA-417**
  - **Dada** uma empresa com 7 pessoas que atendem aos filtros escolhidos,
  - **quando** a listagem é aberta,
  - **então** as 7 aparecem numa única página, sem página anterior nem seguinte.
- 🟢 **CA-418**
  - **Dada** a listagem na página 2,
  - **quando** o termo de busca, o filtro de situação ou o filtro de papel é alterado,
  - **então** a listagem volta para a página 1.
- 🟢 **CA-419**
  - **Dada** uma empresa com 11 pessoas ativas e a listagem com o filtro "Todas (ativas e
    bloqueadas)" na página 2, que exibe só a pessoa X,
  - **quando** X é excluída,
  - **então** a listagem exibe a página 1, a última existente, com as 10 pessoas
    restantes.
- 🟢 **CA-420**
  - **Dada** uma empresa em que nenhuma pessoa atende aos filtros escolhidos,
  - **quando** a listagem é aberta,
  - **então** nenhuma navegação de páginas é exibida.

<hr style="margin: 18px 0;">
<h3 id="rf-09" style="margin: 18px 0;">RF-09 — Ordenação</h3>
<hr style="margin: 18px 0;">

*[Decisão 2026-12-21]*

- **Para quê:** encontrar a pessoa pela ordem alfabética do nome *[Decisão 2026-12-30]*.
- **Combinado:**
  - A listagem é ordenada pelo nome ou razão social, em ordem crescente, sem diferença
    entre maiúsculas e minúsculas nem entre letras com e sem acento.
  - O apelido e o nome fantasia não entram na ordenação.
  - **Ordem estável:** pessoas com o mesmo nome aparecem sempre na mesma ordem entre si,
    de modo que nenhuma se repete nem some ao navegar pelas páginas. O critério de
    desempate é definido na Etapa 04.
- **Problema evitado:** a listagem em ordem diferente a cada abertura, com pessoas
  repetidas ou sumidas entre as páginas *[Decisão 2026-12-30]*.

### 🟢 Verificações — Aceita

- 🟢 **CA-421**
  - **Dadas**, na mesma empresa, as pessoas "Carlos Lima", "Álvaro Souza" e "bruno
    Alves",
  - **quando** a listagem é aberta,
  - **então** elas aparecem na ordem "Álvaro Souza", "bruno Alves" e "Carlos Lima".
- 🟢 **CA-422**
  - **Dadas** a pessoa jurídica com a razão social "Zeta Comércio Ltda" e o nome
    fantasia "Armazém Zeta" e a pessoa física "Bruno Alves",
  - **quando** a listagem é aberta,
  - **então** "Bruno Alves" aparece antes de "Zeta Comércio Ltda".
- 🟢 **CA-423**
  - **Dadas** 12 pessoas com o nome "Maria Silva" na mesma empresa,
  - **quando** o usuário navega da página 1 para a 2 e volta para a 1,
  - **então** a página 1 exibe sempre as mesmas 10 pessoas, a página 2 exibe as outras
    2 e nenhuma aparece nas duas páginas.

**Consulta de uma pessoa**

<hr style="margin: 18px 0;">
<h3 id="rf-10" style="margin: 18px 0;">RF-10 — Consulta de uma pessoa</h3>
<hr style="margin: 18px 0;">

*[Referência] [Decisão 2026-12-21]*

- **Para quê:** ver todos os dados de uma pessoa e, a partir deles, editá-la
  *[Referência]*.
- **Combinado:**
  - **Conteúdo:** apresenta todos os dados da pessoa:
    - os dados das seções 5.1 e 5.2;
    - a situação;
    - os papéis exercidos, com os seus dados;
    - os endereços e os contatos.

    É a partir da consulta que a pessoa é editada. *[Referência]*
  - **Pessoa de outra empresa ou inexistente:** a consulta é recusada com a mesma
    resposta, "pessoa não encontrada", como na alteração (RN-24). *[Referência] [Decisão
    2026-12-21]*
  - **Pessoa excluída:** pode ser consultada só para leitura: os dados são apresentados
    com a situação "Excluída", e a edição não é oferecida, porque a pessoa precisa ser
    restaurada antes (RN-24). Atende ao acesso do titular aos dados guardados (RNF-02).
    *[Decisão 2026-12-21]*
  - **Pessoa bloqueada:** pode ser consultada normalmente, com a situação "Bloqueada".
  - **Papel retirado:** aparece como não exercido. Se o usuário incluir o papel de novo no
    formulário, os dados guardados são exibidos para revisão antes de salvar, conforme a
    reinclusão da RN-29. *[Decisão 2026-12-21]*
- **Problema evitado:** a pessoa editada sem que se vejam todos os seus dados, ou a
  pessoa excluída alterada sem ser restaurada *[Decisão 2026-12-30]*.

### 🔴 Verificações — Recusada

- 🔴 **CA-425**
  - **Dada** uma pessoa da empresa B,
  - **quando** um usuário da empresa A pede a consulta dessa pessoa,
  - **então** a consulta é recusada com a mensagem de que a pessoa não foi encontrada.
- 🔴 **CA-426**
  - **Dada** uma empresa,
  - **quando** é pedida a consulta de uma pessoa que não existe,
  - **então** a consulta é recusada com a mensagem de que a pessoa não foi encontrada.

### 🟢 Verificações — Aceita

- 🟢 **CA-424**
  - **Dada** a pessoa jurídica ativa da empresa A com o papel Cliente, um endereço
    principal e um contato,
  - **quando** um usuário da empresa A consulta essa pessoa,
  - **então** são apresentados os seus dados comuns, o documento, a situação "Ativa",
    o papel Cliente com os seus dados, o endereço e o contato.
- 🟢 **CA-427**
  - **Dada** uma pessoa excluída com o papel Cliente, um endereço e um contato,
  - **quando** a sua consulta é pedida,
  - **então** são apresentados os seus dados comuns, o papel Cliente com os seus dados,
    o endereço e o contato, com a situação "Excluída".
- 🟢 **CA-428**
  - **Dada** uma pessoa bloqueada,
  - **quando** ela é consultada,
  - **então** os seus dados são apresentados com a situação "Bloqueada".
- 🟢 **CA-429**
  - **Dada** uma pessoa com o papel Fornecedor exercido e o papel Cliente retirado quando
    tinha o limite de crédito "1.500,00",
  - **quando** ela é consultada,
  - **então** o papel Fornecedor aparece como exercido, com os seus dados, e o papel
    Cliente aparece como não exercido.
- 🟢 **CA-430**
  - **Dada** a mesma pessoa do CA-429,
  - **quando** o papel Cliente é incluído de novo no formulário, antes de salvar,
  - **então** os dados guardados do papel, com o limite de crédito "1.500,00", são
    exibidos para revisão.
- 🟢 **CA-474**
  - **Dada** uma pessoa excluída quando estava bloqueada,
  - **quando** ela é consultada,
  - **então** a situação apresentada é "Excluída".
- 🟢 **CA-475**
  - **Dada** uma pessoa excluída,
  - **quando** ela é consultada,
  - **então** a edição não é oferecida.

### 5.7 Requisitos não funcionais (atividade 1.8)

**Isolamento entre empresas**

<hr style="margin: 18px 0;">
<h3 id="rnf-01" style="margin: 18px 0;">RNF-01 — Isolamento dos dados entre empresas</h3>
<hr style="margin: 18px 0;">

*[Referência] [Decisão 2026-12-21]*

- **Para quê:** cada empresa usar o módulo como se ele fosse só dela, sem ver nem alterar
  os dados das outras *[Decisão 2026-12-30]*.
- **Combinado:** Os dados do módulo de uma empresa nunca são lidos nem alterados por
  usuários de outra empresa.
  - **Pertencimento:** cada pessoa, com os seus papéis, endereços e contatos, pertence a
    uma única empresa: a do usuário que a cadastrou. A empresa de uma pessoa nunca muda.
    *[Referência]* para o pertencimento; *[Decisão 2026-12-21]* para a empresa imutável.
  - **Origem da empresa:** a empresa de cada operação vem exclusivamente da identidade
    autenticada do usuário. Nenhum dado enviado na operação (dados da pessoa, busca,
    filtros ou identificadores) escolhe ou altera a empresa. *[Decisão 2026-12-21]*
  - **Operação sem empresa identificada:** sem usuário autenticado, ou sem empresa
    identificada para ele, a operação é recusada, sem ler nem gravar dados. *[Decisão
    2026-12-21]*
  - **Alcance:** vale para todas as operações do módulo (cadastro, alteração, exclusão,
    restauração, exclusão definitiva, listagem, busca, paginação e consulta) e para as
    regras que comparam pessoas, como as unicidades e o vendedor responsável, que
    consideram só a empresa do usuário.
  - **Pessoa de outra empresa:** recebe sempre a mesma resposta de uma pessoa
    inexistente, "pessoa não encontrada", inclusive quando está excluída. Nenhuma resposta
    revela a existência ou a situação de uma pessoa de outra empresa. *[Decisão
    2026-12-21]*
  - **Métrica:** nenhum dado de outra empresa em nenhuma resposta, verificado por testes
    automatizados de isolamento, que precisam passar para uma etapa ser concluída.
  - **Fora deste requisito:** o mecanismo do isolamento, a decisão de recusar ou ignorar
    uma indicação de empresa enviada na operação (PENDÊNCIA-09 do roteiro, ADR 0003) e o
    vínculo usuário–empresa (QUESTÃO-01).
- **Problema evitado:** os dados de clientes, fornecedores e colaboradores de uma empresa
  vistos ou alterados por outra *[Decisão 2026-12-30]*.

### 🔴 Verificações — Recusada

- 🔴 **CA-434**
  - **Dada** uma pessoa excluída da empresa B,
  - **quando** um usuário da empresa A pede a consulta dessa pessoa,
  - **então** a consulta é recusada com a mensagem de que a pessoa não foi encontrada,
    e nenhum dado da pessoa é apresentado.
- 🔴 **CA-435**
  - **Dada** uma pessoa excluída da empresa B,
  - **quando** um usuário da empresa A pede a alteração dessa pessoa,
  - **então** a alteração é recusada com a mensagem de que a pessoa não foi
    encontrada, e não com a de que precisa ser restaurada.
- 🔴 **CA-437**
  - **Dada** qualquer operação do módulo,
  - **quando** ela é pedida sem usuário autenticado,
  - **então** é recusada e nenhum dado é lido nem gravado.
- 🔴 **CA-438**
  - **Dado** um usuário autenticado sem empresa identificada,
  - **quando** ele pede qualquer operação do módulo,
  - **então** ela é recusada e nenhum dado é lido nem gravado.

### 🟢 Verificações — Aceita

- 🟢 **CA-431**
  - **Dado** um usuário da empresa A,
  - **quando** ele cadastra uma pessoa com os demais dados válidos, sem informar a
    empresa,
  - **então** a pessoa é gravada na empresa A.
- 🟢 **CA-432**
  - **Dado** um usuário da empresa A,
  - **quando** o cadastro de uma pessoa traz a indicação da empresa B,
  - **então** a pessoa nunca é gravada na empresa B.
- 🟢 **CA-433**
  - **Dada** uma pessoa da empresa A,
  - **quando** um usuário da empresa A a altera e a alteração traz a indicação da
    empresa B,
  - **então** a pessoa continua pertencendo à empresa A.
- 🟢 **CA-436**
  - **Dadas** 25 pessoas na empresa B e 3 na empresa A,
  - **quando** um usuário da empresa A abre a listagem,
  - **então** aparecem só as 3 pessoas da empresa A e a listagem indica "página 1 de
    1".

**Proteção de dados pessoais**

<hr style="margin: 18px 0;">
<h3 id="rnf-02" style="margin: 18px 0;">RNF-02 — Proteção de dados pessoais</h3>
<hr style="margin: 18px 0;">

*[Lei] [Decisão 2026-12-21]*

- **Para quê:** tratar os dados pessoais do módulo conforme a LGPD *[Lei]*.
- **Combinado:** O módulo trata dados pessoais de pessoas físicas e dos contatos das
  pessoas cadastradas e aplica a eles as garantias abaixo, conforme a Lei nº 13.709/2018
  (LGPD).
  - **Abrangência:** todos os dados do módulo recebem a mesma proteção, sem distinção
    entre pessoa física e pessoa jurídica nem classificação campo a campo. *[Decisão
    2026-12-21]*
  - **Dados sensíveis:** nenhum campo do módulo se destina a dado pessoal sensível (origem
    racial ou étnica, convicção religiosa, opinião política, filiação sindical, saúde,
    vida sexual, dado genético ou biométrico). *[Lei: art. 5º, II, e art. 11]* *[Decisão
    2026-12-21]*
  - **Direitos do titular:** a empresa usuária, como controladora, atende aos pedidos do
    titular com as funções do módulo: confirmação e acesso pela consulta (RF-10),
    inclusive de pessoa excluída; correção pela alteração (RN-24); eliminação pela
    exclusão definitiva (RN-28), com os limites da conservação por obrigação legal e da
    QUESTÃO-09. *[Lei: art. 5º, VI, art. 16, I, e art. 18, I a IV e VI]* *[Decisão
    2026-12-21]*
  - **Salário do colaborador:** dado confidencial. Não aparece na listagem nem nos
    registros técnicos; é exibido só na consulta e na edição da pessoa. A restrição por
    permissão fica na QUESTÃO-13. *[Decisão 2026-12-21]*
  - **Registros técnicos:** os registros técnicos do sistema (logs) e as mensagens de
    erro técnicas não contêm dados pessoais; identificam a pessoa e a empresa só pelos
    seus identificadores. *[Lei: art. 6º, VII, e art. 46]* *[Decisão 2026-12-21]*
  - **Comunicação:** os dados do módulo trafegam só por conexão criptografada (HTTPS).
    *[Lei: art. 46]* *[Decisão 2026-12-21]*
  - **Métricas:** nenhum dado pessoal nos registros técnicos, verificado por testes
    automatizados em operações aceitas e recusadas; nenhum dado do módulo devolvido por
    conexão sem criptografia; nenhum dado da pessoa apresentado pelo módulo após a
    exclusão definitiva.
  - **Fora deste requisito:** o registro das operações de tratamento (art. 37), que é
    documentação da empresa usuária; cópias de segurança e retenção, que são operação da
    infraestrutura; a permissão de acesso por perfil (DECISÃO-03).
- **Problema evitado:** um dado pessoal exposto num registro técnico, numa conexão sem
  criptografia ou depois da exclusão definitiva *[Decisão 2026-12-30]*.

### 🔴 Verificações — Recusada

- 🔴 **CA-442**
  - **Dado** qualquer pedido ao módulo,
  - **quando** ele chega por conexão sem criptografia (HTTP),
  - **então** nenhum dado do módulo é devolvido por essa conexão.

### 🟢 Verificações — Aceita

- 🟢 **CA-439**
  - **Dado** um cadastro recusado da pessoa física "Maria Silva", com o CPF "12345678909"
    e o e-mail "maria@exemplo.com",
  - **quando** o registro técnico da operação é gravado,
  - **então** ele não contém o nome, o CPF nem o e-mail.
- 🟢 **CA-440**
  - **Dado** um colaborador cujo salário é alterado para "2.500,00",
  - **quando** a alteração é aceita e o registro técnico da operação é gravado,
  - **então** ele não contém o salário nem os demais dados pessoais, só os
    identificadores da pessoa e da empresa.
- 🟢 **CA-441**
  - **Dado** um colaborador com o salário "2.500,00",
  - **quando** a listagem é aberta ou a busca encontra essa pessoa,
  - **então** o salário não aparece.
- 🟢 **CA-443**
  - **Dada** a pessoa física excluída "Maria Silva", com o CPF "12345678909", o papel
    Cliente, um endereço e um contato,
  - **quando** a exclusão definitiva é confirmada,
  - **então** nenhuma listagem, busca (por "maria" ou "12345678909", com qualquer filtro
    de situação) ou consulta do módulo apresenta dados dela.

**Operações simultâneas**

<hr style="margin: 18px 0;">
<h3 id="rnf-03" style="margin: 18px 0;">RNF-03 — Operações simultâneas</h3>
<hr style="margin: 18px 0;">

*[Decisão 2026-12-21]*

- **Para quê:** permitir que vários usuários da mesma empresa trabalhem ao mesmo tempo
  sobre as mesmas pessoas *[Decisão 2026-12-30]*.
- **Combinado:** Quando usuários da mesma empresa operam ao mesmo tempo sobre as mesmas
  pessoas, o resultado respeita todas as regras do módulo e nenhuma alteração é perdida
  sem aviso.
  - **Conflito de edição:** a alteração de uma pessoa só é gravada se ela não tiver sido
    modificada por outra operação desde que o usuário a abriu para edição. Caso contrário,
    a alteração é recusada com a mensagem de que a pessoa foi alterada por outro usuário e
    precisa ser aberta de novo, e nada é gravado.
  - **Unidade do conflito:** a pessoa inteira, com os seus papéis, endereços e contatos.
    Qualquer modificação em uma dessas partes conta como modificação da pessoa.
  - **Exclusão, restauração e exclusão definitiva:** verificam a situação da pessoa no
    momento em que são executadas, com as regras de cada uma (RN-26 a RN-28), e não no
    momento em que a tela foi aberta.
  - **Valores únicos:** duas operações simultâneas que gravariam o mesmo e-mail, documento
    ou código de vendedor na mesma empresa nunca são aceitas juntas; a que não for aceita
    é recusada pela regra de unicidade correspondente.
  - **Regras entre pessoas:** operações simultâneas nunca deixam um cliente vinculado em
    atividade a uma pessoa vendedora excluída ou sem o papel Vendedor (RN-16).
  - **Operação única:** toda operação do módulo grava tudo ou nada.
  - **Métrica:** nenhuma alteração perdida e nenhuma regra violada nos testes
    automatizados com duas operações simultâneas sobre os mesmos dados.
  - **Fora deste requisito:** o mecanismo (controle de versão do registro, índices
    únicos, transações), definido nas Etapas 04 e 06.
- **Problema evitado:** a alteração de um usuário apagada sem aviso pela de outro, ou duas
  pessoas gravadas com o mesmo documento *[Decisão 2026-12-30]*.

### 🔴 Verificações — Recusada

- 🔴 **CA-444**
  - **Dada** a pessoa "Maria Silva", aberta para edição pelos usuários X e Y da mesma
    empresa,
  - **quando** X grava o nome "Maria Souza" e depois Y grava o telefone "(11) 3333-4444",
  - **então** a alteração de Y é recusada com a mensagem de que a pessoa foi alterada
    por outro usuário e precisa ser aberta de novo, e a pessoa fica com o nome "Maria
    Souza" e o telefone anterior.
- 🔴 **CA-446**
  - **Dada** uma pessoa aberta para edição pelo usuário Y,
  - **quando** outro usuário inclui um endereço nela e depois Y grava a alteração do
    nome,
  - **então** a alteração de Y é recusada com a mensagem de que a pessoa foi alterada
    por outro usuário, e o endereço incluído é mantido.
- 🔴 **CA-447**
  - **Dada** uma pessoa aberta para edição pelo usuário Y,
  - **quando** outro usuário a exclui e depois Y grava uma alteração,
  - **então** a alteração é recusada, nenhuma mudança é gravada e a pessoa continua
    excluída.
- 🔴 **CA-448**
  - **Dada** uma pessoa ativa,
  - **quando** dois usuários pedem e confirmam a exclusão dela ao mesmo tempo,
  - **então** ela é excluída uma única vez e o outro pedido é recusado, porque a
    pessoa já está excluída.
- 🔴 **CA-449**
  - **Dada** uma empresa sem pessoa com o CPF "12345678909",
  - **quando** dois usuários cadastram ao mesmo tempo pessoas físicas com esse CPF e os
    demais dados válidos,
  - **então** exatamente um cadastro é aceito e o outro é recusado pela unicidade do
    documento.
- 🔴 **CA-450**
  - **Dados** o vendedor B, sem clientes vinculados, e a pessoa A, com o papel Cliente e
    sem vendedor responsável, da mesma empresa,
  - **quando** ao mesmo tempo um usuário indica B como vendedor responsável de A e outro
    pede e confirma a exclusão de B,
  - **então** as duas operações nunca são aceitas juntas: ou A fica vinculada a B e a
    exclusão é recusada, ou B é excluída e a indicação é recusada.
- 🔴 **CA-451**
  - **Dados** o vendedor B, sem clientes vinculados, e a pessoa A, com o papel Cliente e
    sem vendedor responsável, da mesma empresa,
  - **quando** ao mesmo tempo um usuário indica B como vendedor responsável de A e outro
    retira o papel Vendedor de B,
  - **então** as duas operações nunca são aceitas juntas: ou A fica vinculada a B e a
    retirada é recusada, ou o papel é retirado e a indicação é recusada.

### 🟢 Verificações — Aceita

- 🟢 **CA-445**
  - **Dada** a situação do CA-444,
  - **quando** Y abre a pessoa de novo e grava o telefone "(11) 3333-4444",
  - **então** a alteração é aceita e a pessoa fica com o nome "Maria Souza" e o novo
    telefone.

**Desempenho**

<hr style="margin: 18px 0;">
<h3 id="rnf-04" style="margin: 18px 0;">RNF-04 — Desempenho</h3>
<hr style="margin: 18px 0;">

*[Decisão 2026-12-21]*

- **Para quê:** manter a listagem, a busca e o cadastro rápidos mesmo com muitas pessoas
  na base *[Decisão 2026-12-30]*.
- **Combinado:** As operações do módulo respondem dentro dos limites abaixo, nas condições
  de medição definidas.
  - **Volume de referência:** 10 empresas com 100.000 pessoas cada (1.000.000 no total),
    cada pessoa com até 3 papéis, 3 endereços e 3 contatos, e 10% delas excluídas.
  - **Limites** (percentil 95, isto é, 95% das medições ficam dentro do limite):
    - listagem e busca, com qualquer filtro e em qualquer página: até 500 ms;
    - consulta de uma pessoa: até 300 ms;
    - cadastro, alteração, exclusão, restauração e exclusão definitiva: até 500 ms.
  - **Condições de medição:** tempo de resposta da API, sem a rede e sem o frontend; no
    mínimo 100 medições por operação; um usuário por vez, sem carga simultânea; no
    ambiente local de desenvolvimento.
  - **Quando é medido:** ao fim da Etapa 06 e na Etapa 09, por um teste de desempenho
    automatizado sobre uma base gerada com o volume de referência. Não faz parte do build.
  - **Fora deste requisito:** o tempo de exibição no frontend, a rede, a carga com vários
    usuários simultâneos e o ambiente de produção.
- **Problema evitado:** as telas do cadastro lentas quando a base cresce
  *[Decisão 2026-12-30]*.

### 🟢 Verificações — Aceita

- 🟢 **CA-452**
  - **Dada** a base com o volume de referência,
  - **quando** um usuário de uma das empresas abre a listagem sem busca e sem filtros, na
    página 1 e na última página,
  - **então** 95% das respostas da API chegam em até 500 ms.
- 🟢 **CA-453**
  - **Dada** a base com o volume de referência,
  - **quando** um usuário busca "silva" com o filtro de situação "Todas (ativas e
    bloqueadas)" e o filtro de papel "Cliente", na página 1 e na última página,
  - **então** 95% das respostas da API chegam em até 500 ms.
- 🟢 **CA-454**
  - **Dada** a base com o volume de referência e uma pessoa com 3 papéis, 3 endereços e
    3 contatos,
  - **quando** ela é consultada,
  - **então** 95% das respostas da API chegam em até 300 ms.
- 🟢 **CA-455**
  - **Dada** a base com o volume de referência,
  - **quando** uma pessoa com 1 papel, 1 endereço e 1 contato é cadastrada ou alterada,
  - **então** 95% das respostas da API chegam em até 500 ms.
- 🟢 **CA-456**
  - **Dada** a base com o volume de referência e uma pessoa vendedora sem clientes
    vinculados em atividade,
  - **quando** ela é excluída, restaurada ou excluída definitivamente,
  - **então** 95% das respostas da API chegam em até 500 ms.

---

## 6. Fora do escopo e evoluções futuras

### Fora do escopo

- Controle de acesso e permissões dos usuários do ERP (DECISÃO-03).
- Os demais módulos do ERP, como Produtos, Vendas e Financeiro. Os pontos que
  dependem deles estão nas questões em aberto (seção 7).
- A integração com outros módulos ([ADR 0002](../adr/0002-monolito-modular.md), seção 5).

### Possibilidades de evolução futura

Melhorias identificadas durante o levantamento, que não impedem o escopo atual:

- Unificar a isenção de inscrição estadual (RN-05) e o indicador de contribuinte (RN-10) num
  único indicador de situação fiscal, evitando combinações contraditórias.
- Separar RG e inscrição estadual (RN-04), para atender a pessoa física com inscrição
  estadual, como o produtor rural.
- Validar o formato do RG e da inscrição estadual (esta, conforme o estado).
- Validar o formato do celular e do telefone.
- Validar os dígitos verificadores do CPF e do CNPJ (RN-14).
- Aceitar o CNPJ alfanumérico (RN-14).
- Situação própria (ativo/inativo) para os papéis Cliente, Fornecedor, Transportadora e
  Colaborador (RN-15), sem compromisso de implementação.
- Validar o formato da chave PIX do fornecedor (RN-17).
- Validar o formato do site de rastreio da transportadora (RN-19).
- Unificar o contato responsável da transportadora (RN-19) com os contatos da Pessoa
  (RN-23), sem compromisso de implementação.
- Atender endereços no exterior (RN-21), sem compromisso de implementação.
- Verificar a coerência entre cidade, UF e código IBGE do endereço (RN-21), sem compromisso
  de implementação.
- Exigir pelo menos um meio de contato (e-mail, telefone ou celular) em cada contato
  (RN-23), sem compromisso de implementação.
- Exibir na listagem um identificador ou código da pessoa (RF-04), sem compromisso de
  implementação.
- Exibir na listagem os papéis exercidos por cada pessoa (RF-04), sem compromisso de
  implementação.
- Buscar palavra por palavra, de modo que "Maria Silva" encontre "Maria da Silva" (RF-06),
  sem compromisso de implementação.
- Anonimizar a pessoa como alternativa à exclusão definitiva quando houver operações
  registradas (RNF-02 e QUESTÃO-09), sem compromisso de implementação.
- Exportar os dados de uma pessoa, para atender à portabilidade (LGPD, art. 18, V)
  (RNF-02), sem compromisso de implementação.
- Guardar o histórico de alterações de cada pessoa, com quem alterou e quando (RNF-02), sem
  compromisso de implementação.
- Medir o desempenho com vários usuários simultâneos, num teste de carga (RNF-04), sem
  compromisso de implementação.

---

## 7. Questões em aberto

**QUESTÃO-01 — Usuário em uma ou várias empresas** · Resolvida em 2026-12-25 \
O usuário pertence a uma única empresa ou pode ter vínculo com várias? \
*Resposta:* a uma única empresa; quem trabalha para duas empresas tem um usuário em cada
uma, e não há troca de empresa ([ADR 0003](../adr/0003-multi-tenancy.md), seção 2.1).

**QUESTÃO-02 — Unicidade do CPF/CNPJ** · Resolvida em 2026-12-10 \
O mesmo CPF ou CNPJ pode se repetir dentro da mesma empresa? \
*Resposta:* não, quando informado (RN-14).

**QUESTÃO-03 — Modelo de endereço** · Resolvida em 2026-12-12 \
Campos de endereço na própria Pessoa, uma lista de endereços, ou ambos? \
*Resposta:* uma lista de endereços, com exatamente um principal quando houver endereços,
sem repetir os dados de endereço no cadastro geral (RN-21 e RN-22 · INV-03).

**QUESTÃO-04 — Itens ligados a outros módulos** \
Saldo devedor do cliente, acesso do colaborador e do cliente aos sistemas, e integração com
gateway de pagamento. A condição de pagamento padrão do cliente foi definida na RN-16. \
*Insumos para análise futura, sem aprovação como requisito* *[Referência]*: o acesso do
colaborador usa usuário obrigatório e único na empresa (sem registros excluídos e, na
alteração, sem o próprio registro), senha com no mínimo 6 caracteres e módulos liberados
(frente de caixa, mesas, monitor de preparo, expedição e gerente de operação). \
*Onde decidir:* nos módulos responsáveis pelo acesso e pelo Financeiro. A atividade 1.8
não criou requisito para esses itens: os dados de acesso ficam fora deste módulo
(DECISÃO-03).

**QUESTÃO-05 — Situação do vendedor e data de inativação** · Resolvida em 2026-12-15 \
Como a marcação "vendedor ativo" e a data de inativação se relacionam? Por exemplo: um
vendedor inativo precisa de data de inativação; um vendedor ativo pode ter essa data; uma
data futura inativa o vendedor só a partir dela. \
*Resposta:* resolvida pelo item Situação da RN-18.

**QUESTÃO-06 — Situação e retirada dos papéis** · Resolvida em 2026-12-15 \
Situação ativo/inativo do cliente, do fornecedor e do colaborador; condições para retirar
um papel (RN-15); efeito da inativação e da retirada do papel Vendedor sobre os clientes
vinculados (RN-16). \
*Resposta:*

- Condições para retirar um papel: RN-29 e QUESTÃO-10.
- Situação do cliente, do fornecedor e do colaborador: RN-15 (só o papel Vendedor tem
  situação própria).
- Efeito da inativação do vendedor e do bloqueio da pessoa vendedora sobre os clientes
  vinculados: RN-16 (novos vínculos exigem vendedor ativo e pessoa ativa; os existentes são
  preservados).
- Efeito da retirada do papel Vendedor e da exclusão da pessoa vendedora: RN-16, RN-26 e
  RN-29 (recusadas enquanto houver cliente vinculado em atividade); vínculos guardados:
  RN-16, RN-27 e RN-28.

**QUESTÃO-07 — Troca do tipo de pessoa com operações registradas** \
Quando existirem vendas, documentos fiscais ou movimentações financeiras ligados à pessoa,
a troca do tipo continua permitida? \
*Onde decidir:* nos módulos de Vendas, Fiscal e Financeiro.

**QUESTÃO-08 — Efeitos da pessoa bloqueada** \
O que uma pessoa bloqueada fica impedida de fazer em vendas, compras, financeiro e no
acesso aos sistemas? \
*Onde decidir:* nos módulos correspondentes; o acesso, junto com a QUESTÃO-04.

**QUESTÃO-09 — Exclusão de pessoa com operações registradas** \
Uma pessoa com vendas, documentos fiscais ou movimentações financeiras pode ser excluída,
logicamente ou definitivamente? \
*Onde decidir:* nos módulos de Vendas, Fiscal e Financeiro. A eliminação de dados pessoais
a pedido do titular (LGPD) segue o RNF-02; a anonimização como alternativa à exclusão
definitiva está nas evoluções futuras.

**QUESTÃO-10 — Retirada de papel com operações registradas** \
Um papel pode ser retirado quando houver vendas, compras ou movimentações financeiras
ligadas a ele? \
*Onde decidir:* nos módulos de Vendas, Compras e Financeiro.

**QUESTÃO-11 — Efeitos do vendedor inativo** \
O que um vendedor inativo fica impedido de fazer, por exemplo ser indicado em novas
vendas, receber comissões ou ter metas acompanhadas? Quando a pessoa está bloqueada e o
vendedor está ativo, o que prevalece? O efeito sobre os clientes vinculados não faz parte
desta questão (RN-16). \
*Onde decidir:* no módulo de Vendas, em conjunto com a QUESTÃO-08.

**QUESTÃO-12 — Apresentação de várias recusas na mesma operação** · Resolvida em
2026-12-29 \
Quando uma operação é recusada por mais de um motivo, o usuário recebe todos os motivos ou
só o primeiro? Em que ordem? \
*Resposta:* todos os motivos apurados na operação, um por campo, na ordem dos campos
destes requisitos (RN-24, "Várias recusas").

**QUESTÃO-13 — Quem pode ver o salário do colaborador** \
O salário é um dado confidencial (RN-20 e RNF-02). Quais usuários podem vê-lo e
alterá-lo? \
*Onde decidir:* no módulo de controle de acesso (DECISÃO-03).

**QUESTÃO-14 — Mais de um endereço marcado como principal no cadastro** · Resolvida em
2026-12-29 \
Quando o cadastro traz mais de um endereço marcado como principal, ele é recusado ou vale
o último marcado, como na troca da RN-22? \
*Resposta:* vale o último marcado, no cadastro e na edição (RN-22).

**QUESTÃO-15 — Texto "ISENTO" com a isenção desmarcada** · Resolvida em 2026-12-29 \
Com a isenção de inscrição estadual desmarcada (RN-05), o RG ou inscrição estadual pode
receber o texto "ISENTO" digitado, ou esse valor é recusado? \
*Resposta:* é recusado, no cadastro e na edição (RN-05).

---

## 8. Matriz de rastreabilidade

Liga cada requisito aos seus critérios de aceitação. Cada critério pertence a uma única
regra e aparece logo abaixo dela na seção 5. Total: 43 requisitos (10 RF, 29 RN e 4 RNF,
dos quais 3 RN também são INV) e 517 critérios.

### Seção 5.1 — Pessoa: dados comuns, pessoa física e pessoa jurídica

- **RN-01 · INV-01** — Tipo de pessoa: CA-01 a CA-03.
- **RN-02 · INV-02** — Nome ou razão social: CA-04 a CA-11.
- **RN-03** — Nome fantasia ou apelido: CA-12 a CA-16.
- **RN-04** — RG ou inscrição estadual: CA-17 a CA-21.
- **RN-05** — Isenção de inscrição estadual: CA-22 a CA-24, CA-511 a CA-513.
- **RN-06** — Data de nascimento ou fundação: CA-25 a CA-26, CA-470 a CA-473.
- **RN-07** — Dados de contato: CA-27 a CA-33, CA-40 a CA-42, CA-65 a CA-70, CA-131 a
  CA-133, CA-459 a CA-461, CA-495 a CA-502.
- **RN-08** — Foto: CA-34 a CA-36, CA-464 a CA-466.
- **RF-01** — Pré-visualização da foto: CA-37.
- **RN-09** — Observações: CA-38 a CA-39, CA-467 a CA-469.
- **RN-13** — Responsável: CA-54 a CA-57.
- **RN-10** — Indicador de contribuinte: CA-43 a CA-44, CA-503.
- **RN-11** — Consumidor final: CA-45 a CA-46.
- **RN-12** — Demais dados fiscais: CA-47 a CA-53.

### Seção 5.2 — Documento: CPF e CNPJ

- **RN-14** — Documento (CPF ou CNPJ): CA-58 a CA-64, CA-71 a CA-74, CA-265 a CA-270,
  CA-278 a CA-279, CA-457 a CA-458.
- **RF-02** — Consulta de CNPJ: CA-75 a CA-79, CA-494.

### Seção 5.3 — Papéis

- **RN-15** — Regra geral dos papéis: CA-80 a CA-83.
- **RN-16** — Papel Cliente: CA-84 a CA-95, CA-336 a CA-349, CA-514 a CA-517.
- **RN-17** — Papel Fornecedor: CA-96 a CA-109, CA-476.
- **RN-18** — Papel Vendedor: CA-110 a CA-130, CA-318 a CA-323, CA-328 a CA-331, CA-477 a
  CA-478, CA-482 a CA-489.
- **RN-19** — Papel Transportadora: CA-134 a CA-140, CA-479 a CA-480.
- **RN-20** — Papel Colaborador: CA-141 a CA-151, CA-481, CA-490 a CA-493.

### Seção 5.4 — Endereços e contatos

- **RN-21** — Endereços: CA-152 a CA-192.
- **RN-22 · INV-03** — Endereço principal: CA-193 a CA-203, CA-509 a CA-510.
- **RF-03** — Busca por CEP: CA-204 a CA-216.
- **RN-23** — Contatos: CA-217 a CA-249, CA-462 a CA-463.

### Seção 5.5 — Ciclo de vida

- **RN-24** — Cadastro e edição: CA-250 a CA-264, CA-271 a CA-277, CA-504 a CA-508.
- **RN-25** — Situação da Pessoa: CA-280 a CA-290, CA-332 a CA-335, CA-373.
- **RN-26** — Exclusão da Pessoa: CA-291 a CA-297, CA-353 a CA-354, CA-357, CA-361.
- **RN-27** — Restauração: CA-298 a CA-308, CA-324 a CA-327, CA-362 a CA-364, CA-366 a
  CA-367, CA-371.
- **RN-28** — Exclusão definitiva: CA-309 a CA-313, CA-365, CA-368 a CA-370, CA-372.
- **RN-29** — Retirada e reinclusão de papel: CA-314 a CA-317, CA-350 a CA-352,
  CA-355 a CA-356, CA-358 a CA-360.

### Seção 5.6 — Consultas

- **RF-04** — Listagem de pessoas: CA-374 a CA-382, CA-388 a CA-390.
- **RF-05** — Filtro por situação: CA-383 a CA-387.
- **RF-06** — Busca por texto: CA-391 a CA-405.
- **RF-07** — Filtro por papel: CA-406 a CA-414.
- **RF-08** — Paginação: CA-415 a CA-420.
- **RF-09** — Ordenação: CA-421 a CA-423.
- **RF-10** — Consulta de uma pessoa: CA-424 a CA-430, CA-474 a CA-475.

### Seção 5.7 — Requisitos não funcionais

- **RNF-01** — Isolamento dos dados entre empresas: CA-431 a CA-438.
- **RNF-02** — Proteção de dados pessoais: CA-439 a CA-443.
- **RNF-03** — Operações simultâneas: CA-444 a CA-451.
- **RNF-04** — Desempenho: CA-452 a CA-456.
