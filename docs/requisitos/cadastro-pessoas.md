# Requisitos — Cadastro de Pessoas

> **Status:** em elaboração (Etapa 01). \
> **Atividades concluídas:** 1.1 — Visão, fontes e glossário; 1.2 — Pessoa: dados comuns,
> pessoa física e pessoa jurídica; 1.3 — Documento: CPF e CNPJ. \
> **Última atualização:** 2026-12-10.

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

Cada seção é preenchida na atividade indicada.

### 5.1 Pessoa: dados comuns, pessoa física e pessoa jurídica (atividade 1.2)

#### Identificação

**RN-01 · INV-01 — Tipo de pessoa** *[Referência] [Decisão 2026-12-09]* \
Toda Pessoa tem um tipo, obrigatório, que só pode ser **pessoa física** ou
**pessoa jurídica**.

- **CA-01** — Dado um cadastro com os demais dados válidos, quando o tipo é pessoa física ou
  pessoa jurídica, então a pessoa é cadastrada com esse tipo.
- **CA-02** — Dado um cadastro, quando o tipo não é informado, então o cadastro é recusado
  com a mensagem de que o tipo é obrigatório.
- **CA-03** — Dado um cadastro, quando o tipo não é pessoa física nem pessoa jurídica (por
  exemplo, "X"), então o cadastro é recusado com a mensagem de que o tipo é inválido.

**RN-02 · INV-02 — Nome ou razão social** *[Referência] [Decisão 2026-12-09]* \
Nome (pessoa física) ou razão social (pessoa jurídica), **obrigatório**.

- **Normalização**, feita antes da validação e do armazenamento: remove os espaços do início
  e do fim, reduz espaços consecutivos no meio a um único espaço e preserva acentos,
  maiúsculas, minúsculas e os demais caracteres.
- **Tamanho**, contado após a normalização: no mínimo 3 e no máximo 150 caracteres.
- *Origem:* o mínimo vem da referência. O máximo e a normalização são decisões do projeto; o
  máximo se baseia no limite técnico da referência.

Critérios:

- **CA-04** — Dado um cadastro com os demais dados válidos, quando o nome tem 3 caracteres
  ("Ana"), então a pessoa é cadastrada.
- **CA-05** — Dado um cadastro, quando o nome não é informado ou contém só espaços, então o
  cadastro é recusado com a mensagem de que o nome é obrigatório.
- **CA-06** — Dado um cadastro, quando o nome tem 2 caracteres ("Jo"), então o cadastro é
  recusado com a mensagem de que o mínimo é 3 caracteres.
- **CA-07** — Dado um cadastro com os demais dados válidos, quando o nome tem 150
  caracteres, então a pessoa é cadastrada.
- **CA-08** — Dado um cadastro, quando o nome tem 151 caracteres, então o cadastro é
  recusado com a mensagem de que o máximo é 150 caracteres.
- **CA-09** — Dado um cadastro com os demais dados válidos, quando o nome é
  "␣␣Maria␣␣␣Silva␣␣", então a pessoa é cadastrada com o nome "Maria Silva".
- **CA-10** — Dado um cadastro, quando o nome é "␣␣␣Jo␣␣␣", então o cadastro é recusado por
  ter menos de 3 caracteres.
- **CA-11** — Dado um cadastro com os demais dados válidos, quando o nome é
  "José da SILVA Ção", então o nome é guardado exatamente assim.

**RN-03 — Nome fantasia ou apelido** *[Referência] [Decisão 2026-12-09]* \
Nome fantasia (pessoa jurídica) ou apelido (pessoa física), **opcional**, com a
normalização da RN-02 e no máximo 150 caracteres, sem mínimo. Vazio após a normalização é
considerado não informado.

- **CA-12** — Dado um cadastro com os demais dados válidos, quando o campo não é informado,
  então a pessoa é cadastrada sem ele.
- **CA-13** — Dado um cadastro com os demais dados válidos, quando o campo é "␣␣␣", então a
  pessoa é cadastrada e o campo fica como não informado.
- **CA-14** — Dado um cadastro com os demais dados válidos, quando o campo é
  "␣Mercadinho␣␣do␣Zé␣", então ele é guardado como "Mercadinho do Zé".
