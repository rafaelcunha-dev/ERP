# ADR 0009: Sessão no navegador

- **Status:** Aceita
- **Data:** 2027-01-01

## Contexto

O [ADR 0005](0005-identidade-e-autenticacao.md), seção 6, definiu a sessão: um token de
acesso de vida curta, um token de renovação trocado a cada renovação e o reúso de um
token já trocado encerrando a sessão inteira (RN-ID-12 dos
[requisitos da identidade](../requisitos/identidade.md)). Ele deixou para a Etapa 07 a
forma de o frontend guardar o token de renovação (PENDÊNCIA-18 do
[roteiro](../roteiro.md)). Na Etapa 05, o token de renovação passou a ir e voltar no
corpo JSON do login, da renovação e da saída, e a etapa do frontend ficou de reavaliar o
cookie `HttpOnly`.

Este ADR completa o ADR 0005 sem substituí-lo: o mecanismo da sessão continua o mesmo, e
muda só o transporte do token de renovação entre o navegador e a Api.

Forças envolvidas:

- **Alcance do JavaScript (XSS):** um script injetado na página lê tudo o que o
  JavaScript lê: a memória, o `sessionStorage` e o `localStorage`. O token de renovação
  vale até o fim da sessão, 12 horas desde o login, e o token de acesso, 15 minutos
  (RN-ID-11).
- **Uso contínuo:** o ERP fica aberto o dia todo, é recarregado e usado em várias abas;
  pedir a senha a cada recarga ou a cada aba nova pesa no trabalho.
- **Rotação entre abas:** as abas compartilham a sessão; duas renovações ao mesmo tempo,
  com o mesmo token, fariam a segunda parecer um reúso e encerrariam a sessão
  (RN-ID-12).
- **Pedido forjado (CSRF):** o navegador anexa o cookie sozinho, inclusive aos pedidos
  iniciados por outro site; um cookie exige uma defesa que o corpo JSON não exigia.

## Decisão

### 1. Token de acesso só na memória

O frontend guarda o token de acesso e o prazo dele só na memória do serviço da sessão,
nunca no `sessionStorage`, no `localStorage` ou em cookie. Ao abrir ou recarregar a
página, a sessão é restaurada por uma renovação pelo cookie (seção 2).

### 2. Token de renovação em cookie

- O login e a renovação aceitos gravam o token de renovação no cookie `erp-renovacao`,
  com:
  - `HttpOnly`: o JavaScript não lê o cookie;
  - `Secure`: o cookie só vai por HTTPS ([ADR 0008](0008-conexao-so-por-https.md));
  - `SameSite=Strict`: o navegador não o envia nos pedidos iniciados por outro site;
  - `Path=/api/identidade`: o cookie vai só às rotas de login, renovação e saída;
  - prazo no fim da sessão, 12 horas desde o login (RN-ID-11), informado pela
    Application na resposta do login e da renovação.
- O corpo da resposta do login e da renovação traz o token de acesso, o prazo dele, o
  nome do usuário e a razão social da empresa, sem o token de renovação e sem o fim da
  sessão.
- A renovação e a saída leem o token de renovação só do cookie, sem corpo. A renovação
  sem o cookie é recusada com a mensagem de um token que o sistema não emitiu
  (RN-ID-13); a saída sem o cookie responde com sucesso, sem mudar nada (RF-ID-03).
- A saída apaga o cookie.
- As regras da sessão não mudam: a mudança fica na Api, e a Application só passa a
  informar o fim da sessão, usado no prazo do cookie.

### 3. Cabeçalho próprio contra CSRF

- A renovação e a saída exigem o cabeçalho `X-ERP-Sessao`, com qualquer valor; o
  frontend envia `1`.
- Sem o cabeçalho, a requisição é recusada com 400, no formato do
  [ADR 0006](0006-formato-das-recusas-da-api.md), seção 1, com o erro
  `Requisicao.CabecalhoDeSessaoAusente`, antes de o cookie ser lido: a sessão não muda.
