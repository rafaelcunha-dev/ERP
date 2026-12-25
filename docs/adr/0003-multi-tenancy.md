# ADR 0003: Multi-tenancy

- **Status:** Aceita
- **Data:** 2026-12-25

## Contexto

O ERP é multi-tenant: várias empresas usuárias usam o mesmo sistema, e os dados de cada
uma ficam isolados das demais. Cada tenant é uma única empresa, identificada pelo CNPJ.
Um vazamento de dados entre empresas é uma falha de segurança, e não um defeito comum.

O [ADR 0002](0002-monolito-modular.md) separa os módulos por schema e deixa claro, na
seção 7, que essa separação não protege uma empresa da outra. Ele lista as camadas de
que a segurança depende e adia o detalhe para este ADR, que precisa ser aceito antes da
primeira persistência: a migration inicial fixa a coluna de empresa, os índices e as
restrições, e mudar isso depois exige migrar dados.

Forças envolvidas:

- **Risco:** quanto mais o isolamento depende de código, maior a chance de um filtro
  esquecido vazar dados.
- **Custo de operação:** quanto mais físico o isolamento, mais bancos, schemas,
  migrations e conexões a manter, num projeto de uma pessoa.
- **Suporte da ferramenta:** o EF Core oferece filtros globais para uma coluna
  discriminadora e troca de connection string para um banco por empresa; um schema por
  empresa não é suportado diretamente.

## Decisão

### 1. Modelo de isolamento

#### 1.1 Banco compartilhado, com coluna de empresa

Todas as empresas usam o mesmo banco e as mesmas tabelas de cada schema de módulo. Cada
linha que pertence a uma empresa tem a coluna `TenantId`, e o isolamento é feito pelo
filtro dessa coluna, com as camadas de proteção definidas neste ADR.

#### 1.2 Identificador da empresa

O `TenantId` é um `Guid`, gerado pela aplicação, como os identificadores das entidades
do domínio. Se ele terá um tipo próprio no código ou continuará como `Guid` simples é um
detalhe de implementação da Etapa 04.

#### 1.3 Tabelas com `TenantId`

Toda tabela com dono tem a sua própria coluna `TenantId`, e não só a tabela da raiz do
agregado. No Cadastro de Pessoas: a pessoa, os papéis, os endereços e os contatos.

A redundância é proposital:

- permite que o banco garanta, com chaves compostas, que uma linha filha e uma pessoa
  referenciada (como o vendedor responsável) pertencem à mesma empresa;
- permite filtrar qualquer consulta a uma tabela filha, inclusive sem passar pela raiz.

#### 1.4 Cadastro das empresas e dos usuários

As empresas, os usuários e o vínculo entre eles ficam em projetos de plataforma
próprios, com schema próprio no mesmo banco, criados na Etapa 05. Não fazem parte do
Cadastro de Pessoas, que não trata do controle de acesso ao ERP.

- A empresa é o próprio tenant: as suas tabelas não seguem as regras das entidades com
  dono.
- As tabelas dos módulos referenciam a empresa só pelo `TenantId`, sem chave estrangeira
  entre schemas, como as demais referências entre módulos (ADR 0002, seção 5).
- Esses projetos são plataforma, sobre a qual todos os módulos funcionam, e não um
  módulo de negócio.

### 2. Identidade e resolução da empresa

#### 2.1 Uma empresa por usuário

Cada usuário pertence a uma única empresa. Quem trabalha para duas empresas tem um
usuário em cada uma. Não há escolha de empresa no login nem troca de empresa durante o
uso.

#### 2.2 Empresa vinda só do token

A empresa de cada requisição vem exclusivamente de um claim do JWT emitido pela própria
API, e o token traz exatamente uma empresa. A implementação de `ITenantContext` que lê
esse claim fica na Api (ADR 0002, seção 6). Nenhum dado enviado pelo cliente (body,
header, query ou rota) escolhe ou altera a empresa.

Respostas da API:

- **401:** requisição sem token, com assinatura inválida ou com o token expirado.
- **403:** token válido sem empresa, ou com uma empresa em formato inválido.
- **404:** registro de outra empresa, com a mesma resposta de um registro inexistente,
  para não revelar a existência de dados de outra empresa.

