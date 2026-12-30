# ADR 0008: Conexão só por HTTPS

- **Status:** Aceita
- **Data:** 2026-12-30

## Contexto

O RNF-02 dos [requisitos](../requisitos/cadastro-pessoas.md) determina que os dados do
módulo trafeguem só por conexão criptografada (HTTPS), e o CA-442 exige que nenhum dado do
módulo seja devolvido por uma conexão sem criptografia.

A Api usa o redirecionamento do ASP.NET Core (`UseHttpsRedirection`), que veio do modelo
do projeto. Ele não atende ao requisito:

- só redireciona quando conhece a porta HTTPS; sem ela, registra um aviso e atende a
  requisição por HTTP, como no `dotnet run` com o perfil `http`, o primeiro do
  `launchSettings.json`, e no servidor de teste;
- mesmo quando redireciona, o cliente já enviou o token, a senha ou os dados sem
  criptografia, e o cliente HTTP segue o redirecionamento sem avisar, o que esconde o
  erro de configuração.

A documentação do ASP.NET Core recomenda que uma API não escute em HTTP ou recuse a
requisição HTTP com 400, sem atendê-la.

## Decisão

### 1. Recusa da requisição sem HTTPS

Toda requisição que não chega por HTTPS é recusada com 400, no formato do
[ADR 0006](0006-formato-das-recusas-da-api.md), seção 1, com o erro
`Requisicao.ConexaoSemHttps`. A recusa acontece no início do pipeline, antes da
autenticação, do limite de tentativas e dos controllers: nenhuma operação é executada e
nenhum dado é devolvido. Vale para todas as rotas, de todos os módulos, inclusive o
`/health`.

### 2. Sem redirecionamento

O `UseHttpsRedirection` sai do pipeline. O HSTS não é usado: ele orienta navegadores, e a
Api não serve páginas.

### 3. Desenvolvimento

O perfil `http` sai do `launchSettings.json`, e o `dotnet run` passa a usar o perfil
`https`, que escuta em HTTPS e também em HTTP; em HTTP, responde com a recusa da seção 1.
O certificado de desenvolvimento do .NET precisa ser confiável na máquina
(`dotnet dev-certs https --trust`).

### 4. Testes

Os testes da Api usam `https://localhost`. O CA-442 é provado por uma requisição HTTP a
cada rota do módulo, lida da tabela de rotas, como no TESTE-01.

### 5. Fora deste ADR

- A publicação atrás de um servidor que encerre o HTTPS antes da Api: os cabeçalhos
  encaminhados (`UseForwardedHeaders`) entram na etapa da publicação, que precisa
  confirmar que a Api enxerga a requisição original como HTTPS.
- O certificado de produção e os endereços do servidor.
- O modo comando da Api (RF-ID-04), que não recebe requisições HTTP.

## Alternativas consideradas

- **Manter o redirecionamento, com a porta HTTPS configurada.** Rejeitado: sem a porta
  conhecida, a Api atende por HTTP, e o teste provaria só a configuração que ele mesmo
  monta.
- **Não escutar em HTTP, só com a configuração do servidor.** Rejeitado: a garantia
  depende só da configuração, e o servidor de teste não tem endereços: o CA-442 ficaria
  sem teste automatizado.
- **Liberar o `/health` por HTTP.** Rejeitado: cria uma exceção na regra sem um
  monitoramento que precise dela.
- **Fechar a conexão sem resposta.** Rejeitado: o cliente não sabe o motivo da recusa.

## Consequências

- **Benefícios:**
  - a garantia está no código e vale com qualquer configuração do servidor;
  - o erro de configuração aparece na primeira chamada, no mesmo formato das demais
    recusas;
  - o CA-442 é provado em cada rota do módulo, inclusive nas que ainda vão ser criadas.
- **Trade-offs:**
  - o `/health` também exige HTTPS, e o monitoramento precisa usá-lo;
  - o desenvolvimento depende do certificado de desenvolvimento confiável;
  - a recusa não desfaz o envio: o que o cliente mandou por HTTP já passou sem
    criptografia.
- **Gatilho de revisão (novo ADR):** a publicação atrás de um servidor que encerre o
  HTTPS, ou um cliente que só consiga falar HTTP numa rede confiável.
