using ERP.Pessoas.Application.Abstractions;
using ERP.Pessoas.Domain;
using ERP.SharedKernel;

namespace ERP.Pessoas.Application.FotoDaPessoa;

/// <summary>Remove a foto da pessoa (ADR 0007, seção 4), com sucesso também sem foto (D2): recusada para a pessoa excluída, com ou sem foto (D3); a de outra empresa e a inexistente, não encontradas.</summary>
/// <remarks>A pessoa é lida só para a verificação do domínio (D13) e não muda: a versão dela continua a mesma (D7 da atividade 6.7).</remarks>
public sealed class RemoverFotoHandler(
    IPessoaRepository pessoaRepository,
    IFotoPessoaRepository fotoPessoaRepository,
    IUnitOfWork unitOfWork)
{
    public async Task<Result> ExecutarAsync(RemoverFotoCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        // Outra operação gravou ou removeu a foto, ou apagou a pessoa, entre a leitura e a gravação (D20): de novo, uma vez, com o estado gravado; a pessoa apagada recebe o 404 (D7).
        for (int tentativa = 1; ; tentativa++)
        {
            Pessoa? pessoa = await pessoaRepository.ObterPorIdAsync(command.PessoaId, cancellationToken);
            if (pessoa is null)
            {
                return Result.Failure(ErrosDaPessoa.NaoEncontrada);
            }

            Result verificacao = pessoa.VerificarMudancaDeFoto();
            if (verificacao.IsFailure)
            {
                return verificacao;
            }

            // Sem foto, o estado pedido já existe: nada a gravar (D2).
            FotoPessoa? atual = await fotoPessoaRepository.ObterAsync(pessoa.Id, cancellationToken);
            if (atual is null)
            {
                return Result.Success();
            }

            fotoPessoaRepository.Remover(atual);

            try
            {
                await unitOfWork.SaveChangesAsync(cancellationToken);
                return Result.Success();
            }
            catch (ConflitoDeEdicaoException) when (tentativa == 1)
            {
                continue;
            }
            catch (ConflitoDeEdicaoException)
            {
                return Result.Failure(ErrosDaPessoa.ConflitoDeEdicao);
            }
        }
    }
}
