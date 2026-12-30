# Requisitos — Identidade

> **Status:** aprovado em 2026-12-27 (Etapa 05, atividade 5.2). \
> **Última atualização:** 2026-12-30.

**Índice**

1. [Visão](#1-visão)
2. [Fontes e convenções](#2-fontes-e-convenções)
3. [Glossário](#3-glossário)
4. [Decisões](#4-decisões)
5. [Requisitos](#5-requisitos)
6. [Fora do escopo e evoluções futuras](#6-fora-do-escopo-e-evoluções-futuras)
7. [Matriz de rastreabilidade](#7-matriz-de-rastreabilidade)

---

## 1. Visão

Permitir que os usuários de cada empresa entrem no ERP e que cada pedido seja atendido na
empresa do usuário, sem que quem faz o pedido possa escolher outra empresa.
*[Decisão 2026-12-27]*

Estes requisitos tratam das empresas usuárias do ERP, dos seus usuários, do login, da
renovação, da saída e dos comandos de administração. São a base sobre a qual todos os
módulos funcionam ([ADR 0003](../adr/0003-multi-tenancy.md), seções 1.4 e 2).

O usuário do ERP não se confunde com o acesso do colaborador ou do cliente a outros
sistemas da empresa, que fica fora destes requisitos (seção 6). *[Referência]*

---

## 2. Fontes e convenções

### Origem de cada regra

Toda regra registra a sua origem:

- **[Referência]** — regra de negócio levantada no material de referência de domínio.
- **[Decisão AAAA-MM-DD]** — decisão tomada neste projeto, com a data.

Várias regras reaproveitam as dos [requisitos do Cadastro de Pessoas](cadastro-pessoas.md),
citadas pelo identificador, como a RN-02 e a RN-14 daquele documento.

### Identificadores

Os identificadores destes requisitos levam o prefixo **ID**, para não se confundirem com
os do Cadastro de Pessoas:

- **RF-ID** — requisito funcional: o que o sistema faz.
- **RN-ID** — regra de negócio: uma política que o sistema aplica.
- **RNF-ID** — requisito não funcional: uma qualidade, como a segurança.
- **INV-ID** — invariante: uma regra que o domínio nunca pode violar.
- **CA-ID** — critério de aceitação: um exemplo verificável de uma regra.
- **DECISÃO-ID** — decisão tomada.

Uma regra de negócio que também é invariante recebe os dois identificadores, por exemplo
**RN-ID-06 · INV-ID-01**.

Os critérios de aceitação usam o formato **Dado / Quando / Então**. Nos exemplos, `␣`
representa um espaço em branco. "Com os demais dados válidos" significa um cadastro que
atende a todas as outras regras.

Cada regra segue o molde de leitura dos requisitos do Cadastro de Pessoas (seção 2 de
[`cadastro-pessoas.md`](cadastro-pessoas.md)): **para quê** a regra existe, o
**combinado** (a regra de negócio), as **verificações** (os critérios, com os recusados 🔴
antes dos aceitos 🟢) e o **problema evitado**. Não há **quem usa**: estas regras valem
para todos os usuários do ERP, sem um setor próprio. Cada resposta de para quê e problema
evitado traz a sua origem. *[Decisão 2026-12-30]*

---

## 3. Glossário

**Empresa (tenant)** *[Decisão 2026-12-27]* \
Empresa usuária do ERP, identificada pelo CNPJ, com dados isolados das demais. Não
confundir com uma pessoa jurídica do Cadastro de Pessoas.

**Usuário do ERP** *[Referência]* \
Quem entra no ERP. Pertence a uma única empresa.

**Sessão** *[Decisão 2026-12-27]* \
O período entre um login e o seu fim: o prazo de 12 horas, a saída ou o encerramento
forçado. O mesmo usuário pode ter várias sessões ao mesmo tempo.

**Token de acesso** *[Decisão 2026-12-27]* \
Credencial de curta duração, enviada em cada pedido, que identifica o usuário e a sua
empresa.

**Token de renovação** *[Decisão 2026-12-27]* \
Credencial de uso único que, enquanto a sessão vale, troca-se por um novo token de acesso
sem pedir a senha de novo.

**Origem** *[Decisão 2026-12-27]* \
O endereço de rede de quem faz o pedido.

**Comando de administração** *[Decisão 2026-12-27]* \
Operação sobre empresas e usuários executada pela própria Api no terminal, sem endpoint
HTTP.

---

## 4. Decisões

**DECISÃO-ID-01 — Login sem empresa escolhida** *[Decisão 2026-12-27]* \
O usuário entra só com o e-mail e a senha. A empresa vem do cadastro do usuário, e por
isso o e-mail é único no sistema (RN-ID-05 e RN-ID-06 · INV-ID-01;
[ADR 0003](../adr/0003-multi-tenancy.md), seção 2).

**DECISÃO-ID-02 — Cadastro por comandos de administração** *[Decisão 2026-12-27]* \
Enquanto não houver permissões, empresas e usuários são mantidos só por comandos de
administração, sem endpoint HTTP (RF-ID-04).

**DECISÃO-ID-03 — Permissões fora destes requisitos** *[Referência] [Decisão 2026-12-27]* \
Todo usuário ativo de uma empresa ativa tem o mesmo acesso. As permissões por perfil ficam
para um módulo próprio (DECISÃO-03 dos requisitos do Cadastro de Pessoas).

---

## 5. Requisitos

Todos os requisitos desta seção foram definidos na atividade 5.2 da Etapa 05.

### 5.1 Empresa

<hr style="margin: 18px 0;">
<h3 id="rn-id-01" style="margin: 18px 0;">RN-ID-01 — CNPJ da empresa</h3>
<hr style="margin: 18px 0;">

*[Decisão 2026-12-27]*

- **Para quê:** identificar cada empresa usuária do ERP de forma única *[Decisão
  2026-12-30]*.
- **Combinado:** Toda empresa tem um CNPJ, **obrigatório**, com as regras de forma da
  RN-14 dos requisitos do Cadastro de Pessoas.
  - **Normalização:** comparado e guardado sem a máscara (sem pontos, barra, hífen e
    espaços), depois da normalização da RN-02 daqueles requisitos. Vazio após a
    normalização é considerado não informado.
  - **Somente números**, com **exatamente 14 dígitos** e **no máximo 18 caracteres**,
    contados no valor com a máscara, depois da normalização.
  - **Unicidade:** único no sistema, entre todas as empresas, qualquer que seja a
    situação.
  - **Ordem das verificações:** obrigatório, somente números, quantidade de dígitos,
    tamanho e, por último, unicidade; é exibida a mensagem da primeira regra violada.
  - **Dígitos verificadores:** não são validados nesta versão, como na RN-14.
  - **CNPJ alfanumérico:** não é aceito nesta versão, como na RN-14.
- **Problema evitado:** a mesma empresa cadastrada duas vezes, com os dados e os usuários
  divididos entre os dois cadastros *[Decisão 2026-12-30]*.

### 🔴 Verificações — Recusada

- 🔴 **CA-ID-02**
  - **Dado** um cadastro de empresa,
  - **quando** o CNPJ não é informado ou contém só espaços,
  - **então** o cadastro é recusado com a mensagem de que o CNPJ é obrigatório.
- 🔴 **CA-ID-03**
  - **Dado** um cadastro de empresa,
  - **quando** o CNPJ é "12.345.678/0001-9" (13 dígitos),
  - **então** o cadastro é recusado com a mensagem de que o CNPJ deve ter 14 dígitos.
- 🔴 **CA-ID-04**
  - **Dado** um cadastro de empresa,
  - **quando** o CNPJ é "123456780001951" (15 dígitos),
  - **então** o cadastro é recusado com a mensagem de que o CNPJ deve ter 14 dígitos.
- 🔴 **CA-ID-05**
  - **Dado** um cadastro de empresa,
  - **quando** o CNPJ é "12.ABC.345/01DE-35",
  - **então** o cadastro é recusado com a mensagem de que o CNPJ deve conter somente
    números.
- 🔴 **CA-ID-06**
  - **Dado** um cadastro de empresa,
  - **quando** o CNPJ é "12..345.678/0001-95" (19 caracteres e 14 dígitos),
  - **então** o cadastro é recusado com a mensagem de que o CNPJ tem no máximo 18
    caracteres.
- 🔴 **CA-ID-09**
  - **Dada** uma empresa ativa com o CNPJ "12345678000195",
  - **quando** outra empresa é cadastrada com "12.345.678/0001-95",
  - **então** o cadastro é recusado com a mensagem de que o CNPJ já está cadastrado.
- 🔴 **CA-ID-10**
  - **Dada** uma empresa cancelada com o CNPJ "12345678000195",
  - **quando** outra empresa é cadastrada com o mesmo CNPJ,
  - **então** o cadastro é recusado com a mensagem de que o CNPJ já está cadastrado.
- 🔴 **CA-ID-11**
  - **Dada** uma empresa com o CNPJ "12345678000195",
  - **quando** outra empresa é cadastrada com "12..345.678/0001-95" (19 caracteres),
  - **então** o cadastro é recusado com a mensagem de que o CNPJ tem no máximo 18
    caracteres, e não com a de CNPJ já cadastrado.

### 🟢 Verificações — Aceita

- 🟢 **CA-ID-01**
  - **Dado** um cadastro de empresa com os demais dados válidos,
  - **quando** o CNPJ é "12.345.678/0001-95",
  - **então** a empresa é cadastrada com o CNPJ "12345678000195".
- 🟢 **CA-ID-07**
  - **Dado** um cadastro de empresa com os demais dados válidos,
  - **quando** o CNPJ é "␣12.345.678/0001-95␣" (20 caracteres informados e 18 após a
    normalização),
  - **então** a empresa é cadastrada com o CNPJ "12345678000195".
- 🟢 **CA-ID-08**
  - **Dado** um cadastro de empresa com os demais dados válidos,
  - **quando** o CNPJ é "12.345.678/0001-90" (14 dígitos, com dígitos verificadores que
    não conferem),
  - **então** a empresa é cadastrada.

<hr style="margin: 18px 0;">
<h3 id="rn-id-02" style="margin: 18px 0;">RN-ID-02 — Razão social da empresa</h3>
<hr style="margin: 18px 0;">

*[Referência] [Decisão 2026-12-27]*

- **Para quê:** dar nome à empresa usuária *[Referência]*.
- **Combinado:** Razão social, **obrigatória**, com a normalização e o tamanho da RN-02
  dos requisitos do Cadastro de Pessoas: no mínimo 3 e no máximo 150 caracteres, contados
  após a normalização.
- **Problema evitado:** uma empresa reconhecida só pelo CNPJ nos comandos de
  administração *[Decisão 2026-12-30]*.

### 🔴 Verificações — Recusada

- 🔴 **CA-ID-13**
  - **Dado** um cadastro de empresa,
  - **quando** a razão social não é informada ou contém só espaços,
  - **então** o cadastro é recusado com a mensagem de que a razão social é
    obrigatória.
- 🔴 **CA-ID-14**
  - **Dado** um cadastro de empresa,
  - **quando** a razão social tem 2 caracteres ("AB"),
  - **então** o cadastro é recusado com a mensagem de que o mínimo é 3 caracteres.
- 🔴 **CA-ID-16**
  - **Dado** um cadastro de empresa,
  - **quando** a razão social tem 151 caracteres,
  - **então** o cadastro é recusado com a mensagem de que o máximo é 150 caracteres.

### 🟢 Verificações — Aceita

- 🟢 **CA-ID-12**
  - **Dado** um cadastro de empresa com os demais dados válidos,
  - **quando** a razão social tem 3 caracteres ("ABC"),
  - **então** a empresa é cadastrada.
- 🟢 **CA-ID-15**
  - **Dado** um cadastro de empresa com os demais dados válidos,
  - **quando** a razão social tem 150 caracteres,
  - **então** a empresa é cadastrada.
- 🟢 **CA-ID-17**
  - **Dado** um cadastro de empresa com os demais dados válidos,
  - **quando** a razão social é "␣␣Padaria␣␣␣Pão␣Quente␣␣",
  - **então** a empresa é cadastrada com a razão social "Padaria Pão Quente".

<hr style="margin: 18px 0;">
<h3 id="rn-id-03" style="margin: 18px 0;">RN-ID-03 — Situação da empresa</h3>
<hr style="margin: 18px 0;">

*[Referência] [Decisão 2026-12-27]*

- **Para quê:** impedir o acesso dos usuários de uma empresa sem apagar os dados dela
  *[Referência]*.
- **Combinado:** Toda empresa tem uma situação: **ativa**, **suspensa** ou **cancelada**.
  A empresa nasce ativa. Só a empresa ativa permite o acesso dos seus usuários (ADR 0003,
  seção 2.3); o efeito no login e na renovação está nas seções 5.3 e 5.4. As mudanças de
  situação estão na seção 5.5.
- **Problema evitado:** os usuários de uma empresa suspensa ou cancelada continuarem
  entrando no ERP *[Referência]*.

### 🟢 Verificações — Aceita

- 🟢 **CA-ID-18**
  - **Dado** um cadastro de empresa com os dados válidos,
  - **quando** ele é aceito,
  - **então** a empresa fica com a situação ativa.

### 5.2 Usuário

<hr style="margin: 18px 0;">
<h3 id="rn-id-04" style="margin: 18px 0;">RN-ID-04 — Nome do usuário</h3>
<hr style="margin: 18px 0;">

*[Decisão 2026-12-27]*

- **Para quê:** reconhecer o usuário pelo nome, e não só pelo e-mail *[Decisão
  2026-12-30]*.
- **Combinado:** Nome, **obrigatório**, com a normalização e o tamanho da RN-02 dos
  requisitos do Cadastro de Pessoas: no mínimo 3 e no máximo 150 caracteres, contados
  após a normalização.
- **Problema evitado:** usuários difíceis de distinguir nos comandos de administração
  *[Decisão 2026-12-30]*.

### 🔴 Verificações — Recusada

- 🔴 **CA-ID-20**
  - **Dado** um cadastro de usuário,
  - **quando** o nome não é informado ou contém só espaços,
  - **então** o cadastro é recusado com a mensagem de que o nome é obrigatório.
- 🔴 **CA-ID-21**
  - **Dado** um cadastro de usuário,
  - **quando** o nome tem 2 caracteres ("Jo"),
  - **então** o cadastro é recusado com a mensagem de que o mínimo é 3 caracteres.
- 🔴 **CA-ID-23**
  - **Dado** um cadastro de usuário,
  - **quando** o nome tem 151 caracteres,
  - **então** o cadastro é recusado com a mensagem de que o máximo é 150 caracteres.

### 🟢 Verificações — Aceita

- 🟢 **CA-ID-19**
  - **Dado** um cadastro de usuário com os demais dados válidos,
  - **quando** o nome tem 3 caracteres ("Ana"),
  - **então** o usuário é cadastrado.
- 🟢 **CA-ID-22**
  - **Dado** um cadastro de usuário com os demais dados válidos,
  - **quando** o nome tem 150 caracteres,
  - **então** o usuário é cadastrado.
- 🟢 **CA-ID-24**
  - **Dado** um cadastro de usuário com os demais dados válidos,
  - **quando** o nome é "␣␣Maria␣␣␣Silva␣␣",
  - **então** o usuário é cadastrado com o nome "Maria Silva".

<hr style="margin: 18px 0;">
<h3 id="rn-id-05" style="margin: 18px 0;">RN-ID-05 — E-mail de login</h3>
<hr style="margin: 18px 0;">

*[Referência] [Decisão 2026-12-27]*

- **Para quê:** identificar o usuário no login *[Referência]*.
- **Combinado:** O usuário entra com o e-mail, **obrigatório**, com a normalização, o
  formato e o tamanho do e-mail da RN-07 dos requisitos do Cadastro de Pessoas: no máximo
  80 caracteres, guardado como informado após a normalização.
  - **Unicidade:** único no sistema, entre os usuários de todas as empresas, qualquer que
    seja a situação. A comparação ignora a diferença entre maiúsculas e minúsculas.
  - **Consequência:** quem trabalha em duas empresas tem um usuário em cada uma, com
    e-mails diferentes.
- **Problema evitado:** dois usuários com o mesmo e-mail, sem saber qual deles entra nem
  em qual empresa (DECISÃO-ID-01) *[Decisão 2026-12-30]*.

### 🔴 Verificações — Recusada

- 🔴 **CA-ID-28**
  - **Dado** um cadastro de usuário,
  - **quando** o e-mail tem 81 caracteres,
  - **então** o cadastro é recusado com a mensagem de que o máximo é 80 caracteres.
- 🔴 **CA-ID-29**
  - **Dado** um cadastro de usuário,
  - **quando** o e-mail não é informado ou contém só espaços,
  - **então** o cadastro é recusado com a mensagem de que o e-mail é obrigatório.
- 🔴 **CA-ID-30**
  - **Dado** um cadastro de usuário,
  - **quando** o e-mail está fora do formato (por exemplo, "ana.empresa.com",
    "ana@x@empresa.com", "@empresa.com", "ana@empresa", "ana@.empresa.com",
    "ana@empresa.com." ou "ana␣silva@empresa.com"),
  - **então** o cadastro é recusado com a mensagem de que o e-mail é inválido.
- 🔴 **CA-ID-31**
  - **Dado** um usuário com o e-mail "ana@empresa.com" na empresa A,
  - **quando** outro usuário é cadastrado na empresa A com o mesmo e-mail,
  - **então** o cadastro é recusado com a mensagem de que o e-mail já está cadastrado.
- 🔴 **CA-ID-32**
  - **Dado** um usuário com o e-mail "ana@empresa.com" na empresa A,
  - **quando** um usuário é cadastrado na empresa B com "Ana@Empresa.com",
  - **então** o cadastro é recusado com a mensagem de que o e-mail já está cadastrado.
- 🔴 **CA-ID-33**
  - **Dado** um usuário bloqueado com o e-mail "ana@empresa.com",
  - **quando** outro usuário é cadastrado com o mesmo e-mail,
  - **então** o cadastro é recusado com a mensagem de que o e-mail já está cadastrado.

### 🟢 Verificações — Aceita

- 🟢 **CA-ID-25**
  - **Dado** um cadastro de usuário com os demais dados válidos,
  - **quando** o e-mail é "␣ana@empresa.com␣",
  - **então** o usuário é cadastrado com o e-mail "ana@empresa.com".
- 🟢 **CA-ID-26**
  - **Dado** um cadastro de usuário com os demais dados válidos,
  - **quando** o e-mail é "Ana.Silva@Empresa.com.br",
  - **então** o usuário é cadastrado com o e-mail guardado exatamente assim.
- 🟢 **CA-ID-27**
  - **Dado** um cadastro de usuário com os demais dados válidos,
  - **quando** o e-mail tem 80 caracteres,
  - **então** o usuário é cadastrado.

<hr style="margin: 18px 0;">
<h3 id="rn-id-06" style="margin: 18px 0;">RN-ID-06 · INV-ID-01 — Empresa do usuário</h3>
<hr style="margin: 18px 0;">

*[Referência] [Decisão 2026-12-27]*

- **Para quê:** saber em que empresa cada pedido do usuário é atendido *[Referência]*.
- **Combinado:** Todo usuário pertence a exatamente uma empresa existente, informada no
  cadastro (ADR 0003, seção 2.1). Nenhuma operação troca a empresa de um usuário.
- **Problema evitado:** o usuário passar para outra empresa e ver os dados dela *[Decisão
  2026-12-30]*.

### 🔴 Verificações — Recusada

- 🔴 **CA-ID-34**
  - **Dado** um cadastro de usuário com os demais dados válidos,
  - **quando** a empresa não é informada,
  - **então** o cadastro é recusado com a mensagem de que a empresa é obrigatória.
- 🔴 **CA-ID-35**
  - **Dado** um cadastro de usuário com os demais dados válidos,
  - **quando** a empresa informada não existe,
  - **então** o cadastro é recusado com a mensagem de que a empresa não foi encontrada.

### 🟢 Verificações — Aceita

- 🟢 **CA-ID-36**
  - **Dado** um cadastro de usuário com os dados válidos na empresa A,
  - **quando** ele é aceito,
  - **então** o usuário pertence à empresa A.

<hr style="margin: 18px 0;">
<h3 id="rn-id-07" style="margin: 18px 0;">RN-ID-07 — Senha</h3>
<hr style="margin: 18px 0;">

*[Decisão 2026-12-27]*

- **Para quê:** confirmar que quem entra é o dono do e-mail *[Decisão 2026-12-30]*.
- **Combinado:** Senha **obrigatória**, de **no mínimo 15 e no máximo 128 caracteres**.
  - **Sem normalização:** a senha é usada exatamente como digitada; espaços, acentos e
    demais caracteres contam no tamanho. Uma senha só de espaços é considerada não
    informada.
  - **Contagem:** cada caractere Unicode (ponto de código) conta como um, inclusive os
    emojis.
  - **Sem regras de composição:** não se exige maiúscula, número nem símbolo.
  - **Sem troca periódica obrigatória.**
  - A senha nunca é exibida nem devolvida pelo sistema.
- **Problema evitado:** uma senha curta, fácil de adivinhar *[Decisão 2026-12-30]*.

### 🔴 Verificações — Recusada

- 🔴 **CA-ID-38**
  - **Dado** um cadastro de usuário,
  - **quando** a senha tem 14 caracteres,
  - **então** o cadastro é recusado com a mensagem de que o mínimo é 15 caracteres.
- 🔴 **CA-ID-40**
  - **Dado** um cadastro de usuário,
  - **quando** a senha tem 129 caracteres,
  - **então** o cadastro é recusado com a mensagem de que o máximo é 128 caracteres.
- 🔴 **CA-ID-41**
  - **Dado** um cadastro de usuário,
  - **quando** a senha não é informada ou contém só espaços,
  - **então** o cadastro é recusado com a mensagem de que a senha é obrigatória.

### 🟢 Verificações — Aceita

- 🟢 **CA-ID-37**
  - **Dado** um cadastro de usuário com os demais dados válidos,
  - **quando** a senha tem 15 caracteres,
  - **então** o usuário é cadastrado.
- 🟢 **CA-ID-39**
  - **Dado** um cadastro de usuário com os demais dados válidos,
  - **quando** a senha tem 128 caracteres,
  - **então** o usuário é cadastrado.
- 🟢 **CA-ID-42**
  - **Dado** um cadastro de usuário com os demais dados válidos,
  - **quando** a senha tem 13 caracteres entre um espaço no início e outro no fim (15 no
    total),
  - **então** o usuário é cadastrado.
- 🟢 **CA-ID-43**
  - **Dado** um cadastro de usuário com os demais dados válidos,
  - **quando** a senha é "cavalo bateria grampo" (só letras minúsculas e espaços),
  - **então** o usuário é cadastrado.
- 🟢 **CA-ID-107**
  - **Dado** um cadastro de usuário com os demais dados válidos,
  - **quando** a senha tem 15 caracteres, dos quais 3 são emojis (por exemplo,
    "🌵🌵🌵" seguido de 12 letras),
  - **então** o usuário é cadastrado.

<hr style="margin: 18px 0;">
<h3 id="rn-id-08" style="margin: 18px 0;">RN-ID-08 — Situação do usuário</h3>
<hr style="margin: 18px 0;">

*[Decisão 2026-12-27]*

- **Para quê:** impedir o acesso de um usuário sem apagar o seu cadastro *[Decisão
  2026-12-30]*.
- **Combinado:** Todo usuário tem uma situação: **ativo** ou **bloqueado**. O usuário nasce
  ativo. Só o usuário ativo tem acesso (ADR 0003, seção 2.3); o efeito no login e na
  renovação está nas seções 5.3 e 5.4. As mudanças de situação estão na seção 5.5.
- **Problema evitado:** quem saiu da empresa continuar entrando no ERP *[Decisão
  2026-12-30]*.

### 🟢 Verificações — Aceita

- 🟢 **CA-ID-44**
  - **Dado** um cadastro de usuário com os dados válidos,
  - **quando** ele é aceito,
  - **então** o usuário fica com a situação ativo.

### 5.3 Login

<hr style="margin: 18px 0;">
<h3 id="rf-id-01" style="margin: 18px 0;">RF-ID-01 — Login</h3>
<hr style="margin: 18px 0;">

*[Referência] [Decisão 2026-12-27]*

- **Para quê:** entrar no ERP com o e-mail e a senha *[Referência]*.
- **Combinado:** O usuário entra informando o e-mail e a senha. O login é feito sem token
  e sem empresa escolhida pelo cliente: a empresa é a do usuário (RN-ID-06 · INV-ID-01).
  - **E-mail:** normalizado e comparado como na RN-ID-05 (sem os espaços das pontas e sem
    diferença de maiúsculas e minúsculas).
  - **Senha:** comparada exatamente como digitada (RN-ID-07).
  - **Ordem das verificações:** campos obrigatórios; e-mail e senha (RN-ID-09); situação
    da empresa; situação do usuário (RN-ID-10). É exibida a mensagem da primeira
    verificação que falhar.
  - **Aceito:** emite o token de acesso, com a empresa do usuário, e o token de
    renovação. Devolve os dois tokens, o prazo do token de acesso, o nome do usuário e a
    razão social da empresa.
  - **Recusado:** nenhum token é emitido.
- **Problema evitado:** as telas do ERP abertas sem login *[Referência]*.

### 🔴 Verificações — Recusada

- 🔴 **CA-ID-47**
  - **Dada** uma tentativa de login,
  - **quando** o e-mail não é informado ou contém só espaços,
  - **então** o login é recusado com a mensagem de que o e-mail é obrigatório, e
    nenhum token é emitido.
- 🔴 **CA-ID-48**
  - **Dada** uma tentativa de login,
  - **quando** a senha não é informada ou contém só espaços,
  - **então** o login é recusado com a mensagem de que a senha é obrigatória, e nenhum
    token é emitido.

### 🟢 Verificações — Aceita

- 🟢 **CA-ID-45**
  - **Dado** um usuário ativo da empresa ativa A, com o e-mail "ana@empresa.com" e a
    senha "cavalo bateria grampo",
  - **quando** o login é feito com esses dados,
  - **então** ele é aceito, o token de acesso traz a empresa A, e a resposta traz o
    token de renovação, o prazo do token de acesso, o nome do usuário e a razão social
    da empresa A.
- 🟢 **CA-ID-46**
  - **Dado** o usuário do CA-ID-45,
  - **quando** o login é feito com o e-mail "␣Ana@Empresa.com␣" e a senha correta,
  - **então** ele é aceito.

<hr style="margin: 18px 0;">
<h3 id="rn-id-09" style="margin: 18px 0;">RN-ID-09 — Credenciais inválidas</h3>
<hr style="margin: 18px 0;">

*[Referência] [Decisão 2026-12-27]*

- **Para quê:** recusar o login com a mesma mensagem, sem dizer se errou o e-mail ou a
  senha *[Referência]*.
- **Combinado:** Quando o e-mail não corresponde a nenhum usuário, ou a senha não confere,
  o login é recusado com a mesma resposta: a mensagem "E-mail ou senha inválidos." e o
  mesmo código.
  - A resposta não revela qual dos dois está errado, nem se o e-mail está cadastrado.
  - A demora da resposta também não revela: a recusa por e-mail inexistente leva o mesmo
    tempo da recusa por senha errada, dentro da variação normal do sistema.
  - Com a senha errada, a situação da empresa e a do usuário não são reveladas.
- **Problema evitado:** alguém descobrir, pela mensagem ou pela demora, quais e-mails
  estão cadastrados *[Decisão 2026-12-30]*.

### 🔴 Verificações — Recusada

- 🔴 **CA-ID-49**
  - **Dado** o usuário do CA-ID-45,
  - **quando** o login é feito com a senha "cavalo bateria grampa",
  - **então** ele é recusado com a mensagem "E-mail ou senha inválidos.", e nenhum
    token é emitido.
- 🔴 **CA-ID-50**
  - **Dado** o usuário do CA-ID-45,
  - **quando** o login é feito com a senha "Cavalo Bateria Grampo" (só a diferença de
    maiúsculas),
  - **então** ele é recusado com a mensagem "E-mail ou senha inválidos.".
- 🔴 **CA-ID-51**
  - **Dado** o usuário do CA-ID-45,
  - **quando** o login é feito com a senha "cavalo bateria grampo␣" (um espaço a mais
    no fim),
  - **então** ele é recusado com a mensagem "E-mail ou senha inválidos.".
- 🔴 **CA-ID-52**
  - **Dado** que nenhum usuário tem o e-mail "outro@empresa.com",
  - **quando** o login é feito com esse e-mail,
  - **então** ele é recusado com a mesma mensagem e o mesmo código do CA-ID-49, e
    nenhum token é emitido.
- 🔴 **CA-ID-53**
  - **Dado** que nenhum usuário tem o e-mail "outro@empresa.com",
  - **quando** o login é feito com esse e-mail,
  - **então** a senha informada também passa pela conferência de senha, como no
    CA-ID-49, para que a demora não revele a inexistência do e-mail.
- 🔴 **CA-ID-54**
  - **Dado** um usuário bloqueado da empresa suspensa B,
  - **quando** o login é feito com a senha errada,
  - **então** ele é recusado com a mensagem "E-mail ou senha inválidos.", e não com a
    da situação da empresa ou do usuário.

<hr style="margin: 18px 0;">
<h3 id="rn-id-10" style="margin: 18px 0;">RN-ID-10 — Acesso impedido</h3>
<hr style="margin: 18px 0;">

*[Referência] [Decisão 2026-12-27]*

- **Para quê:** impedir a entrada de quem acerta o e-mail e a senha, mas tem a empresa ou
  o usuário sem acesso *[Referência]*.
- **Combinado:** Com o e-mail e a senha corretos, o login é recusado quando a empresa não
  está ativa ou o usuário não está ativo (ADR 0003, seção 2.3), com uma mensagem própria.
  A situação da empresa é verificada antes da do usuário.
  - **Empresa suspensa:** "O acesso da empresa está suspenso."
  - **Empresa cancelada:** "O acesso da empresa foi cancelado."
  - **Usuário bloqueado:** "O usuário está bloqueado."
- **Problema evitado:** o usuário com a senha certa sem saber por que não consegue entrar
  *[Decisão 2026-12-30]*.

### 🔴 Verificações — Recusada

- 🔴 **CA-ID-55**
  - **Dado** um usuário ativo da empresa suspensa B,
  - **quando** o login é feito com o e-mail e a senha corretos,
  - **então** ele é recusado com a mensagem "O acesso da empresa está suspenso.", e
    nenhum token é emitido.
- 🔴 **CA-ID-56**
  - **Dado** um usuário ativo da empresa cancelada C,
  - **quando** o login é feito com o e-mail e a senha corretos,
  - **então** ele é recusado com a mensagem "O acesso da empresa foi cancelado.", e
    nenhum token é emitido.
- 🔴 **CA-ID-57**
  - **Dado** um usuário bloqueado da empresa ativa A,
  - **quando** o login é feito com o e-mail e a senha corretos,
  - **então** ele é recusado com a mensagem "O usuário está bloqueado.", e nenhum
    token é emitido.
- 🔴 **CA-ID-58**
  - **Dado** um usuário bloqueado da empresa suspensa B,
  - **quando** o login é feito com o e-mail e a senha corretos,
  - **então** ele é recusado com a mensagem "O acesso da empresa está suspenso.".

<hr style="margin: 18px 0;">
<h3 id="rnf-id-01" style="margin: 18px 0;">RNF-ID-01 — Limite de tentativas de login</h3>
<hr style="margin: 18px 0;">

*[Decisão 2026-12-27]*

- **Para quê:** dificultar a tentativa de adivinhar senhas *[Decisão 2026-12-30]*.
- **Combinado:** Cada origem (endereço de rede de quem chama) faz no máximo 10 tentativas
  de login por minuto, aceitas ou recusadas. A partir da 11.ª no mesmo minuto, a
  tentativa é recusada com a mensagem "Muitas tentativas. Aguarde um minuto e tente
  novamente.", sem conferir o e-mail nem a senha. Nenhuma conta é bloqueada por
  tentativas erradas.
- **Problema evitado:** milhares de senhas testadas por minuto, ou a conta de outra pessoa
  bloqueada de propósito com senhas erradas *[Decisão 2026-12-30]*.

### 🔴 Verificações — Recusada

- 🔴 **CA-ID-59**
  - **Dadas** 10 tentativas de login da origem X no mesmo minuto,
  - **quando** a 11.ª é feita nesse minuto, mesmo com o e-mail e a senha corretos,
  - **então** ela é recusada com a mensagem "Muitas tentativas. Aguarde um minuto e
    tente novamente.", e nenhum token é emitido.

### 🟢 Verificações — Aceita

- 🟢 **CA-ID-60**
  - **Dadas** 10 tentativas de login da origem X,
  - **quando** uma nova tentativa com o e-mail e a senha corretos é feita depois de
    passado o minuto,
  - **então** ela é aceita.
- 🟢 **CA-ID-61**
  - **Dadas** 10 tentativas de login da origem X no mesmo minuto,
  - **quando** uma tentativa com o e-mail e a senha corretos é feita da origem Y,
  - **então** ela é aceita.
- 🟢 **CA-ID-62**
  - **Dadas** 20 tentativas recusadas por senha errada para o usuário do CA-ID-45, feitas
    de origens diferentes,
  - **quando** o login é feito com a senha correta de uma origem dentro do limite,
  - **então** ele é aceito (a conta não é bloqueada).

### 5.4 Renovação e saída

<hr style="margin: 18px 0;">
<h3 id="rn-id-11" style="margin: 18px 0;">RN-ID-11 — Prazos da sessão</h3>
<hr style="margin: 18px 0;">

*[Decisão 2026-12-27]*

- **Para quê:** manter o usuário conectado durante o dia de trabalho, com um token de
  acesso de vida curta *[Decisão 2026-12-30]*.
- **Combinado:** Cada login abre uma sessão própria; o mesmo usuário pode ter várias
  sessões ao mesmo tempo.
  - **Token de acesso:** vale 15 minutos a partir da emissão, sem tolerância.
  - **Sessão:** vale enquanto não se completarem 12 horas desde o login. A renovação não
    estende esse prazo.
  - **Sem bloqueio imediato:** um token de acesso já emitido continua aceito até expirar,
    mesmo depois de a empresa ou o usuário serem impedidos, ou de a sessão ser encerrada
    (ADR 0003, seção 2.3).
- **Problema evitado:** um token roubado valer por muito tempo, ou uma sessão que nunca
  termina *[Decisão 2026-12-30]*.

### 🔴 Verificações — Recusada

- 🔴 **CA-ID-64**
  - **Dado** um token de acesso emitido às 8h00,
  - **quando** ele é usado às 8h15,
  - **então** a requisição é recusada com a resposta 401.
- 🔴 **CA-ID-66**
  - **Dado** um usuário que fez login às 8h00 e renovou a sessão a cada 15 minutos,
  - **quando** a renovação é pedida às 20h00,
  - **então** ela é recusada com a mensagem "Sessão encerrada. Entre novamente.", e
    nenhum token é emitido.

### 🟢 Verificações — Aceita

- 🟢 **CA-ID-63**
  - **Dado** um token de acesso emitido às 8h00,
  - **quando** ele é usado às 8h14,
  - **então** a requisição é aceita.
- 🟢 **CA-ID-65**
  - **Dado** um usuário que fez login às 8h00 e renovou a sessão a cada 15 minutos,
  - **quando** a renovação é pedida às 19h59,
  - **então** ela é aceita.
- 🟢 **CA-ID-67**
  - **Dado** um usuário que fez login e depois foi bloqueado,
  - **quando** o token de acesso emitido antes do bloqueio é usado antes de expirar,
  - **então** a requisição é aceita.

<hr style="margin: 18px 0;">
<h3 id="rf-id-02" style="margin: 18px 0;">RF-ID-02 — Renovação</h3>
<hr style="margin: 18px 0;">

*[Decisão 2026-12-27]*

- **Para quê:** trocar o token de acesso por um novo sem pedir a senha de novo *[Decisão
  2026-12-30]*.
- **Combinado:** O cliente envia o token de renovação da sessão, sem e-mail nem senha, e
  recebe tokens novos.
  - **Ordem das verificações:** o token de renovação (RN-ID-12 e RN-ID-13); a situação da
    empresa; a situação do usuário (RN-ID-10). É exibida a mensagem da primeira
    verificação que falhar.
  - **Aceita:** emite um novo token de acesso, com a empresa do usuário, e um novo token
    de renovação, que vale até o fim da mesma sessão. O token de renovação usado deixa de
    valer. A resposta tem o mesmo conteúdo da resposta do login aceito (RF-ID-01).
  - **Recusada:** nenhum token é emitido.
- **Problema evitado:** o usuário obrigado a digitar a senha a cada 15 minutos *[Decisão
  2026-12-30]*.

### 🟢 Verificações — Aceita

- 🟢 **CA-ID-68**
  - **Dado** um login aceito do usuário da empresa ativa A, com o token de renovação
    R1,
  - **quando** a renovação é pedida com R1,
  - **então** ela é aceita, o novo token de acesso traz a empresa A, e a resposta traz o
    novo token de renovação R2, o prazo do token de acesso, o nome do usuário e a
    razão social da empresa A.
- 🟢 **CA-ID-69**
  - **Dado** o token R1 já trocado por R2 numa renovação aceita,
  - **quando** a renovação é pedida com R2,
  - **então** ela é aceita.

<hr style="margin: 18px 0;">
<h3 id="rn-id-12" style="margin: 18px 0;">RN-ID-12 — Token de renovação reutilizado</h3>
<hr style="margin: 18px 0;">

*[Decisão 2026-12-27]*

- **Para quê:** perceber quando um token de renovação foi copiado e usado por outra
  pessoa *[Decisão 2026-12-30]*.
- **Combinado:** Um token de renovação vale para uma única renovação. Quando um token já
  trocado é apresentado de novo, a renovação é recusada e a sessão inteira é encerrada: o
  token de renovação vigente dessa sessão também deixa de valer. As outras sessões do
  usuário não mudam.
- **Problema evitado:** quem copiou o token continuar renovando a sessão do usuário
  *[Decisão 2026-12-30]*.

### 🔴 Verificações — Recusada

- 🔴 **CA-ID-70**
  - **Dado** o token R1 já trocado por R2,
  - **quando** a renovação é pedida de novo com R1,
  - **então** ela é recusada com a mensagem "Sessão encerrada. Entre novamente.", e
    nenhum token é emitido.
- 🔴 **CA-ID-71**
  - **Dado** o token R1 já trocado por R2 e apresentado de novo (CA-ID-70),
  - **quando** a renovação é pedida com R2,
  - **então** ela é recusada com a mensagem "Sessão encerrada. Entre novamente.".

### 🟢 Verificações — Aceita

- 🟢 **CA-ID-72**
  - **Dado** o token R1 já trocado por R2 e apresentado de novo, e outra sessão do mesmo
    usuário com o token S1,
  - **quando** a renovação é pedida com S1,
  - **então** ela é aceita.

<hr style="margin: 18px 0;">
<h3 id="rn-id-13" style="margin: 18px 0;">RN-ID-13 — Renovação recusada</h3>
<hr style="margin: 18px 0;">

*[Decisão 2026-12-27]*

- **Para quê:** dizer quando a sessão não pode mais ser renovada e é preciso entrar de
  novo *[Decisão 2026-12-30]*.
- **Combinado:** A renovação é recusada com a mensagem "Sessão encerrada. Entre
  novamente." quando o token de renovação não foi emitido pelo sistema, a sessão passou
  das 12 horas, o token já foi trocado (RN-ID-12) ou a sessão foi encerrada pela saída.
  Com o token válido, a renovação é recusada com as mensagens da RN-ID-10 quando a
  empresa não está ativa ou o usuário não está ativo.
- **Problema evitado:** a sessão vencida, encerrada ou de uma empresa ou usuário sem
  acesso continuar sendo renovada *[Decisão 2026-12-30]*.

### 🔴 Verificações — Recusada

- 🔴 **CA-ID-73**
  - **Dado** um valor que o sistema nunca emitiu como token de renovação,
  - **quando** a renovação é pedida com ele,
  - **então** ela é recusada com a mensagem "Sessão encerrada. Entre novamente.", e
    nenhum token é emitido.
- 🔴 **CA-ID-74**
  - **Dado** um usuário que fez login e cuja empresa foi suspensa depois,
  - **quando** a renovação é pedida com o token válido,
  - **então** ela é recusada com a mensagem "O acesso da empresa está suspenso.", e
    nenhum token é emitido.
- 🔴 **CA-ID-75**
  - **Dado** um usuário que fez login e cuja empresa foi cancelada depois,
  - **quando** a renovação é pedida com o token válido,
  - **então** ela é recusada com a mensagem "O acesso da empresa foi cancelado.", e
    nenhum token é emitido.
- 🔴 **CA-ID-76**
  - **Dado** um usuário que fez login e foi bloqueado depois,
  - **quando** a renovação é pedida com o token válido,
  - **então** ela é recusada com a mensagem "O usuário está bloqueado.", e nenhum
    token é emitido.

<hr style="margin: 18px 0;">
<h3 id="rf-id-03" style="margin: 18px 0;">RF-ID-03 — Saída</h3>
<hr style="margin: 18px 0;">

*[Decisão 2026-12-27]*

- **Para quê:** encerrar a sessão ao sair do ERP *[Decisão 2026-12-30]*.
- **Combinado:** O cliente envia o token de renovação da sessão, e a sessão é encerrada:
  o token de renovação deixa de valer. As outras sessões do usuário não mudam.
  - **Resposta:** sempre de sucesso, também quando o token não foi emitido pelo sistema,
    já expirou ou é de uma sessão já encerrada; nesses casos, nada muda.
  - O token de acesso já emitido continua aceito até expirar (RN-ID-11).
- **Problema evitado:** a sessão deixada aberta num computador compartilhado ser renovada
  por outra pessoa *[Decisão 2026-12-30]*.

### 🟢 Verificações — Aceita

- 🟢 **CA-ID-77**
  - **Dado** um login aceito com o token de renovação R1,
  - **quando** a saída é feita com R1,
  - **então** a resposta é de sucesso, e uma renovação pedida depois com R1 é
    recusada com a mensagem "Sessão encerrada. Entre novamente.".
- 🟢 **CA-ID-78**
  - **Dadas** duas sessões do mesmo usuário, com os tokens R1 e S1,
  - **quando** a saída é feita com R1,
  - **então** a renovação pedida com S1 é aceita.
- 🟢 **CA-ID-79**
  - **Dado** um valor que o sistema nunca emitiu, um token de renovação de uma sessão
    com mais de 12 horas ou o de uma sessão já encerrada,
  - **quando** a saída é feita com ele,
  - **então** a resposta é de sucesso, e nenhuma sessão muda.
- 🟢 **CA-ID-80**
  - **Dado** um usuário que fez a saída,
  - **quando** o token de acesso da sessão encerrada é usado antes de expirar,
  - **então** a requisição é aceita.

### 5.5 Comandos de administração

<hr style="margin: 18px 0;">
<h3 id="rf-id-04" style="margin: 18px 0;">RF-ID-04 — Comandos de administração</h3>
<hr style="margin: 18px 0;">

*[Decisão 2026-12-27]*

- **Para quê:** cadastrar e manter empresas e usuários enquanto não há permissões
  *[Decisão 2026-12-30]*.
- **Combinado:** Empresas e usuários são mantidos por comandos executados pela própria
  Api, sem endpoint HTTP, enquanto não houver permissões (DECISÃO-03 dos requisitos do
  Cadastro de Pessoas).
  - **Comandos:** cadastrar empresa; cadastrar usuário; suspender, reativar e cancelar
    empresa; bloquear e desbloquear usuário; redefinir a senha do usuário.
  - **Identificação:** a empresa é indicada pelo CNPJ, com a normalização da RN-ID-01, e
    o usuário, pelo e-mail, com a comparação da RN-ID-05.
  - **Aceito:** a operação é gravada, o comando exibe o resultado e encerra com sucesso. O
    cadastro de empresa exibe o identificador da empresa criada.
  - **Recusado:** nada é gravado, e o comando exibe a mensagem da regra violada e encerra
    com falha.
  - **Mensagens:** as das regras de cada dado (RN-ID-01 a RN-ID-08), além das desta
    seção. Empresa não cadastrada: "A empresa não foi encontrada."; usuário não
    cadastrado: "O usuário não foi encontrado.".
- **Problema evitado:** um endpoint que qualquer usuário pudesse chamar para criar
  empresas ou usuários *[Decisão 2026-12-30]*.

### 🔴 Verificações — Recusada

- 🔴 **CA-ID-82**
  - **Dada** uma empresa com o CNPJ "12345678000195",
  - **quando** o cadastro de empresa é executado com "12.345.678/0001-95",
  - **então** o comando exibe a mensagem de que o CNPJ já está cadastrado e encerra com
    falha, e nada é gravado.
- 🔴 **CA-ID-84**
  - **Dado** que nenhuma empresa tem o CNPJ "11222333000181",
  - **quando** o cadastro de usuário é executado com esse CNPJ,
  - **então** o comando exibe a mensagem "A empresa não foi encontrada." e encerra com
    falha, e nada é gravado.
- 🔴 **CA-ID-85**
  - **Dado** que nenhum usuário tem o e-mail "outro@empresa.com",
  - **quando** o bloqueio, o desbloqueio ou a redefinição de senha é executado com esse
    e-mail,
  - **então** o comando exibe a mensagem "O usuário não foi encontrado." e encerra com
    falha, e nada é gravado.

### 🟢 Verificações — Aceita

- 🟢 **CA-ID-81**
  - **Dado** um CNPJ ainda não cadastrado,
  - **quando** o cadastro de empresa é executado com esse CNPJ e uma razão social
    válida,
  - **então** a empresa é gravada com a situação ativa, e o comando exibe o
    identificador dela e encerra com sucesso.
- 🟢 **CA-ID-83**
  - **Dada** a empresa ativa com o CNPJ "12345678000195",
  - **quando** o cadastro de usuário é executado com esse CNPJ, um nome, um e-mail e uma
    senha válidos,
  - **então** o usuário é gravado na empresa com a situação ativo, e o comando
    encerra com sucesso.

<hr style="margin: 18px 0;">
<h3 id="rn-id-14" style="margin: 18px 0;">RN-ID-14 — Senha nos comandos</h3>
<hr style="margin: 18px 0;">

*[Decisão 2026-12-27]*

- **Para quê:** informar a senha sem que ela fique visível ou registrada *[Decisão
  2026-12-30]*.
- **Combinado:** Nos comandos de cadastro de usuário e de redefinição de senha, a senha é
  digitada no terminal, sem aparecer na tela, e repetida para confirmação. Ela nunca é
  aceita como argumento do comando nem aparece na saída.
- **Problema evitado:** a senha guardada no histórico do terminal ou na saída do comando,
  ou gravada com um erro de digitação *[Decisão 2026-12-30]*.

### 🔴 Verificações — Recusada

- 🔴 **CA-ID-87**
  - **Dado** o cadastro de usuário,
  - **quando** a senha e a confirmação são diferentes,
  - **então** o comando exibe a mensagem "As senhas não conferem." e encerra com falha,
    e nada é gravado.
- 🔴 **CA-ID-88**
  - **Dado** o cadastro de usuário ou a redefinição de senha,
  - **quando** a senha é informada como argumento do comando,
  - **então** o comando é recusado sem gravar nada e encerra com falha, e a senha não
    aparece na saída.

### 🟢 Verificações — Aceita

- 🟢 **CA-ID-86**
  - **Dado** o cadastro de usuário,
  - **quando** a senha é digitada e repetida igual,
  - **então** o cadastro segue, e a senha não aparece no terminal nem na saída do
    comando.

<hr style="margin: 18px 0;">
<h3 id="rn-id-15" style="margin: 18px 0;">RN-ID-15 — Mudança de situação da empresa</h3>
<hr style="margin: 18px 0;">

*[Decisão 2026-12-27]*

- **Para quê:** suspender, reativar ou encerrar de vez o acesso de uma empresa *[Decisão
  2026-12-30]*.
- **Combinado:** A empresa ativa pode ser suspensa, e a suspensa pode ser reativada. A
  ativa ou a suspensa pode ser cancelada. O cancelamento é definitivo: a empresa
  cancelada não muda mais de situação e não recebe usuários novos. A empresa suspensa
  recebe usuários novos. A mudança para a situação atual é recusada.
- **Problema evitado:** uma empresa cancelada reativada ou recebendo usuários por engano
  *[Decisão 2026-12-30]*.

### 🔴 Verificações — Recusada

- 🔴 **CA-ID-92**
  - **Dada** uma empresa cancelada,
  - **quando** a suspensão, a reativação ou o cancelamento é executado,
  - **então** o comando exibe a mensagem "A empresa está cancelada e não muda mais de
    situação." e encerra com falha, e nada muda.
- 🔴 **CA-ID-93**
  - **Dada** uma empresa suspensa,
  - **quando** a suspensão é executada,
  - **então** o comando exibe a mensagem "A empresa já está suspensa." e encerra com
    falha.
- 🔴 **CA-ID-94**
  - **Dada** uma empresa ativa,
  - **quando** a reativação é executada,
  - **então** o comando exibe a mensagem "A empresa já está ativa." e encerra com
    falha.
- 🔴 **CA-ID-96**
  - **Dada** uma empresa cancelada,
  - **quando** o cadastro de usuário é executado nela,
  - **então** o comando exibe a mensagem "A empresa está cancelada e não recebe
    usuários novos." e encerra com falha, e nada é gravado.

### 🟢 Verificações — Aceita

- 🟢 **CA-ID-89**
  - **Dada** uma empresa ativa,
  - **quando** a suspensão é executada,
  - **então** a empresa fica suspensa, e o comando encerra com sucesso.
- 🟢 **CA-ID-90**
  - **Dada** uma empresa suspensa,
  - **quando** a reativação é executada,
  - **então** a empresa fica ativa, e o comando encerra com sucesso.
- 🟢 **CA-ID-91**
  - **Dada** uma empresa ativa ou suspensa,
  - **quando** o cancelamento é executado,
  - **então** a empresa fica cancelada, e o comando encerra com sucesso.
- 🟢 **CA-ID-95**
  - **Dada** uma empresa suspensa,
  - **quando** o cadastro de usuário é executado nela com dados válidos,
  - **então** o usuário é gravado, e o comando encerra com sucesso.

<hr style="margin: 18px 0;">
<h3 id="rn-id-16" style="margin: 18px 0;">RN-ID-16 — Mudança de situação do usuário</h3>
<hr style="margin: 18px 0;">

*[Decisão 2026-12-27]*

- **Para quê:** retirar e devolver o acesso de um usuário, sem depender da situação da
  empresa *[Decisão 2026-12-30]*.
- **Combinado:** O usuário ativo pode ser bloqueado, e o bloqueado pode ser desbloqueado,
  em qualquer situação da empresa. A mudança para a situação atual é recusada. O bloqueio
  não encerra o token de acesso já emitido, que vale até expirar (RN-ID-11); a renovação
  seguinte é recusada (RN-ID-13).
- **Problema evitado:** um comando que termina com sucesso sem ter mudado nada *[Decisão
  2026-12-30]*.

### 🔴 Verificações — Recusada

- 🔴 **CA-ID-99**
  - **Dado** um usuário bloqueado,
  - **quando** o bloqueio é executado,
  - **então** o comando exibe a mensagem "O usuário já está bloqueado." e encerra com
    falha.
- 🔴 **CA-ID-100**
  - **Dado** um usuário ativo,
  - **quando** o desbloqueio é executado,
  - **então** o comando exibe a mensagem "O usuário já está ativo." e encerra com
    falha.

### 🟢 Verificações — Aceita

- 🟢 **CA-ID-97**
  - **Dado** um usuário ativo,
  - **quando** o bloqueio é executado,
  - **então** o usuário fica bloqueado, e o comando encerra com sucesso.
- 🟢 **CA-ID-98**
  - **Dado** um usuário bloqueado,
  - **quando** o desbloqueio é executado,
  - **então** o usuário fica ativo, e o comando encerra com sucesso.

<hr style="margin: 18px 0;">
<h3 id="rn-id-17" style="margin: 18px 0;">RN-ID-17 — Redefinição de senha</h3>
<hr style="margin: 18px 0;">

*[Decisão 2026-12-27]*

- **Para quê:** dar uma nova senha a quem esqueceu a sua ou a teve exposta *[Decisão
  2026-12-30]*.
- **Combinado:** A nova senha segue a RN-ID-07 e a RN-ID-14. A redefinição encerra todas
  as sessões do usuário; o token de acesso já emitido vale até expirar (RN-ID-11). Vale
  também para o usuário bloqueado, que continua bloqueado.
- **Problema evitado:** a senha antiga, talvez exposta, continuar valendo nas sessões já
  abertas *[Decisão 2026-12-30]*.

### 🔴 Verificações — Recusada

- 🔴 **CA-ID-102**
  - **Dado** o usuário do CA-ID-45 com a senha redefinida,
  - **quando** o login é feito com a senha anterior,
  - **então** ele é recusado com a mensagem "E-mail ou senha inválidos.".
- 🔴 **CA-ID-103**
  - **Dado** um usuário,
  - **quando** a redefinição é executada com uma senha de 14 caracteres,
  - **então** o comando exibe a mensagem de que o mínimo é 15 caracteres e encerra com
    falha, e a senha anterior continua valendo.

### 🟢 Verificações — Aceita

- 🟢 **CA-ID-101**
  - **Dado** o usuário do CA-ID-45,
  - **quando** a senha é redefinida para "ponte azul janela verde",
  - **então** o login com a nova senha é aceito.
- 🟢 **CA-ID-104**
  - **Dado** um usuário com duas sessões abertas,
  - **quando** a senha é redefinida,
  - **então** a renovação pedida em cada uma é recusada com a mensagem "Sessão
    encerrada. Entre novamente.".
- 🟢 **CA-ID-105**
  - **Dado** um usuário com a senha redefinida,
  - **quando** o token de acesso emitido antes da redefinição é usado antes de expirar,
  - **então** a requisição é aceita.
- 🟢 **CA-ID-106**
  - **Dado** um usuário bloqueado,
  - **quando** a senha é redefinida,
  - **então** o comando encerra com sucesso, e o usuário continua bloqueado.

---

## 6. Fora do escopo e evoluções futuras

### Fora do escopo

- As permissões de acesso por perfil (DECISÃO-ID-03).
- O cadastro de empresas e usuários pela internet (DECISÃO-ID-02).
- O acesso do colaborador e do cliente a outros sistemas da empresa (QUESTÃO-04 dos
  requisitos do Cadastro de Pessoas).
- A configuração da origem atrás de um proxy reverso (RNF-ID-01), definida junto com a
  publicação do sistema.

### Possibilidades de evolução futura

Melhorias identificadas durante o levantamento, que não impedem o escopo atual:

- Recusar senhas comuns ou já vazadas, a partir de uma lista (RN-ID-07), sem compromisso
  de implementação.
- Segundo fator de autenticação (RF-ID-01), sem compromisso de implementação.
- Avisar o usuário de um login vindo de um lugar novo (RF-ID-01), sem compromisso de
  implementação.
- Limitar as tentativas também por e-mail, além da origem (RNF-ID-01), sem compromisso de
  implementação.
- Listar as sessões ativas e encerrar todas de uma vez (RF-ID-03), sem compromisso de
  implementação.
- Avisar o usuário quando um reúso encerrar uma sessão (RN-ID-12), sem compromisso de
  implementação.
- Registrar quem executou cada comando de administração e quando (RF-ID-04), sem
  compromisso de implementação.
- Troca da senha pelo próprio usuário e recuperação de senha por e-mail (RN-ID-17), sem
  compromisso de implementação.
- Alterar o nome e o e-mail do usuário e a razão social da empresa (RF-ID-04), sem
  compromisso de implementação.
- Validar os dígitos verificadores do CNPJ e aceitar o CNPJ alfanumérico (RN-ID-01), sem
  compromisso de implementação.

---

## 7. Matriz de rastreabilidade

Liga cada requisito aos seus critérios de aceitação. Cada critério pertence a uma única
regra e aparece logo abaixo dela na seção 5. Total: 22 requisitos (4 RF, 17 RN e 1 RNF,
dos quais 1 RN também é INV) e 107 critérios.

### Seção 5.1 — Empresa

- **RN-ID-01** — CNPJ da empresa: CA-ID-01 a CA-ID-11.
- **RN-ID-02** — Razão social da empresa: CA-ID-12 a CA-ID-17.
- **RN-ID-03** — Situação da empresa: CA-ID-18.

### Seção 5.2 — Usuário

- **RN-ID-04** — Nome do usuário: CA-ID-19 a CA-ID-24.
- **RN-ID-05** — E-mail de login: CA-ID-25 a CA-ID-33.
- **RN-ID-06 · INV-ID-01** — Empresa do usuário: CA-ID-34 a CA-ID-36.
- **RN-ID-07** — Senha: CA-ID-37 a CA-ID-43, CA-ID-107.
- **RN-ID-08** — Situação do usuário: CA-ID-44.

### Seção 5.3 — Login

- **RF-ID-01** — Login: CA-ID-45 a CA-ID-48.
- **RN-ID-09** — Credenciais inválidas: CA-ID-49 a CA-ID-54.
- **RN-ID-10** — Acesso impedido: CA-ID-55 a CA-ID-58.
- **RNF-ID-01** — Limite de tentativas de login: CA-ID-59 a CA-ID-62.

### Seção 5.4 — Renovação e saída

- **RN-ID-11** — Prazos da sessão: CA-ID-63 a CA-ID-67.
- **RF-ID-02** — Renovação: CA-ID-68 a CA-ID-69.
- **RN-ID-12** — Token de renovação reutilizado: CA-ID-70 a CA-ID-72.
- **RN-ID-13** — Renovação recusada: CA-ID-73 a CA-ID-76.
- **RF-ID-03** — Saída: CA-ID-77 a CA-ID-80.

### Seção 5.5 — Comandos de administração

- **RF-ID-04** — Comandos de administração: CA-ID-81 a CA-ID-85.
- **RN-ID-14** — Senha nos comandos: CA-ID-86 a CA-ID-88.
- **RN-ID-15** — Mudança de situação da empresa: CA-ID-89 a CA-ID-96.
- **RN-ID-16** — Mudança de situação do usuário: CA-ID-97 a CA-ID-100.
- **RN-ID-17** — Redefinição de senha: CA-ID-101 a CA-ID-106.