- **CA-15** — Dado um cadastro com os demais dados válidos, quando o campo tem 150
  caracteres, então a pessoa é cadastrada.
- **CA-16** — Dado um cadastro, quando o campo tem 151 caracteres, então o cadastro é
  recusado com a mensagem de que o máximo é 150 caracteres.

**RN-04 — RG ou inscrição estadual** *[Referência] [Decisão 2026-12-09]* \
RG (pessoa física) ou inscrição estadual (pessoa jurídica), **opcional**, com a
normalização da RN-02 e no máximo 25 caracteres. Vazio após a normalização é considerado não
informado.

- **CA-17** — Dado um cadastro com os demais dados válidos, quando o campo não é informado,
  então a pessoa é cadastrada sem ele.
- **CA-18** — Dado um cadastro com os demais dados válidos, quando o campo é "␣␣␣", então a
  pessoa é cadastrada e o campo fica como não informado.
- **CA-19** — Dado um cadastro com os demais dados válidos, quando o RG é "␣12.345.678-9␣",
  então ele é guardado como "12.345.678-9".
- **CA-20** — Dado um cadastro com os demais dados válidos, quando o campo tem 25
  caracteres, então a pessoa é cadastrada.
- **CA-21** — Dado um cadastro, quando o campo tem 26 caracteres, então o cadastro é
  recusado com a mensagem de que o máximo é 25 caracteres.

**RN-05 — Isenção de inscrição estadual** *[Referência]* \
Indicador **opcional**, desmarcado por padrão, disponível para os dois tipos de pessoa.
Quando marcado, o RG ou inscrição estadual fica bloqueado e passa a indicar "ISENTO". Quando
desmarcado, o campo volta a aceitar digitação, sem conteúdo.

- **CA-22** — Dado um novo cadastro, então a isenção vem desmarcada.
- **CA-23** — Dado um cadastro, quando a isenção é marcada, então o RG ou inscrição estadual
  passa a "ISENTO" e não pode ser editado.
- **CA-24** — Dado um cadastro com a isenção marcada, quando ela é desmarcada, então o RG ou
  inscrição estadual fica vazio e editável.

**RN-06 — Data de nascimento ou fundação** *[Referência]* \
Data de nascimento (pessoa física) ou de fundação (pessoa jurídica), **opcional**.

- **CA-25** — Dado um cadastro com os demais dados válidos, quando a data não é informada,
  então a pessoa é cadastrada sem data.
- **CA-26** — Dado um cadastro com os demais dados válidos, quando é informada uma data
  válida, então a pessoa é cadastrada com essa data.

#### Contato

**RN-07 — Dados de contato** *[Referência] [Decisão 2026-12-09] [Decisão 2026-12-10]* \
Celular e telefone são **opcionais**; o e-mail é **obrigatório**. Todos com a normalização
da RN-02; vazio após a normalização é considerado não informado.

- **E-mail:** obrigatório, no máximo 80 caracteres, com validação de formato e único na
  mesma empresa, com a mesma regra de comparação da RN-14 (sem registros excluídos e, na
  alteração, sem o próprio registro).
- **Celular:** no máximo 15 caracteres.
- **Telefone:** no máximo 20 caracteres.
- **Celular e telefone sem máscara:** são guardados sem parênteses, hífen, pontos e
  espaços. Os limites valem para o valor informado.

Critérios:

- **CA-27** — Dado um cadastro com os demais dados válidos, quando celular e telefone não
  são informados, então a pessoa é cadastrada.
- **CA-28** — Dado um cadastro com os demais dados válidos, quando o celular ou o telefone
  é "␣␣␣", então ele fica como não informado.
- **CA-29** — Dado um cadastro com os demais dados válidos, quando o e-mail é
  "␣ana@empresa.com␣", então ele é guardado como "ana@empresa.com".
- **CA-30** — Dado um cadastro com os demais dados válidos, quando o e-mail tem 80
  caracteres, então é aceito.
- **CA-31** — Dado um cadastro, quando o e-mail tem 81 caracteres, então o cadastro é
  recusado.
