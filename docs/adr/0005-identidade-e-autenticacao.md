# ADR 0005: Identidade e autenticação

- **Status:** Proposta
- **Data:** 2026-12-27
- **Substitui em parte:** [ADR 0002](0002-monolito-modular.md), seção 1, só a proibição
  do ASP.NET Core na Infrastructure, para o namespace `Microsoft.AspNetCore.Identity` no
  `ERP.Identidade.Infrastructure` (seção 3 deste ADR). O restante do ADR 0002 continua
  valendo.

## Contexto

O [ADR 0003](0003-multi-tenancy.md) definiu que a empresa de cada requisição vem só de
um claim do JWT emitido pela própria API (seção 2.2) e que o vínculo entre o usuário e a
empresa é verificado na emissão do token (seção 2.3). Ele deixou para a Etapa 05 a forma
dos projetos de plataforma que guardam as empresas e os usuários (seção 1.4), o prazo do
token, a renovação e um eventual bloqueio imediato (seção 2.3).

As regras de empresas, usuários, login, renovação e saída estão nos
[requisitos da identidade](../requisitos/identidade.md). Este ADR registra o mecanismo
técnico que as sustenta.

Forças envolvidas:

- **Login sem empresa:** o login acontece antes de existir um token, portanto sem
  empresa no `ITenantContext`. Se o usuário fosse uma entidade com dono, a busca do login
  exigiria a empresa enviada pelo cliente ou o filtro de empresa desligado, e o ADR 0003
  proíbe os dois (seções 2.2 e 3.5).
- **Código de segurança:** o hash de senha e os tokens são fáceis de implementar errado;
  uma implementação mantida e auditada é preferível a código próprio.
- **Repositório público:** nenhum segredo pode ficar versionado.
- **Vida curta e uso contínuo:** um token curto limita o dano de um roubo, mas exige
  renovação para não interromper o trabalho do usuário.

## Decisão

### 1. Módulo de plataforma Identidade

- As empresas e os usuários ficam nos projetos `ERP.Identidade.Domain`,
  `ERP.Identidade.Application` e `ERP.Identidade.Infrastructure`, em
  `backend/src/Modules/Identidade/`, com o `IdentidadeDbContext` no schema `identidade`.
- **Plataforma pela responsabilidade:** a Identidade não trata de regra de negócio do
  ERP, e todos os módulos dependem do token que ela emite, e não do seu código. Isso
  completa o ADR 0003, seção 1.4, que deixou essa forma para a Etapa 05, sem
  substituí-lo.
- **Módulo pela estrutura:** a Identidade segue as camadas, as referências, a
  visibilidade e as fronteiras do [ADR 0002](0002-monolito-modular.md), verificadas
  pelos mesmos testes de arquitetura. Nenhum módulo de negócio referencia a Identidade.
- A Api valida o token e implementa o `ITenantContext` lendo o claim da empresa
  (ADR 0002, seção 6).

### 2. Empresa e usuário fora do isolamento

- A empresa e o usuário são tabelas de plataforma do schema `identidade`: não são
  `ITenantOwned` e não recebem os filtros nem o interceptor do ADR 0003. O
  `IdentidadeDbContext` não herda do `TenantDbContext`.
- O usuário referencia a empresa por chave estrangeira dentro do schema `identidade`. O
  `Id` da empresa é o `TenantId` dos módulos.
- O identificador de login é único no sistema, entre os usuários de todas as empresas
  (DECISÃO-ID-01 e RN-ID-05 dos requisitos da identidade).
- O login busca o usuário pelo identificador, sem empresa no contexto, confere a senha e
  a situação do usuário e da empresa (ADR 0003, seção 2.3) e emite o token com a empresa
  do usuário.

### 3. Hash de senha

- O hash é feito pelo `PasswordHasher<T>` (pacote `Microsoft.Extensions.Identity.Core`),
  no `ERP.Identidade.Infrastructure`, atrás de uma porta da Application.
- O algoritmo é o PBKDF2 com HMAC-SHA512, com sal aleatório e comparação em tempo
  constante. O formato é versionado: guarda os parâmetros e indica quando um hash precisa
  ser refeito.
