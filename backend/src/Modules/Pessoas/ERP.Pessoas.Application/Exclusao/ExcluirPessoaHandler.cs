using ERP.Pessoas.Application.Abstractions;
using ERP.Pessoas.Domain;
using ERP.SharedKernel;

namespace ERP.Pessoas.Application.Exclusao;

/// <summary>Exclui a pessoa logicamente (RN-26): recusada para a pessoa já excluída e para o vendedor com clientes vinculados (RN-16); a de outra empresa e a inexistente, não encontradas.</summary>
public sealed class ExcluirPessoaHandler(
    IPessoaRepository pessoaRepository,
    IUnitOfWork unitOfWork,
    IPessoaConsultas pessoaConsultas)
{
    public async Task<Result> ExecutarAsync(ExcluirPessoaCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        // Outra operação gravou a pessoa entre a leitura e a gravação (RNF-03): de novo, uma vez, com o estado gravado (D6 da atividade 6.6).
        for (int tentativa = 1; ; tentativa++)
        {
            Pessoa? pessoa = await pessoaRepository.ObterPorIdAsync(command.Id, cancellationToken);
            if (pessoa is null)
            {
                return Result.Failure(ErrosDaPessoa.NaoEncontrada);
            }

            // A pessoa já excluída é recusada pelo domínio sem consultar os clientes; o vínculo consigo mesma não conta (CA-357).
            bool possuiOutrosClientesVinculados = !pessoa.Excluida
                && await pessoaConsultas.PossuiOutrosClientesVinculadosAsync(pessoa.Id, cancellationToken);

            Result exclusao = pessoa.Excluir(possuiOutrosClientesVinculados);
            if (exclusao.IsFailure)
            {
                return exclusao;
            }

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
