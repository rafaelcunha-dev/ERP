# ADR 0004: Exclusão lógica sem interceptor

- **Status:** Aceita
- **Data:** 2026-12-25
- **Substitui em parte:** [ADR 0002](0002-monolito-modular.md), seção 6, só o "soft
  delete" do conteúdo previsto do `ERP.BuildingBlocks.Infrastructure`. O restante do
  ADR 0002 continua valendo.

## Contexto

O [ADR 0002](0002-monolito-modular.md), seção 6, previa no
`ERP.BuildingBlocks.Infrastructure` um "interceptor de tenant e soft delete". O padrão
mais comum de exclusão lógica no EF Core é esse: o código remove o registro, e um
interceptor de `SaveChanges` troca a remoção por uma alteração que só o marca como
excluído.

No Cadastro de Pessoas, a exclusão tem três operações, definidas pelas RN-26 a RN-28 dos
[requisitos](../requisitos/cadastro-pessoas.md): a exclusão lógica, a restauração e a
exclusão definitiva. A exclusão lógica e a restauração são regras do domínio, com
pré-condições e recusas, e a exclusão definitiva precisa remover as linhas do banco. Um
interceptor que trocasse toda remoção por uma marca impediria a exclusão definitiva, ou
exigiria um desvio para ela.

O [ADR 0003](0003-multi-tenancy.md) já limita o interceptor de gravação às regras de
empresa (seção 3.3) e diz que a exclusão lógica é feita pelo `SaveChanges` (seção 3.5),
mas não declara a substituição do trecho do ADR 0002.

## Decisão

- A exclusão lógica é uma operação do domínio: a própria entidade muda a sua marca de
  excluída, e a alteração é gravada pelo `SaveChanges` como qualquer outra.
- A entidade com exclusão lógica é marcada com `ISoftDeletable`, do `ERP.SharedKernel`,
  que expõe só a leitura da marca (`Excluida`). A infraestrutura lê a marca, mas não a
  altera.
- Nenhum interceptor troca a remoção por exclusão lógica. O interceptor do
  `ERP.BuildingBlocks.Infrastructure` trata só a empresa (ADR 0003, seção 3.3).
- A remoção pelo `SaveChanges` é a exclusão definitiva. Se ela é permitida, quem decide é
  o domínio.
- O filtro nomeado de exclusão (ADR 0003, seção 3.2) é aplicado pelo helper do
  `ERP.BuildingBlocks.Infrastructure` a toda entidade `ISoftDeletable`.

## Alternativas consideradas

- **Interceptor que troca a remoção por exclusão lógica.** É o padrão mais comum e evita
  repetir a marcação em cada entidade. Rejeitado: impede a exclusão definitiva ou exige
  um desvio para ela, e tira do domínio uma regra de negócio com pré-condições.
- **Registrar a mudança só no roteiro.** Rejeitado: o ADR 0002 continuaria dizendo outra
  coisa, e uma decisão que vale para todos os módulos ficaria fora dos ADRs.

## Consequências

- **Benefícios:**
  - as regras de exclusão, restauração e exclusão definitiva ficam no domínio e são
    testadas sem banco;
  - a exclusão definitiva é uma remoção comum, com a cascata configurada no banco;
  - o interceptor fica menor, só com as regras de empresa.
- **Trade-offs:**
  - um `Remove` chamado por engano exclui o registro de forma física, sem um interceptor
    que o impeça; a proteção depende do domínio e da revisão;
  - cada módulo com exclusão lógica implementa a marca no próprio domínio.
- **Gatilho de revisão (novo ADR):** exclusões físicas por engano, ou a necessidade de
  registrar quem excluiu e quando, em vários módulos.