#### 2.3 Verificação do vínculo na emissão do token

O vínculo é verificado quando o token é emitido: o usuário está ativo, a empresa está
ativa e o usuário pertence a ela. O token de acesso tem vida curta. O prazo, a renovação
e um eventual bloqueio imediato são definidos na Etapa 05.

#### 2.4 Empresa enviada pelo cliente

Uma empresa enviada pelo cliente é ignorada por construção:

- os contratos da API não têm campo de empresa, e o desserializador descarta as
  propriedades desconhecidas;
- a API nunca lê um header de empresa;
- a gravação acontece sempre na empresa do token.

Se os contratos devem recusar propriedades desconhecidas em geral é uma decisão sobre
todos os contratos da API, e não sobre multi-tenancy; ela fica para a Etapa 06, com o
formato das respostas de erro.

### 3. Proteção na persistência

#### 3.1 Empresa fora do domínio

As entidades com dono são marcadas com `ITenantOwned`, um marcador sem membros do
`ERP.SharedKernel`. O `TenantId` delas é uma *shadow property*: existe no modelo do EF
Core e no banco, mas não na classe. O domínio e a Application não leem nem atribuem a
empresa, e nenhum código deles consegue trocá-la.

Se a Etapa 04 mostrar que as chaves compostas não funcionam com a shadow property, o
`TenantId` passa a ser uma propriedade com `private set`, preenchida só pelo
interceptor, e o desvio é registrado.

#### 3.2 Filtros de consulta

- Toda entidade `ITenantOwned` recebe um filtro nomeado de empresa, aplicado por um
  helper do `ERP.BuildingBlocks.Infrastructure`, e não configurado à mão em cada módulo.
- O filtro lê a empresa de um membro da instância do DbContext, alimentado pelo
  `ITenantContext`. Nunca usa um valor capturado na construção do modelo, que é montado
  uma vez e compartilhado por todas as requisições.
- Sem empresa no contexto, a leitura da empresa falha com exceção, em vez de produzir uma
  consulta sem filtro ou com uma empresa vazia.
- A exclusão lógica tem o seu próprio filtro nomeado. As operações que precisam enxergar
  registros excluídos desligam só esse filtro, e o filtro de empresa continua ativo.

#### 3.3 Interceptor de gravação

Um único interceptor de `SaveChanges`, no `ERP.BuildingBlocks.Infrastructure`, trata
toda entidade `ITenantOwned`:

- **inclusão:** preenche o `TenantId` com a empresa do `ITenantContext`;
- **alteração ou exclusão de um registro de outra empresa:** lança exceção;
- **tentativa de mudar o `TenantId`:** lança exceção;
- **sem empresa no contexto:** lança exceção, e nada é gravado.

São exceções, e não recusas de negócio, porque indicam um erro de programação ou uma
tentativa de ataque.

#### 3.4 Restrições do banco

- A chave primária de cada tabela continua sendo o `Id`.
- A tabela raiz tem uma chave alternativa única `(TenantId, Id)`.
- As tabelas filhas e as referências entre registros do mesmo módulo, como a do vendedor
  responsável, usam chave estrangeira composta `(TenantId, <Id referenciado>)` para essa
  chave alternativa. Assim, o banco recusa uma referência a um registro de outra
  empresa.
- Todo índice único começa por `TenantId`: as unicidades valem dentro de cada empresa.
- Os índices de consulta também começam por `TenantId`.

O detalhe de cada índice, a chave clusterizada e a ordenação dos `Guid` no SQL Server
são definidos na Etapa 04.

#### 3.5 Exceções controladas

Os caminhos que escapam do filtro ou do interceptor são proibidos nas entidades
`ITenantOwned`, salvo os usos de uma lista permitida verificada por teste de
arquitetura. A varredura do teste deve resistir a variações de formatação.

- **`IgnoreQueryFilters()`:** só a forma com nomes, e nunca para o filtro de empresa. A
  forma sem argumentos, que desliga todos os filtros, é proibida.