- **CA-32** — Dado um cadastro com os demais dados válidos, quando o celular tem 15
  caracteres, então é aceito.
- **CA-33** — Dado um cadastro, quando o celular tem 16 caracteres, então o cadastro é
  recusado.
- **CA-40** — Dado um cadastro, quando o e-mail está fora do formato (por exemplo, "ana@"),
  então o cadastro é recusado.
- **CA-41** — Dado um cadastro com os demais dados válidos, quando o telefone tem 20
  caracteres, então é aceito.
- **CA-42** — Dado um cadastro, quando o telefone tem 21 caracteres, então o cadastro é
  recusado.
- **CA-65** — Dado um cadastro, quando o e-mail não é informado ou contém só espaços,
  então o cadastro é recusado.
- **CA-66** — Dada uma pessoa ativa com o e-mail "ana@empresa.com" na empresa A, quando
  outra pessoa é cadastrada na empresa A com o mesmo e-mail, então o cadastro é recusado.
- **CA-67** — Dada uma pessoa ativa com o e-mail "ana@empresa.com" na empresa A, quando
  uma pessoa é cadastrada na empresa B com o mesmo e-mail, então o cadastro é aceito.
- **CA-68** — Dada uma pessoa excluída com o e-mail "ana@empresa.com" na empresa A, quando
  outra pessoa é cadastrada na empresa A com o mesmo e-mail, então o cadastro é aceito.
- **CA-69** — Dada uma pessoa com o e-mail "ana@empresa.com", quando ela é alterada
  mantendo o mesmo e-mail, então a alteração é aceita.
- **CA-70** — Dado um cadastro com os demais dados válidos, quando o celular é
  "(98) 99999-1234", então ele é guardado como "98999991234".

#### Dados gerais

**RN-08 — Foto** *[Referência]* \
Imagem **opcional**, nos formatos PNG, JPEG, JPG ou WEBP.

- **CA-34** — Dado um cadastro com os demais dados válidos, quando a foto não é enviada,
  então a pessoa é cadastrada sem foto.
- **CA-35** — Dado um cadastro, quando é enviada uma imagem PNG, JPEG, JPG ou WEBP, então
  ela é aceita.
- **CA-36** — Dado um cadastro, quando é enviado outro formato (por exemplo, PDF), então o
  envio é recusado.

**RF-01 — Pré-visualização da foto** *[Referência]* \
Ao selecionar uma imagem, ela é exibida antes de salvar.

- **CA-37** — Dado o formulário de cadastro, quando uma imagem válida é selecionada, então
  ela é exibida antes de salvar.

**RN-09 — Observações** *[Referência]* \
Texto livre e **opcional**.

- **CA-38** — Dado um cadastro com os demais dados válidos, quando as observações não são
  informadas, então a pessoa é cadastrada.
- **CA-39** — Dado um cadastro com os demais dados válidos, quando as observações são
  informadas, então são guardadas como digitadas.

**RN-13 — Responsável** *[Referência] [Decisão 2026-12-09]* \
Campo **opcional**, com a normalização da RN-02 e no máximo 80 caracteres. Vazio após a
normalização é considerado não informado.

- **CA-54** — Dado um cadastro com os demais dados válidos, quando o responsável não é
  informado ou contém só espaços, então a pessoa é cadastrada sem responsável.
- **CA-55** — Dado um cadastro com os demais dados válidos, quando o responsável é
  "␣Carlos␣␣Souza␣", então ele é guardado como "Carlos Souza".
- **CA-56** — Dado um cadastro com os demais dados válidos, quando o responsável tem 80
  caracteres, então é aceito.
- **CA-57** — Dado um cadastro, quando o responsável tem 81 caracteres, então o cadastro é
  recusado.

#### Dados fiscais

**RN-10 — Indicador de contribuinte** *[Referência]* \
Contribuinte de ICMS, contribuinte isento ou não contribuinte. Padrão: **não contribuinte**.

- **CA-43** — Dado um novo cadastro, então o indicador vem como "não contribuinte".
- **CA-44** — Dado um cadastro, quando se escolhe "contribuinte de ICMS" ou "contribuinte
  isento", então o valor é guardado.

