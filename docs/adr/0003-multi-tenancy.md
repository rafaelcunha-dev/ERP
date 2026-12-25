# ADR 0003: Multi-tenancy

- **Status:** Proposta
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

## Consequências

- **Benefícios:**
  - um banco e uma migration por módulo, para todas as empresas;
  - modelo suportado diretamente pelo EF Core, com filtros globais;
  - restrições do banco capazes de impedir referências entre empresas;
  - identidade separada do cadastro de pessoas;
  - a empresa de cada requisição tem uma única origem, assinada pela API;
  - passar a permitir várias empresas por usuário custa pouco: o token continua com uma
    única empresa, e só mudam o cadastro de identidade e a emissão do token.
- **Trade-offs:**
  - a proteção depende do código e das restrições do banco, e não de uma separação
    física: as camadas definidas neste ADR são obrigatórias, e não opcionais;
  - a coluna `TenantId` se repete nas tabelas filhas e ocupa 16 bytes na primeira coluna
    dos índices;
  - todas as empresas compartilham o mesmo banco, com o mesmo backup e o mesmo limite de
    tamanho;
  - quem trabalha para duas empresas precisa de dois usuários;
  - um usuário ou uma empresa bloqueados mantêm o acesso até o token expirar;
  - um campo de empresa enviado pelo cliente não gera erro: é descartado sem aviso.
