# ADR 0002: Monólito modular com Clean Architecture enxuta

- **Status:** Aceita
- **Data:** 2026-12-05

## Contexto

O ERP é um **projeto pessoal**, desenvolvido por uma única pessoa com o auxílio de inteligência artificial (Claude Code). Não há equipe de desenvolvimento. Além de entregar um sistema funcional, o projeto existe para aprofundar o estudo de Engenharia de Software, Arquitetura de Software, boas práticas, Engenharia de Prompt e Engenharia de Contexto.

O sistema terá vários módulos de negócio (Pessoas, Produtos, Vendas, Financeiro e outros), construídos de forma incremental. Precisamos de:

- fronteiras claras entre os módulos;
- regras de negócio testáveis sem banco e sem framework;
- deploy simples;
- uma arquitetura que **ensine** boas práticas sem afogar o desenvolvedor em cerimônia.

**Critério de equilíbrio:** cada decisão precisa se justificar ao mesmo tempo em qualidade técnica, valor de aprendizado e produtividade de uma pessoa só. Abstrações sem um problema concreto para resolver ficam de fora. Ao mesmo tempo, como o código é escrito em parceria com IA, fronteiras **explícitas e verificáveis** (referências entre projetos, testes de arquitetura, ADRs) são especialmente valiosas: elas impedem que sugestões geradas automaticamente corroam a arquitetura sem que ninguém perceba.

## Decisão

### 1. Estrutura e regra de dependência

As dependências apontam sempre para dentro, em direção ao domínio:

```
                         ┌──────────── ERP.Api (composition root) ────────────┐
                         ▼                                                    ▼
      ERP.Pessoas.Infrastructure ───► ERP.Pessoas.Application ───► ERP.Pessoas.Domain ───► ERP.SharedKernel
                 │                              │                                               ▲
                 ▼                              ▼                                               │
   ERP.BuildingBlocks.Infrastructure ───► ERP.BuildingBlocks.Application ──────────────────────┘
```

| Projeto | Pode referenciar | Pacotes permitidos | Proibido |
|---|---|---|---|
| `ERP.SharedKernel` | nenhum projeto | **nenhum** | qualquer framework |
| `ERP.Pessoas.Domain` | `ERP.SharedKernel` | nenhum | EF Core, ASP.NET, Application, Infrastructure |
| `ERP.Pessoas.Application` | `ERP.Pessoas.Domain`, `ERP.BuildingBlocks.Application` | só abstrações (ex.: `Microsoft.Extensions.DependencyInjection.Abstractions`) | **EF Core**, Infrastructure, ASP.NET |
| `ERP.Pessoas.Infrastructure` | `ERP.Pessoas.Application`, `ERP.BuildingBlocks.Infrastructure` | EF Core e provider SQL Server | ASP.NET Core |
| `ERP.BuildingBlocks.Application` | `ERP.SharedKernel` | só abstrações | EF Core, ASP.NET |
| `ERP.BuildingBlocks.Infrastructure` | `ERP.BuildingBlocks.Application` | EF Core | ASP.NET Core, projetos de módulos |
| `ERP.Api` | Application e Infrastructure de cada módulo, BuildingBlocks | ASP.NET Core | usar tipos da Infrastructure fora do registro de DI |

**Por que a Api referencia a Infrastructure?** A Api é o *composition root*: alguém precisa ligar cada interface à sua implementação, e é a Api que faz isso. A Infrastructure de cada módulo expõe um único ponto de entrada público, `AddPessoasInfrastructure(...)`, chamado no `Program.cs`. Os controllers falam **apenas** com a Application. Essa exceção é deliberada e verificada por teste de arquitetura (seção 4).

### 2. Visibilidade dos tipos

**Regra:** um tipo é `internal`, a menos que **outro projeto precise consumi-lo**. Nesse caso ele é `public`, e essa é uma decisão consciente. Tornar algo `public` amplia a superfície que outras camadas podem usar, por isso não é o padrão.

| Projeto | `public` (consumido por outra camada) | `internal` (detalhe de implementação) |
|---|---|---|
| Domain | entidades, value objects, enums e erros de domínio, que a Application e a Infrastructure precisam enxergar | helpers e regras auxiliares usados só dentro do domínio |
| Application | **portas** (`IPessoaRepository`, `IPessoaConsultas`, `IUnitOfWork`), porque a Infrastructure as implementa; Commands, Queries, DTOs e handlers, porque a Api os consome; o método de registro no DI | mapeadores, validadores e helpers internos |
| Infrastructure | **somente** o método de registro no DI (`AddPessoasInfrastructure`) | `DbContext`, configurações EF, repositórios e consultas (`internal sealed`) |
| BuildingBlocks | as abstrações e mecanismos consumidos pelos módulos | detalhes internos |

