# Procedimento: fechamento de atividade

> Como concluir uma atividade ou etapa, da versão consolidada até o push. As regras de Git
> estão no `CLAUDE.md` (seção Git); este procedimento define os passos. A seção 8 indica
> onde o build, os testes e a revisão de código entram na sequência. Cada passo que altera
> arquivos ou o Git depende de autorização explícita e separada do desenvolvedor.

## 1. Consolidação

- Reunir no rascunho de trabalho, fora do repositório, a versão consolidada de cada
  arquivo afetado, com todas as mudanças aprovadas na atividade.
- Apresentar a versão consolidada para revisão, um arquivo por vez, dividida em partes
  quando for extensa, e registrar cada aprovação.
- Incluir o roteiro quando o status, a próxima atividade ou uma decisão pendente mudar
  (`CLAUDE.md`, seção Roteiro do projeto).

## 2. Verificação

- Conferir as cópias aprovadas conforme o procedimento de verificação de documentos
  (`docs/processo/verificacao-de-documentos.md`).
- Apresentar o resultado e pedir autorização para aplicar.

## 3. Aplicação

- Copiar o conteúdo das cópias aprovadas para os arquivos oficiais.
- Usar a data efetiva da aplicação nas linhas de última atualização e de conclusão. As
  datas históricas de decisões, revisões e resoluções não mudam.
- Repetir a verificação nos arquivos aplicados, incluindo a comparação com as cópias
  aprovadas, e apresentar o resultado.

## 4. Stage

- `git add` com os arquivos explícitos.
- Conferir que só os arquivos esperados estão em stage, que `git diff --cached --check`
  não acusa avisos, que o conteúdo em stage é igual ao aprovado e que não há dados
  pessoais, credenciais nem caminhos locais.

## 5. Commit

- Mensagem no padrão Conventional Commits, gravada num arquivo e usada com
  `git commit -F`, sem a linha `Co-Authored-By`.
- Depois do commit, apresentar `git show --stat` e `git status`.

## 6. Integração de branches

- Uma branch `docs/<descricao>` criada a partir de outra branch volta para ela com
  `git merge --ff-only`.
- Se o fast-forward não for possível, interromper e apresentar a situação, sem outra
  forma de merge.
- Uma branch de etapa entra na `main` com `git merge --no-ff`, depois da revisão do diff
  e do `/code-review` (seção 8) e com o roteiro já atualizado na própria branch.
- As branches documentais e de etapa são mantidas depois da integração.

## 7. Push

- Push normal da branch, sem `--force`, `--all` ou `--mirror`.
- Depois do push, confirmar que a branch local e a remota apontam para o mesmo commit.

## 8. Build, testes e revisão de código

- A partir da Etapa 02, quando existirem projetos, cada commit compila e mantém verdes os
  testes existentes. Rodar o build e os testes antes do commit e apresentar o resultado
  (`CLAUDE.md`, seção Git).
- Commits só de documentação não exigem build.
- Antes do merge de uma etapa na `main`: revisão do diff e revisão de código com
  `/code-review`.

## 9. Interrupção

- Qualquer divergência entre o esperado e o encontrado interrompe o fechamento e é
  relatada ao desenvolvedor antes de continuar.
