using ERP.Pessoas.Application.Abstractions;
using ERP.Pessoas.Domain;
using ERP.SharedKernel;

namespace ERP.Pessoas.Application.ExclusaoDefinitiva;

/// <summary>Remove de vez a pessoa excluída (RN-28), com as suas partes e os vínculos guardados dos clientes, numa única gravação; a pessoa não excluída é recusada; a de outra empresa e a inexistente, não encontradas.</summary>
public sealed class ExcluirPessoaDefinitivamenteHandler(IPessoaRepository pessoaRepository, IUnitOfWork unitOfWork)
{
    public async Task<Result> ExecutarAsync(ExcluirPessoaDefinitivamenteCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        // Outra operação gravou a pessoa ou um cliente entre a leitura e a gravação (RNF-03): de novo, uma vez, com o estado gravado (D8 da atividade 6.6).
        for (int tentativa = 1; ; tentativa++)
        {
            Pessoa? pessoa = await pessoaRepository.ObterPorIdAsync(command.Id, cancellationToken);
            if (pessoa is null)
            {
                return Result.Failure(ErrosDaPessoa.NaoEncontrada);
            }

            Result verificacao = pessoa.VerificarExclusaoDefinitiva();
            if (verificacao.IsFailure)
            {
                return verificacao;
            }

            // Os vínculos guardados saem na mesma gravação da remoção (RN-28, operação única); cada cliente desfaz o seu pelo domínio.
            foreach (Pessoa cliente in await pessoaRepository.ObterClientesComVinculoGuardadoAsync(pessoa.Id, cancellationToken))
            {
                if (cliente.DesfazerVinculoGuardadoComVendedor(pessoa.Id).IsFailure)
                {
                    throw new InvalidOperationException("A leitura trouxe um cliente cujo vínculo guardado o domínio não desfaz.");
                }
            }

            pessoaRepository.Remover(pessoa);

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