- Uma classe `internal` pode implementar uma interface `public`. É exatamente o que a Infrastructure faz com as portas da Application.
- Os projetos de teste acessam tipos `internal` via `InternalsVisibleTo`, declarado no `.csproj` do projeto testado e restrito aos projetos de teste.
- **Ponto a validar na Etapa 4:** o `PessoasDbContext` `internal` precisa funcionar com o `dotnet ef` (migrations) e com os testes de integração. Se o tooling exigir, ele será `public` e o motivo ficará registrado.
- **Limite conhecido:** a visibilidade protege as fronteiras entre **assemblies**. Ela não impede que a Api use um tipo público do Domain recebido de forma transitiva. Por isso existem os testes de arquitetura.

### 3. CQRS sem MediatR

São conceitos diferentes, e um não depende do outro:

- **CQRS** é um *padrão de design*. Separa operações que **alteram estado** (Commands) de operações que **apenas leem** (Queries), e cada lado pode ser modelado e otimizado para sua finalidade. Não exige bancos separados, eventos nem bibliotecas.
- **MediatR** é uma *biblioteca* que implementa o padrão Mediator em memória. Quem envia uma requisição depende só de `IMediator`/`ISender`. A biblioteca resolve no container de DI o handler registrado para aquele tipo de requisição e o executa, passando antes por *pipeline behaviors* (comportamentos transversais encadeados, como validação e log). Ela também oferece notificações para vários handlers. É um meio possível de organizar handlers de CQRS, não o padrão em si.

**Adotamos CQRS no mesmo banco, sem mediador:**

- Commands e Queries como `record`: `CadastrarPessoaCommand`, `ObterPessoaPorIdQuery`, `ListarPessoasQuery`. Os nomes são ilustrativos; a forma dos comandos de cadastro e edição será definida a partir dos requisitos (Etapa 1).
- Um handler por caso de uso (`CadastrarPessoaHandler`), registrado no DI e **injetado diretamente** no controller que o utiliza.
- **Lado de escrita:** carrega o agregado pelo repositório, aplica as regras do domínio e persiste pela unidade de trabalho.
- **Lado de leitura:** projeta direto para DTO (`AsNoTracking` + `Select`), sem carregar o agregado nem passar por regras de domínio.

**Por que não usar o MediatR agora:**

| Critério | MediatR | Handlers injetados diretamente |
|---|---|---|
| Dependências declaradas | o controller declara `ISender`, que não revela quais casos de uso ele aciona | o construtor mostra exatamente quais handlers são usados |
| Navegação no código | indireta (do tipo da requisição até o handler registrado) | direta ("Ir para definição") |
| Comportamentos transversais | pipeline behaviors reutilizáveis | chamadas explícitas no handler; reutilização só quando houver repetição |
| Aprendizado | o padrão fica parcialmente escondido pela biblioteca | o padrão é implementado e entendido por inteiro |
| Licença | a partir da versão 13 passou a ter licenciamento comercial, com condições gratuitas para alguns perfis de uso definidas pelo fornecedor; versões anteriores seguem com licença open source | não se aplica |

A licença é um fator secundário. O motivo principal é que, num projeto de uma pessoa só, a indireção e a dependência adicional não trazem benefício proporcional, e implementar os handlers explicitamente tem mais valor de aprendizado.

**Gatilho para revisar:** se a mesma lógica transversal (validação, log, transação) se repetir em vários handlers, introduziremos as interfaces `ICommandHandler<TCommand, TResult>` e decorators, sem biblioteca, por meio de um novo ADR. Essa decisão também pode ser reavaliada a favor de uma biblioteca, se fizer sentido naquele momento.

### 4. Acesso da Application à persistência (portas e adaptadores)

A Application **declara as interfaces de que precisa** (portas) e a Infrastructure **as implementa** com EF Core (adaptadores). É a aplicação do Princípio da Inversão de Dependência (o "D" do SOLID).

| Porta (`public`, em `ERP.Pessoas.Application/Abstractions`) | Responsabilidade | Implementação (`internal sealed`, na Infrastructure) |
|---|---|---|
| `IPessoaRepository` | escrita: `ObterPorIdAsync`, `ExisteDocumentoAsync`, `Adicionar` | `PessoaRepository`, usando o `PessoasDbContext` |
| `IPessoaConsultas` | leitura: devolve DTOs e `PagedResult<T>` | `PessoaConsultas`, com projeção EF |
| `IUnitOfWork` | `SaveChangesAsync`: persiste as alterações rastreadas do caso de uso | o próprio `PessoasDbContext` |

**Sobre `SaveChangesAsync` e transações:**