- O número de iterações é o recomendado pela OWASP para esse algoritmo (210.000),
  definido nas opções.
- **Exceção ao ADR 0002, seção 1:** o `PasswordHasher<T>` fica no namespace
  `Microsoft.AspNetCore.Identity`. A regra de arquitetura que proíbe o ASP.NET Core na
  Infrastructure admite só esse namespace e só nesse projeto. O restante de
  `Microsoft.AspNetCore` continua proibido em toda Infrastructure, inclusive na da
  Identidade, e a exceção é coberta por teste.

### 4. Emissão e validação do token

- **Emissão:** `JsonWebTokenHandler` (`Microsoft.IdentityModel.JsonWebTokens`), no
  `ERP.Identidade.Infrastructure`, atrás de uma porta da Application. A emissão não
  depende do HTTP e é testada sem servidor.
- **Conteúdo:** o token traz exatamente uma empresa, a do usuário (ADR 0003, seção 2.2),
  e não traz a senha, o hash da senha nem o token de renovação.
- **Assinatura:** HS256, com uma chave de pelo menos 256 bits.
- **Validação:** JwtBearer (`Microsoft.AspNetCore.Authentication.JwtBearer`), na Api.
  São conferidos o emissor, o público, o prazo, a assinatura e o algoritmo; o prazo é
  conferido sem tolerância de relógio (RN-ID-11).
- **Políticas de autorização:**
  - a política padrão exige token em todo endpoint; só os endpoints declarados
    anônimos, como o health check e o login, dispensam o token;
  - a política da empresa exige o claim da empresa, presente e com um `Guid` válido;
  - as respostas 401 e 403 do ADR 0003, seção 2.2, saem dessas políticas, sem código
    próprio de resposta.

### 5. Chave de assinatura

- A chave fica fora do repositório: user-secrets no desenvolvimento e variável de
  ambiente nos demais ambientes. Os testes geram a própria chave.
- A Api não inicia sem uma chave de pelo menos 256 bits, e a mensagem de erro não mostra
  o valor da chave.
- A configuração da chave é documentada no README.

### 6. Sessão: token de acesso, renovação e saída

Os prazos e os efeitos para o usuário estão nos requisitos da identidade (RN-ID-11,
RN-ID-12, RF-ID-02, RF-ID-03 e RN-ID-17). Esta seção registra o mecanismo.

- **Token de acesso:** JWT de vida curta e autocontido; a Api o aceita sem consultar o
  banco até ele expirar.
- **Sessão:** cada login abre uma sessão, guardada no schema `identidade`, com prazo
  contado a partir do login; a renovação não estende esse prazo.
- **Token de renovação:** cada sessão tem um token de renovação vigente, guardado só como
  hash: o banco não tem o valor que o cliente apresenta.
- **Rotação:** cada renovação confere de novo a sessão, a empresa e o usuário (ADR 0003,
  seção 2.3), emite um novo token de acesso e um novo token de renovação, e o token de
  renovação anterior deixa de valer.
- **Reúso:** um token de renovação já trocado, apresentado de novo, encerra a sessão
  inteira (RN-ID-12), como recomenda a RFC 9700 (*OAuth 2.0 Security Best Current
  Practice*).
- **Encerramento:** a saída encerra a sessão atual (RF-ID-03), e a redefinição de senha
  encerra todas as sessões do usuário (RN-ID-17).
- **Sem bloqueio imediato:** o vínculo não é conferido a cada requisição. Um bloqueio, a
  saída ou o encerramento da sessão só alcançam o token de acesso quando ele expira.
  Isso resolve o ponto que o ADR 0003, seção 2.3, deixou para a Etapa 05.

## Alternativas consideradas

- **Usuário com dono e CNPJ no login.** A empresa viria do body, contra a regra de que
  ela nunca vem do cliente (ADR 0003, seção 2.2); exigiria um ADR com a exceção e cuidado
  para não revelar se o CNPJ existe.
