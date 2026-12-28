# ERP

Projeto pessoal de estudo de Engenharia e Arquitetura de Software, desenvolvido com apoio de IA (Claude Code).

ERP modular, multi-empresa (multi-tenant), construído com ASP.NET Core e Angular.
O primeiro módulo em desenvolvimento é o **Cadastro de Pessoas**, cujo escopo é definido na Etapa 01 do roteiro.

O planejamento, as etapas e o progresso do projeto estão em [`docs/roteiro.md`](docs/roteiro.md).

O método de trabalho com apoio de IA está descrito em [`docs/metodologia.md`](docs/metodologia.md).

## Stack

| Camada | Tecnologia |
|---|---|
| Backend | .NET 10 (LTS), ASP.NET Core Web API, EF Core 10 |
| Banco de dados | SQL Server 2022 |
| Frontend | Angular 22, TypeScript |
| Testes | xUnit (backend), Vitest (frontend) |

## Arquitetura

Monólito modular com Clean Architecture enxuta. As decisões estão registradas em [`docs/adr/`](docs/adr/).

```
ERP/
├─ backend/    solution .NET (API, módulos, testes)
├─ frontend/   aplicação Angular
└─ docs/       roteiro, ADRs, requisitos, processo e metodologia
```

## Pré-requisitos

- .NET SDK **10.0.400 ou mais recente dentro do .NET 10** (bandas 10.0.4xx, 10.0.5xx...).
  Definido em `global.json` com `rollForward: latestFeature`; SDKs 11.x e versões prévias não são aceitos.
- Node.js 24.15 ou superior
- SQL Server 2022 (Express ou LocalDB)

## Primeiros passos

```bash
# Restaura as ferramentas locais (dotnet-ef) declaradas em dotnet-tools.json
dotnet tool restore

# Confere as versões
dotnet --version
dotnet ef --version
```

## Configuração local

A API lê três valores de configuração. Nenhum segredo fica no repositório.

- **Connection string (`ConnectionStrings:Erp`):** no `appsettings.Development.json`, aponta para o banco `ERP` do
  `.\SQLEXPRESS`, com autenticação integrada e sem senha. Para outro servidor, sobrescreva nos user-secrets:
  `dotnet user-secrets set "ConnectionStrings:Erp" "<connection string>" --project backend/src/ERP.Api`.
- **Emissor e público do token (`Identidade:Token:Emissor` e `Publico`):** no `appsettings.json`, não são segredos.
- **Chave do token (`Identidade:Token:Chave`):** 256 bits aleatórios em Base64, só nos user-secrets:

```powershell
# Gera a chave (PowerShell) e a guarda nos user-secrets do projeto da API
$chave = [Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
dotnet user-secrets set "Identidade:Token:Chave" $chave --project backend/src/ERP.Api
```

As tabelas da Identidade são criadas pela migration do `ERP.Identidade.Infrastructure`:

```bash
dotnet ef database update --project backend/src/Modules/Identidade/ERP.Identidade.Infrastructure --startup-project backend/src/Modules/Identidade/ERP.Identidade.Infrastructure --connection "<connection string>"
```

Os testes de integração usam o LocalDB (`(localdb)\MSSQLLocalDB`), com bancos criados e removidos a cada execução.

## Build, execução e testes

Os comandos são executados a partir da raiz do repositório.

```bash
# Compila a solução (avisos, inclusive de estilo, viram erros)
dotnet build backend/ERP.slnx

# Executa os testes (executor Microsoft.Testing.Platform, definido em global.json)
dotnet test --solution backend/ERP.slnx

# Inicia a API; o endereço aparece no console e o health check responde em /health
dotnet run --project backend/src/ERP.Api
```

## Convenções

- Commits no padrão [Conventional Commits](https://www.conventionalcommits.org/pt-br/), por exemplo `feat(pessoas): adiciona value object Cpf`.
- Uma branch por etapa (`etapa/NN-descricao`), revisada antes do merge na `main`.
- Formatação definida em `.editorconfig`.