- Cada chamada de `SaveChangesAsync` é **atômica**. Quando não existe uma transação aberta, o EF Core envolve automaticamente aquele lote de comandos numa transação do banco: ou tudo é gravado, ou nada é.
- Isso **não** equivale a uma transação explícita que abrange o caso de uso inteiro. As leituras feitas antes do `SaveChangesAsync` (por exemplo, "esse documento já existe?") **não** ficam protegidas por essa transação. A proteção contra concorrência nesses casos vem de restrições do banco (índice único) e, quando necessário, de controle de concorrência otimista.
- Por padrão, cada caso de uso chama `SaveChangesAsync` **uma única vez**, o que é suficiente para a maioria dos cadastros.
- Uma **transação explícita** (`BeginTransactionAsync`) só será introduzida quando um caso de uso real precisar de várias gravações coordenadas, ou de leitura e escrita sob um nível de isolamento específico. Ela virá como uma porta própria e será registrada em ADR. Isso fica para depois para não criar uma abstração antes de existir o problema.

**Alternativas rejeitadas:**

- **`IPessoasDbContext` com `DbSet<T>` na Application.** Obrigaria a Application a referenciar o EF Core e deixaria `IQueryable` vazar para os handlers, misturando o detalhe de consulta ao banco com o caso de uso.
- **Repositório genérico `IRepository<T>`.** Fica no menor denominador comum: ou expõe `IQueryable` (o mesmo vazamento), ou limita as consultas. Rejeitamos repositórios **genéricos**, mas adotamos portas **específicas por agregado**.

**Trade-offs:**

- Há mais interfaces e o mapeamento é manual.
- Em troca, os handlers ganham testes unitários com *fakes*, sem banco.
- As consultas complexas ficam na Infrastructure e são cobertas por testes de integração (LocalDB).
- As portas ficam na Application, e não no Domain, porque representam necessidades dos casos de uso. O Domain continua sendo só modelo e regras.

### 5. Proteção das fronteiras entre módulos

Usamos cinco mecanismos complementares:

1. **Referências entre projetos.** Um módulo nunca referencia Domain, Application ou Infrastructure de outro módulo. O compilador impede o acoplamento.
2. **Visibilidade.** Conforme a seção 2.
3. **Contratos públicos.** Quando surgir a primeira integração entre módulos (por exemplo, Vendas precisando consultar um Cliente), criaremos `ERP.Pessoas.Contracts`, com interfaces e DTOs estáveis. Outros módulos só poderão referenciar esse projeto. Ele **não é criado agora**, porque ainda não existe consumidor.
4. **Banco.** Cada DbContext mapeia apenas as tabelas do seu schema. Não há FK nem join entre schemas de módulos diferentes, e as referências entre módulos são feitas só por Id.
5. **Testes de arquitetura** (`ERP.ArchitectureTests`). Eles verificam:
   - O Domain não depende de `Microsoft.EntityFrameworkCore`, `Microsoft.AspNetCore`, Application ou Infrastructure.
   - A Application não depende de Infrastructure nem de EF Core.
   - Um módulo não depende de outro, exceto pelo projeto `*.Contracts`.
   - Os controllers da Api não usam tipos da Infrastructure.
   - Os tipos da Infrastructure, exceto o registro de DI, não são `public`.
   - Não existe `IgnoreQueryFilters()` fora da lista permitida. Esta regra é verificada por varredura do código-fonte, porque é uma chamada de método e não uma dependência de tipo.

   A biblioteca (NetArchTest.Rules ou testes próprios via reflection) será decidida na Etapa 2.

### 6. SharedKernel e BuildingBlocks: responsabilidades separadas por camada

**Risco:** o SharedKernel virar uma "gaveta de utilidades" de que todos os módulos dependem e que mistura domínio, aplicação e EF.

**Critério de entrada:** só entra o que for **(a)** primitivo de domínio estável e sem framework, ou **(b)** mecanismo de plataforma que **precisa** ser idêntico em todos os módulos por segurança, como o isolamento de tenant. Nunca entram entidades de negócio, DTOs de módulo nem helpers "para o caso de precisar".

| Projeto | Conteúdo previsto | Dependências | Criado na |
|---|---|---|---|
| `ERP.SharedKernel` | `Entity` base, `Result`/`Error`, marcadores `ITenantOwned` e `ISoftDeletable` | nenhuma | Etapa 2 |
| `ERP.BuildingBlocks.Application` | `ITenantContext`, `PagedResult<T>`, parâmetros de paginação | SharedKernel | Etapa 4 |
| `ERP.BuildingBlocks.Infrastructure` | interceptor de tenant e soft delete, helper de query filters | EF Core | Etapa 4 |

