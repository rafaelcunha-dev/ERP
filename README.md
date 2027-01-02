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
| Frontend | Angular 22, TypeScript, Angular Material 22 |
| Testes | xUnit (backend), Vitest (frontend) |
| Documentação da API | OpenAPI 3.1, gerado pelo `Microsoft.AspNetCore.OpenApi` 10.0.16, só em desenvolvimento |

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

Os comandos do backend são executados a partir da raiz do repositório.

```bash
# Compila a solução (avisos, inclusive de estilo, viram erros)
dotnet build backend/ERP.slnx

# Executa os testes (executor Microsoft.Testing.Platform, definido em global.json)
dotnet test --solution backend/ERP.slnx

# Inicia a API; o endereço aparece no console, o health check responde em /health e, em desenvolvimento, o documento
# OpenAPI em /openapi/v1.json, sem token
dotnet run --project backend/src/ERP.Api
```

Os comandos do frontend são executados em `frontend/`.

```bash
# Instala as dependências exatamente como no package-lock.json
npm ci

# Inicia o ng serve em http://localhost:4200, com /api repassado à API em https://localhost:7118
npm start

# Compila a aplicação em dist/
npm run build

# Executa os testes (Vitest) uma vez
npm test -- --watch=false

# Verifica o código (ESLint; um aviso também reprova) e a formatação (Prettier)
npm run lint
npm run format:check
```

Os scripts de instalação de quatro dependências indiretas ficam negados no `package.json`: o Angular usa os
binários prontos, e o build e os testes não dependem deles.

## Comandos de administração

Empresas e usuários são mantidos por comandos executados pela própria API, sem servidor HTTP, enquanto não houver
permissões. A API executa o comando e encerra. A configuração exigida é a mesma do servidor, inclusive a chave do
token (ver "Configuração local").

```bash
dotnet run --project backend/src/ERP.Api -- identidade <comando> [argumentos]
```

| Comando | Argumentos |
|---|---|
| `cadastrar-empresa` | `--cnpj <CNPJ> --razao-social <razão social>` |
| `suspender-empresa`, `reativar-empresa`, `cancelar-empresa` | `--cnpj <CNPJ>` |
| `cadastrar-usuario` | `--cnpj <CNPJ da empresa> --nome <nome> --email <e-mail>` |
| `bloquear-usuario`, `desbloquear-usuario`, `redefinir-senha` | `--email <e-mail>` |

```bash
# Exemplos
dotnet run --project backend/src/ERP.Api -- identidade cadastrar-empresa --cnpj 12.345.678/0001-95 --razao-social "Empresa Exemplo Ltda"
dotnet run --project backend/src/ERP.Api -- identidade cadastrar-usuario --cnpj 12345678000195 --nome "Ana Souza" --email ana@empresa.com
```

- Os valores também podem ser informados como `--cnpj=<CNPJ>`.
- **Senha:** no cadastro de usuário e na redefinição, ela é pedida no terminal, sem aparecer na tela, e repetida para
  confirmação. Ela nunca é aceita como argumento, e a entrada redirecionada (arquivo ou pipe) é recusada.
- **Saída:** o resultado sai na saída padrão, e as recusas, na saída de erro, sem repetir o valor dos argumentos.
- **Códigos de saída:** `0` quando o comando é aceito; `1` quando é recusado por um argumento ou por uma regra; `2`
  quando a configuração é inválida ou ocorre um erro inesperado. Nos códigos 1 e 2, nada é gravado.

## Medição de desempenho

O executor `backend/tools/ERP.Desempenho` mede as operações do RNF-04 sobre uma base de 1.000.000 de pessoas (10
empresas com 100.000 cada, 10% excluídas). Ele usa o SQL Server Express local (`.\SQLEXPRESS`, autenticação do
Windows) e o banco `ERP_Desempenho`, separado do banco de desenvolvimento. A Api roda em memória, em `Production`,
sem servidor HTTP.

```bash
# Recria o banco ERP_Desempenho, aplica as migrations, grava a base e confere as contagens por tabela e por empresa
# (cerca de 25 minutos e 4 GB)
dotnet run --project backend/tools/ERP.Desempenho -c Release -- gerar

# Mede cada operação (10 aquecimentos e 100 medições) e compara o percentil 95 com os limites (cerca de 2 minutos)
dotnet run --project backend/tools/ERP.Desempenho -c Release -- medir
```

- **Destrutivo:** o `gerar` apaga o banco `ERP_Desempenho` e o cria de novo. O `medir` remove as pessoas que cria.
- **Relatório:** o `medir` escreve na saída padrão a máquina, a versão do SQL Server, o estado dos índices e o p50, o
  p95 e o máximo de cada operação.
- **Códigos de saída:** `0` quando a base confere (`gerar`) ou quando todos os limites são atendidos (`medir`); `1`
  quando a conferência diverge, a base passa de 10 GB, algum limite não é atendido ou o comando não é reconhecido. Um
  erro inesperado, como uma resposta da Api diferente da esperada, encerra com a exceção e outro código diferente de
  zero.

## Convenções

- Commits no padrão [Conventional Commits](https://www.conventionalcommits.org/pt-br/), por exemplo `feat(pessoas): adiciona value object Cpf`.
- Uma branch por etapa (`etapa/NN-descricao`), revisada antes do merge na `main`.
- Formatação definida em `.editorconfig`; no frontend, aplicada e conferida pelo Prettier.