- **SQL bruto** (`FromSql`, `SqlQuery`, `ExecuteSql`, ADO.NET ou Dapper): cada uso
  permitido tem justificativa, um predicado explícito de empresa, sempre parametrizado,
  e um teste de integração que comprove o isolamento.
- **`ExecuteUpdate` e `ExecuteDelete`:** não passam pelo change tracker, e por isso não
  contam com a proteção do interceptor (seção 3.6). Cada uso permitido tem um
  predicado explícito de empresa, nunca altera o `TenantId` e tem um teste de
  integração. A exclusão lógica é feita pelo `SaveChanges`.

#### 3.6 Validações obrigatórias da Etapa 04

Os comportamentos abaixo não são afirmados pela documentação do EF Core. Cada um é
comprovado por um teste de integração antes da primeira migration ser aceita:

- o filtro de empresa sobre a shadow property, com `EF.Property`;
- a chave estrangeira composta que inclui a shadow property;
- o preenchimento da shadow property pelo interceptor, numa entidade incluída;
- a aplicação, ou não, dos filtros em `ExecuteUpdate`, `ExecuteDelete` e `FromSql`;
- a ausência de filtros em `ExecuteSql`;
- a ausência do interceptor de `SaveChanges` em `ExecuteUpdate` e `ExecuteDelete`.

Se um comportamento não se confirmar, a regra correspondente é revista antes da
migration, e a revisão é registrada.

### 4. Testes de isolamento

Os testes abaixo são obrigatórios. Cada um é implementado na etapa indicada e continua
sendo executado nas seguintes; uma etapa só é concluída com todos os testes já
implementados passando.

#### TESTE-01 — Autenticação obrigatória · Etapa 05

- **Dado** um endpoint do módulo, **quando** a requisição não tem token, **então** a
  resposta é 401.
- **Dado** um endpoint do módulo, **quando** o token tem assinatura inválida ou está
  expirado, **então** a resposta é 401.
- **Dado** um token válido sem empresa, ou com uma empresa em formato inválido,
  **quando** ele é usado num endpoint do módulo, **então** a resposta é 403.

#### TESTE-02 — Acesso a um registro de outra empresa · Etapa 06

- **Dada** uma pessoa da empresa A, excluída ou não, **quando** um usuário da empresa B
  pede a consulta, a alteração, a exclusão, a restauração ou a exclusão definitiva dessa
  pessoa pelo Id, **então** a resposta é 404, igual à de uma pessoa inexistente, e o
  registro continua intacto.

#### TESTE-03 — Listagem isolada · Etapa 06

- **Dadas** pessoas nas empresas A e B, **quando** um usuário da empresa B lista as
  pessoas, com e sem filtros, em todas as páginas, **então** nenhum registro da empresa A
  aparece, e o total e o número de páginas consideram só a empresa B.

#### TESTE-04 — Empresa enviada pelo cliente · Etapa 06

- **Dado** um usuário da empresa A, **quando** ele cadastra uma pessoa enviando o
  identificador da empresa B no body e no header `X-Tenant-Id`, **então** a pessoa é
  gravada na empresa A, e a empresa B não a enxerga.
- **Dada** uma pessoa da empresa A, **quando** um usuário da empresa A a altera enviando o
  identificador da empresa B no body e no header `X-Tenant-Id`, **então** a pessoa
  continua pertencendo à empresa A.

#### TESTE-05 — Troca para uma empresa sem vínculo · Não se aplica

Não há troca de empresa: cada usuário pertence a uma única empresa (seção 2.1). Se a
troca passar a existir, este teste é definido pelo ADR que a introduzir.

#### TESTE-06 — Documento repetido · Etapa 06

- **Dado** um documento cadastrado na empresa A, **quando** o mesmo documento é
  cadastrado na empresa B, **então** o cadastro é aceito.
- **Dado** um documento cadastrado na empresa A, **quando** o mesmo documento é
  cadastrado de novo na empresa A, **então** o cadastro é recusado.

#### TESTE-07 — Proteção na gravação · Etapa 04

- **Dada** uma entidade com dono incluída no contexto da empresa A, **quando** as
  alterações são gravadas, **então** o `TenantId` gravado é o da empresa A.