- Um formulário ou um link de outro site não consegue enviar um cabeçalho próprio, e um
  script de outra origem só conseguiria com CORS, que a Api não libera. O
  `SameSite=Strict` já barra o cookie nos pedidos de outro site; o cabeçalho cobre
  também os pedidos do mesmo site vindos de outra origem.
- O login não exige o cabeçalho: ele não lê o cookie, e um pedido forjado não usa a
  sessão de ninguém.

### 4. Renovações de abas diferentes, uma de cada vez

As abas da mesma origem compartilham o cookie e, portanto, a sessão. O frontend faz cada
renovação dentro de um bloqueio do navegador (`navigator.locks`), com o mesmo nome em
todas as abas: a renovação de uma aba só começa depois de a outra terminar e já usa o
cookie novo. Assim, a rotação não é confundida com um reúso (RN-ID-12).

### 5. Mesma origem ou mesmo site

- **Premissa da publicação:** o frontend e a API ficam na mesma origem ou no mesmo site.
  Em sites diferentes, o `SameSite=Strict` impede o envio do cookie.
- **Desenvolvimento:** o proxy do `ng serve` põe o frontend e a API na mesma origem
  (`http://localhost:4200`), e o trecho do proxy até a API é HTTPS (ADR 0008). Os
  navegadores tratam `localhost` como contexto seguro e aceitam o cookie `Secure` nele;
  o fluxo real é verificado manualmente na Etapa 07.

### 6. Fora deste ADR

- A publicação: origem, domínio, servidor e os cabeçalhos encaminhados (ADR 0008,
  seção 5).
- O CORS: continua fechado; um frontend em outro site pede um novo ADR.
- As defesas da página contra XSS, como a política de segurança de conteúdo, que ficam
  para a etapa da publicação ou para quando surgir a necessidade.

## Alternativas consideradas

- **Os dois tokens só na memória, com o contrato atual.** Rejeitado: recarregar a página
  ou abrir outra aba exige novo login, o que pesa num ERP usado o dia todo, e um XSS
  ainda lê o token enquanto a página está aberta.
- **Token de renovação no `sessionStorage`.** Rejeitado: um XSS leva o token, válido por
  até 12 horas; duplicar a aba copia o token, e a rotação encerra a sessão.
- **Token de renovação no `localStorage`.** Rejeitado: o pior caso de XSS, com o token
  gravado no disco e as abas disputando a rotação.
- **Prazo fixo de 12 horas a cada gravação, calculado na Api.** Rejeitado: repete na Api
  a duração que está no Domain, e o cookie sobrevive à sessão.
- **Cookie sem prazo, que dura enquanto o navegador está aberto.** Rejeitado: fechar o
  navegador encerra a sessão antes das 12 horas.
- **Nome do cookie com o prefixo `__Host-`.** Impossível: o prefixo exige `Path=/`.

## Consequências

- **Benefícios:**
  - o token de renovação fica fora do alcance do JavaScript: um XSS não o leva para usar
    depois que a página fecha;
  - a sessão sobrevive à recarga da página e vale em várias abas;
  - o reúso de um token de renovação continua detectado (RN-ID-12), sem falso alarme
    entre abas;
  - o frontend não guarda nem manipula o token de renovação.
- **Trade-offs:**
  - a Api e os testes do login, da renovação e da saída mudam, e a Application passa a
    informar o fim da sessão;
  - a renovação e a saída pedem a defesa contra CSRF;
  - a publicação fica presa à mesma origem ou ao mesmo site;
  - enquanto a página está aberta, um XSS ainda lê o token de acesso e pode pedir
    renovações pela própria página;
  - todo cliente da renovação e da saída, inclusive os testes, precisa tratar o cookie e
    o cabeçalho.
- **Gatilhos de revisão (novo ADR):**
  - o frontend e a API em sites diferentes;
  - um cliente fora do navegador, como um aplicativo, que precise do token de renovação
    no corpo;
  - um navegador que o ERP precise atender sem `navigator.locks`.