**RN-11 — Consumidor final** *[Referência]* \
Sim ou não (revenda). Padrão: **sim**.

- **CA-45** — Dado um novo cadastro, então o consumidor final vem como "sim".
- **CA-46** — Dado um cadastro, quando se escolhe "não", então o valor é guardado como
  revenda.

**RN-12 — Demais dados fiscais** *[Referência] [Decisão 2026-12-09]* \
Todos **opcionais**, com a normalização da RN-02. Vazio após a normalização é considerado
não informado.

- **Inscrição municipal:** no máximo 30 caracteres.
- **Inscrição SUFRAMA:** no máximo 20 caracteres.
- **E-mail para o XML da nota fiscal:** no máximo 100 caracteres, com validação de formato.
- **ID estrangeiro:** no máximo 20 caracteres.

Critérios:

- **CA-47** — Dado um cadastro com os demais dados válidos, quando nenhum desses dados é
  informado, então a pessoa é cadastrada.
- **CA-48** — Dado um cadastro com os demais dados válidos, quando um desses dados é "␣␣␣",
  então ele fica como não informado.
- **CA-49** — Inscrição municipal: com 30 caracteres é aceita; com 31, o cadastro é recusado.
- **CA-50** — Inscrição SUFRAMA: com 20 caracteres é aceita; com 21, o cadastro é recusado.
- **CA-51** — E-mail para o XML: com 100 caracteres é aceito; com 101, o cadastro é recusado.
- **CA-52** — Dado um cadastro, quando o e-mail para o XML está fora do formato (por exemplo,
  "nfe@"), então o cadastro é recusado.
- **CA-53** — ID estrangeiro: com 20 caracteres é aceito; com 21, o cadastro é recusado.

### 5.2 Documento: CPF e CNPJ (atividade 1.3)

**RN-14 — Documento (CPF ou CNPJ)** *[Referência] [Decisão 2026-12-10]* \
Um único campo: CPF para pessoa física e CNPJ para pessoa jurídica. É **opcional**.

- **Normalização:** o documento é comparado e guardado sem a máscara (sem pontos, barra,
  hífen e espaços). Vazio após a normalização é considerado não informado.
- **Tamanho:** no máximo 14 caracteres para o CPF e 18 para o CNPJ, contados no valor
  informado (com máscara).
- **Unicidade:** quando informado, é único dentro da mesma empresa. Registros excluídos não
  entram na comparação, e na alteração o próprio registro também não.
- **Dígitos verificadores:** não são validados (ver a seção 6).

Critérios:

- **CA-58** — Dado um cadastro com os demais dados válidos, quando o documento não é
  informado, então a pessoa é cadastrada sem documento.
- **CA-59** — Dado um cadastro com os demais dados válidos, quando o documento é
  "123.456.789-09", então ele é guardado como "12345678909".
- **CA-60** — Dada uma empresa sem pessoas com documento, quando duas pessoas são
  cadastradas sem documento, então as duas são aceitas.
- **CA-61** — Dada uma pessoa ativa com o CNPJ "12.345.678/0001-90" na empresa A, quando
  outra pessoa é cadastrada na empresa A com "12345678000190", então o cadastro é recusado.
- **CA-62** — Dada uma pessoa ativa com o CNPJ "12345678000190" na empresa A, quando uma
  pessoa é cadastrada na empresa B com o mesmo CNPJ, então o cadastro é aceito.
- **CA-63** — Dada uma pessoa excluída com o CPF "12345678909" na empresa A, quando outra
  pessoa é cadastrada na empresa A com o mesmo CPF, então o cadastro é aceito.
- **CA-64** — Dada uma pessoa com o CPF "12345678909", quando ela é alterada mantendo o
  mesmo CPF, então a alteração é aceita.
- **CA-71** — Dada uma pessoa física com os demais dados válidos, quando o CPF tem 14
  caracteres ("529.982.247-25"), então é aceito.
- **CA-72** — Dada uma pessoa física, quando o CPF tem 15 caracteres, então o cadastro é
  recusado.
- **CA-73** — Dada uma pessoa jurídica com os demais dados válidos, quando o CNPJ tem 18
  caracteres ("12.345.678/0001-90"), então é aceito.