- **Dada** uma entidade da empresa A, **quando** o seu `TenantId` é alterado e as
  alterações são gravadas, **então** o interceptor lança exceção e nada é gravado.
- **Dada** uma entidade da empresa A rastreada no contexto da empresa B, **quando** ela
  é alterada ou excluída e as alterações são gravadas, **então** o interceptor lança
  exceção e nada é gravado.

#### TESTE-08 — Exceções controladas · Etapa 04

- **Dado** o código-fonte da solução, **quando** o teste de arquitetura é executado,
  **então** ele falha se encontrar, fora da lista permitida, `IgnoreQueryFilters()`
  sem argumentos, a desativação do filtro de empresa, SQL bruto ou `ExecuteUpdate` e
  `ExecuteDelete` em entidades com dono, inclusive com variações de formatação.

#### TESTE-09 — Operação sem empresa no contexto · Etapa 04

- **Dado** um contexto sem empresa, **quando** uma consulta a entidades com dono é
  executada, **então** ela lança exceção, sem consultar o banco.
- **Dado** um contexto sem empresa, **quando** uma entidade com dono é gravada, **então**
  o interceptor lança exceção, e nada é gravado.

#### TESTE-10 — Referência a registro de outra empresa · Etapa 04

- **Dada** uma pessoa da empresa A, **quando** um registro da empresa B é gravado no
  banco referenciando essa pessoa, **então** o banco recusa a gravação pela chave
  estrangeira composta.

## Alternativas consideradas

- **Banco por empresa.** É o isolamento mais forte, e o EF Core o suporta pela troca da
  connection string. Rejeitado pelo custo de operação: um banco, uma connection string e
  a aplicação das migrations por empresa, além de um catálogo para localizar cada banco.
- **Schema por empresa.** As mesmas tabelas repetidas num schema por empresa. Rejeitado:
  o EF Core monta o modelo uma vez por tipo de DbContext e o guarda em cache, então
  variar o schema por requisição exige substituir o `IModelCacheKeyFactory`; as
  migrations também precisariam ser aplicadas por schema; e a documentação do EF Core
  classifica o cenário como não suportado diretamente e não recomendado. O ADR 0002 já
  não o adotava.
- **Identificador `bigint` gerado pelo banco.** Mais compacto, mas sequencial, fácil de
  adivinhar e diferente do padrão de identificadores do ERP.
- **`TenantId` só na raiz do agregado.** Evita a redundância, mas as tabelas filhas
  ficam protegidas apenas pela ligação com a pessoa: o banco não impede uma filha de
  apontar para a pessoa de outra empresa, e uma consulta direta à filha não tem o que
  filtrar. A documentação do EF Core também alerta que, com uma navegação obrigatória
  para uma entidade filtrada, a junção pode descartar resultados de forma inesperada, e
  sugere aplicar o mesmo filtro à entidade dependente.
- **Empresas e usuários no schema `pessoas`.** Misturaria o controle de acesso com o
  cadastro de pessoas, que não trata desse assunto.
- **Provedor de identidade externo.** Acrescentaria infraestrutura sem um problema
  concreto que a justifique e tiraria do projeto o aprendizado da autenticação.
- **Usuário com várias empresas.** Atenderia, por exemplo, a quem presta serviço para
  várias empresas, com a escolha da empresa no login e a troca por um novo token.
  Rejeitado por não haver necessidade concreta: acrescentaria a tela de escolha, o
  endpoint de troca, os testes da troca e mais superfície de ataque.
- **Empresa pelo subdomínio.** Comum em sistemas SaaS, mas o host é escolhido pelo
  cliente e teria de ser conferido com o token de qualquer forma; exigiria também DNS e
  certificados por empresa.
- **Header de empresa conferido com o vínculo.** Deixaria o cliente escolher a empresa,
  o que contraria a regra de que a empresa vem só da identidade autenticada.
- **Verificação do vínculo a cada requisição.** Tornaria imediato o efeito de um
  bloqueio, ao custo de uma consulta ao banco ou ao cache em toda requisição. Só se
  justifica se o bloqueio imediato se tornar um requisito.