- **Usuário com dono e busca do login desligando o filtro de empresa.** Proibida pelo
  ADR 0003, seção 3.5.
- **Um único projeto `ERP.Identidade`, sem camadas.** Misturaria domínio e EF Core, e os
  testes de arquitetura não o reconheceriam como módulo.
- **Identidade dentro da `ERP.Api`.** Poria domínio e EF Core no composition root
  (ADR 0002, seção 1).
- **PBKDF2 da biblioteca do .NET com formato próprio.** Exigiria escrever, revisar e
  testar código de segurança próprio: formato, versão, comparação em tempo constante e
  troca de parâmetros.
- **Argon2id por pacote da comunidade.** Pacote novo, sem manutenção da Microsoft, sem um
  problema concreto que o PBKDF2 com as iterações recomendadas não resolva.
- **ASP.NET Core Identity completo.** Traz tabelas, papéis e telas próprias, prende o
  usuário à classe `IdentityUser`, e o `MapIdentityApi` emite um token próprio, e não um
  JWT, contrariando o ADR 0003, seção 2.2.
- **Exceção do hash tratada como não conflito com o ADR 0002**, porque o pacote é
  `Microsoft.Extensions.Identity.Core`. O namespace é `Microsoft.AspNetCore.Identity`, o
  teste de arquitetura o recusa, e o ADR 0002 continuaria dizendo o contrário.
- **Assinatura assimétrica (RS256 ou ES256) desde já.** Exigiria par de chaves, formato e
  rotação, sem outro sistema que precise validar os tokens.
- **Emissão e validação do token, ambas na Api.** O login da Application dependeria da
  Api, ou a regra do login sairia da Application.
- **Chave no `appsettings.Development.json`.** Ficaria pública no repositório.
- **Cofre de segredos na nuvem.** Infraestrutura sem um ambiente publicado que a
  justifique.
- **Token de acesso longo, sem renovação.** Não seria vida curta: um usuário bloqueado
  manteria o acesso por horas.
- **Token curto nesta etapa, com a renovação só no frontend (Etapa 07).** A Etapa 07
  voltaria à identidade, a este ADR e aos testes desta etapa.
- **Bloqueio imediato, com o vínculo conferido a cada requisição.** O ADR 0003 só o
  justifica se virar requisito, e nenhum requisito o pede.

## Consequências

- **Benefícios:**
  - o login funciona sem empresa no contexto, sem exceção ao isolamento e sem empresa
    enviada pelo cliente;
  - o mecanismo de isolamento do ADR 0003 continua sem desvios;
  - o hash de senha e os tokens usam implementações mantidas pela Microsoft, sem
    criptografia própria;
  - a emissão do token é testada sem servidor, e a validação e as respostas 401 e 403
    saem da configuração;
  - nenhum segredo fica no repositório, e a falta da chave aparece na inicialização;
  - um token de acesso roubado vale só até expirar, e o reúso de um token de renovação
    encerra a sessão;
  - os prazos mudam nos requisitos e na configuração, sem um novo ADR.
- **Trade-offs:**
  - três projetos para pouco conteúdo no início;
  - quem tem usuário em duas empresas precisa de dois identificadores de login;
  - uma consulta restrita a uma empresa nas tabelas da identidade filtra a empresa de
    forma explícita, com teste próprio, porque elas não têm o filtro global;
  - uma exceção na regra de arquitetura da Infrastructure;
  - a mesma chave assina e valida os tokens;
  - cada máquina de desenvolvimento configura a própria chave;
  - um bloqueio só alcança o token de acesso em uso quando ele expira;
  - uma tabela de sessões e dois fluxos a mais, a renovação e a saída;
  - a forma de o frontend guardar o token de renovação fica para a Etapa 07
    (PENDÊNCIA-18 do roteiro).
- **Gatilhos de revisão (novo ADR):**
  - outro sistema precisa validar os tokens → assinatura assimétrica;
  - o bloqueio imediato vira requisito → verificação do vínculo a cada requisição;
  - o PBKDF2 deixa de ser recomendado para senhas → outro algoritmo de hash.