- **CA-74** — Dada uma pessoa jurídica, quando o CNPJ tem 19 caracteres, então o cadastro
  é recusado.

**RF-02 — Consulta de CNPJ** *[Referência] [Decisão 2026-12-10]* \
Para pessoa jurídica, o usuário pode consultar o CNPJ informado num serviço externo. A
consulta só preenche o formulário: nada é gravado até o usuário salvar o cadastro.

- **Disponível:** só para pessoa jurídica.
- **Pré-condição:** o CNPJ precisa ter 14 números.
- **Dados preenchidos:** razão social, nome fantasia, telefone e endereço (CEP,
  logradouro, número, bairro, cidade, UF e código IBGE do município). O detalhamento do
  endereço fica na atividade 1.5.
- **Falhas:** CNPJ não encontrado, falha de comunicação ou limite de consultas do serviço
  geram um aviso, e o formulário não é alterado.

Critérios:

- **CA-75** — Dada uma pessoa jurídica, quando o formulário é exibido, então a consulta de
  CNPJ está disponível; dada uma pessoa física, então ela não está disponível.
- **CA-76** — Dada uma pessoa jurídica com o CNPJ "12.345.678/0001", quando a consulta é
  pedida, então ela não é feita e o aviso "Digite um CNPJ válido com 14 números." é exibido.
- **CA-77** — Dada uma pessoa jurídica com um CNPJ existente, quando a consulta é pedida,
  então razão social, nome fantasia, telefone e endereço são preenchidos com os dados
  retornados, e nada é gravado até o cadastro ser salvo.
- **CA-78** — Dada uma pessoa jurídica com um CNPJ inexistente, quando a consulta é pedida,
  então o aviso "CNPJ não encontrado" é exibido e o formulário não é alterado.
- **CA-79** — Dada uma pessoa jurídica, quando o serviço de consulta está indisponível ou
  recusa por excesso de consultas, então um aviso para tentar mais tarde é exibido e o
  formulário não é alterado.

### 5.3 Papéis (atividade 1.4)

### 5.4 Endereços e contatos (atividade 1.5)

### 5.5 Ciclo de vida (atividade 1.6)

### 5.6 Consultas (atividade 1.7)

### 5.7 Requisitos não funcionais (atividade 1.8)

---

## 6. Fora do escopo e evoluções futuras

### Fora do escopo

- Controle de acesso e permissões dos usuários do ERP (DECISÃO-03).

### Possibilidades de evolução futura

Melhorias identificadas durante o levantamento, que não impedem o escopo atual:

- Unificar a isenção de inscrição estadual (RN-05) e o indicador de contribuinte (RN-10) num
  único indicador de situação fiscal, evitando combinações contraditórias.
- Separar RG e inscrição estadual (RN-04), para atender a pessoa física com inscrição
  estadual, como o produtor rural.
- Validar o formato do RG e da inscrição estadual (esta, conforme o estado).
- Validar o formato do celular e do telefone.
- Validar os dígitos verificadores do CPF e do CNPJ (RN-14), considerando o CNPJ
  alfanumérico.

---

## 7. Questões em aberto

**QUESTÃO-01 — Usuário em uma ou várias empresas** \
O usuário pertence a uma única empresa ou pode ter vínculo com várias? \
*Onde decidir:* marco arquitetural — Multi-tenancy (ADR 0003).

**QUESTÃO-02 — Unicidade do CPF/CNPJ** · Resolvida em 2026-12-10 \
O mesmo CPF ou CNPJ pode se repetir dentro da mesma empresa? \
*Resposta:* não, quando informado (RN-14).

**QUESTÃO-03 — Modelo de endereço** \
Campos de endereço na própria Pessoa, uma lista de endereços, ou ambos? \
*Onde decidir:* atividade 1.5.

**QUESTÃO-04 — Itens ligados a outros módulos** \
Condição de pagamento, saldo devedor, acesso do colaborador e do cliente, e integração com
gateway de pagamento. \
*Onde decidir:* atividades 1.4 e 1.8.

---

## 8. Matriz de rastreabilidade

> Montada na atividade 1.9. Até lá, cada regra lista os seus critérios logo abaixo dela.