- A implementação de `ITenantContext` que lê o claim do JWT fica na **Api**, porque é um detalhe do HTTP.
- **Por que três projetos e não um:** juntar tudo faria o SharedKernel depender do EF Core, e o Domain passaria a enxergar o EF de forma transitiva.
- **Por que não deixar dentro do módulo:** o mecanismo de tenant duplicado em cada módulo é um risco de segurança, porque uma cópia esquecida ou divergente vaza dados entre empresas.
- Cada projeto só é criado quando o seu primeiro conteúdo for necessário.

### 7. Isolamento lógico por schema ≠ isolamento de dados entre tenants

| | Schema por módulo (`pessoas`, `vendas`) | Isolamento por tenant (`TenantId`) |
|---|---|---|
| Separa | **código e responsabilidade** entre módulos | **dados de clientes** (empresas) entre si |
| Protege contra | acoplamento entre módulos | **vazamento de dados**, o que é uma falha de segurança |
| Estrutura | todos os tenants compartilham as mesmas tabelas do schema `pessoas` | linhas filtradas por `TenantId` dentro dessas tabelas |

O schema por módulo **não oferece nenhuma proteção entre empresas**. Também não deve ser confundido com *schema por tenant*, uma alternativa de multi-tenancy que não adotamos.

**Query filters e interceptors são camadas complementares, e não a garantia completa de segurança multi-tenant.** Eles reduzem o risco de esquecer um filtro, mas têm limites conhecidos:

- `IgnoreQueryFilters()` desliga o filtro.
- SQL executado diretamente (ADO.NET, Dapper, `ExecuteSqlRaw`) não passa pelos filtros.
- `ExecuteUpdateAsync` e `ExecuteDeleteAsync` não passam pelo `SaveChanges`, portanto também não passam pelo interceptor. Uma exclusão feita assim, por exemplo, seria física e não lógica.
- Um filtro escrito com o tenant capturado como **constante** no `OnModelCreating` ficaria fixo no modelo, que é cacheado e compartilhado. Com isso, todas as requisições usariam o mesmo tenant. O filtro precisa ler o tenant do contexto **a cada consulta**.
- Se o tenant for resolvido de forma errada, os filtros aplicam o tenant errado com toda a "eficiência".

A segurança depende do conjunto completo:

- tenant derivado **apenas** de identidade autenticada;
- verificação do vínculo usuário–empresa;
- contratos de API sem `TenantId`;
- filtros e interceptor;
- restrições no banco;
- regras de código verificadas por testes de arquitetura e revisão;
- uma suíte de testes de isolamento.

Essas regras serão detalhadas no **ADR 0003 (Multi-tenancy)**, a ser escrito antes da Etapa 4.

## Alternativas consideradas

| Tema | Alternativa | Motivo da rejeição |
|---|---|---|
| Estilo | Projeto único com pastas | fronteiras dependeriam só de disciplina, frágil num código gerado em parceria com IA |
| Estilo | Microsserviços | custo operacional distribuído incompatível com um projeto de uma pessoa |
| Despacho de casos de uso | MediatR | indireção e dependência sem benefício proporcional hoje |
| Persistência | `DbContext` exposto na Application | acopla a Application ao EF |
| Persistência | Repositório genérico | vaza `IQueryable` ou limita as consultas |
| Compartilhamento | Um SharedKernel único com tudo | mistura camadas e arrasta o EF para o domínio |

## Consequências

- **Benefícios:**
  - domínio e handlers testáveis sem banco;
  - fronteiras garantidas pelo compilador e por testes;
  - fluxo de código explícito e navegável;
  - deploy único;
  - arquitetura que serve de material de estudo, porque cada decisão está documentada e verificável.
- **Trade-offs:**
  - mais projetos e interfaces que um projeto único;
  - mapeamento manual;
  - ausência de pipeline automático (validação e log são chamados explicitamente);
  - disciplina constante de visibilidade.
- **Sobre uma futura extração para microsserviços:** o monólito modular **reduz** o custo de uma eventual extração, porque fronteiras, contratos e dados por schema já estão separados. Mas **não torna essa extração trivial**. Extrair um módulo exige:
  - separar o banco e migrar dados;
  - trocar chamadas em memória por chamadas de rede, com latência, falhas, timeouts e retentativas;
  - abrir mão de transações locais entre módulos em favor de consistência eventual (por exemplo, com outbox e sagas);
  - versionar contratos;
  - autenticar a comunicação entre serviços;
  - ter deploy, observabilidade e operação independentes.

  Isso **não é um objetivo** deste projeto. Só seria considerado diante de uma necessidade concreta, e com um ADR próprio.
- **Gatilhos de revisão (novo ADR):**
  - lógica transversal repetida em vários handlers → decorators ou biblioteca;
  - primeira integração entre módulos → projeto `Contracts`;
  - caso de uso com várias gravações coordenadas → porta de transação explícita.