- **Rejeitar a empresa enviada pelo cliente, com 400.** Daria um erro explícito, mas
  exigiria detectar o header e as propriedades desconhecidas; a segurança é a mesma,
  porque o valor nunca é usado.
- **`TenantId` como propriedade pública do domínio, recebida na criação.** Mais visível e
  simples para as chaves, mas faria o domínio receber a empresa e abriria espaço para
  atribuições erradas. Fica como plano B, na forma restrita da seção 3.1.
- **Filtro manual em cada repositório.** Explícito, mas um único esquecimento vaza dados,
  que é justamente o que o filtro global evita.
- **Um filtro único para empresa e exclusão lógica.** Era a única forma antes dos filtros
  nomeados; enxergar os registros excluídos exigiria desligar também a proteção entre
  empresas.
- **Proteção da gravação em cada DbContext.** Funcionaria, mas repetiria a regra em cada
  módulo; uma cópia esquecida ou divergente vazaria dados.
- **Chave primária composta `(TenantId, Id)`.** Dispensaria a chave alternativa, mas
  toda referência por Id, inclusive no domínio e nas rotas, passaria a carregar a
  empresa.
- **`IgnoreQueryFilters()` sem argumentos, com justificativa.** Com os filtros nomeados,
  deixou de ser necessário e continua sendo a forma mais perigosa.
- **`FromSql` livre, por ser composto pelo EF.** A aplicação do filtro nesse caso não é
  documentada, e o SQL interno continuaria sem controle.
- **Proibição total de `ExecuteUpdate` e `ExecuteDelete`.** Mais simples, mas impediria
  operações em lote legítimas; a lista permitida mantém o controle.
- **Row-Level Security do SQL Server desde a Etapa 04.** Protegeria até o SQL bruto, mas
  exigiria definir a empresa em cada conexão do pool e manter políticas no banco, mais
  um ponto de falha difícil de testar, para um caminho de acesso que as regras acima já
  controlam.

## Consequências

- **Benefícios:**
  - um banco e uma migration por módulo, para todas as empresas;
  - modelo suportado diretamente pelo EF Core, com filtros globais;
  - restrições do banco capazes de impedir referências entre empresas;
  - identidade separada do cadastro de pessoas;
  - a empresa de cada requisição tem uma única origem, assinada pela API;
  - passar a permitir várias empresas por usuário custa pouco: o token continua com uma
    única empresa, e só mudam o cadastro de identidade e a emissão do token;
  - o domínio continua sem conhecer a empresa, e os seus testes não dependem dela;
  - o mecanismo de isolamento é um só, compartilhado por todos os módulos;
  - registros excluídos podem ser restaurados sem desligar a proteção entre empresas;
  - cada exceção às regras fica visível na lista permitida e no diff;
  - os testes de isolamento ficam junto das regras que eles comprovam.
- **Trade-offs:**
  - a proteção depende do código e das restrições do banco, e não de uma separação
    física: as camadas definidas neste ADR são obrigatórias, e não opcionais;
  - a coluna `TenantId` se repete nas tabelas filhas e ocupa 16 bytes na primeira coluna
    dos índices;
  - todas as empresas compartilham o mesmo banco, com o mesmo backup e o mesmo limite de
    tamanho;
  - quem trabalha para duas empresas precisa de dois usuários;
  - um usuário ou uma empresa bloqueados mantêm o acesso até o token expirar;
  - enquanto os contratos aceitarem propriedades desconhecidas (seção 2.4), um campo de
    empresa enviado pelo cliente não gera erro: é descartado sem aviso;
  - o `TenantId` só aparece pelo EF Core, o que dá menos visibilidade ao depurar;
  - a Etapa 04 depende de validar comportamentos não documentados antes da migration;
  - os usos permitidos de SQL bruto e de operações em lote repetem à mão a proteção de
    empresa.
- **Gatilhos de revisão (novo ADR):**
  - uso recorrente de SQL bruto em entidades com dono → Row-Level Security;
  - um segundo meio de acesso ao banco além da API, como relatórios ou integrações →
    Row-Level Security;
  - exigência externa de isolamento no próprio banco → Row-Level Security;
  - necessidade real de um usuário em várias empresas → escolha e troca de empresa.
