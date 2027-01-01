using ERP.Pessoas.Application.Abstractions;
using ERP.Pessoas.Domain;
using ERP.SharedKernel;

namespace ERP.Pessoas.Application.Restauracao;

/// <summary>Restaura a pessoa excluída (RN-27): recusada para a pessoa não excluída e com valor único em uso; com o vínculo desfeito, responde com o aviso; a de outra empresa e a inexistente, não encontradas.</summary>
public sealed class RestaurarPessoaHandler(
    IPessoaRepository pessoaRepository,
    IUnitOfWork unitOfWork,
    IPessoaConsultas pessoaConsultas)
{
    private static readonly AvisoDto _clienteSemVendedorResponsavel =
        new("Cliente.VendedorResponsavel.Desfeito", "O cliente ficou sem vendedor responsável.");

    public async Task<Result<RestauracaoDto>> ExecutarAsync(RestaurarPessoaCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        // Outra operação gravou a pessoa, a vendedora protegida ou um valor único (RNF-03): de novo, uma vez, com o estado gravado (D7 da atividade 6.6).
        for (int tentativa = 1; ; tentativa++)
        {
            Pessoa? pessoa = await pessoaRepository.ObterPorIdAsync(command.Id, cancellationToken);
            if (pessoa is null)
            {
                return Result<RestauracaoDto>.Failure(ErrosDaPessoa.NaoEncontrada);
            }

            // A pessoa não excluída é recusada pelo domínio, sem consultas.
            if (!pessoa.Excluida)
            {
                return Result<RestauracaoDto>.Failure(
                    pessoa.Restaurar(VerificacoesDoCadastro.SemValoresEmUso, vendedorResponsavelExercePapel: false).Errors);
            }

            VerificacoesDoCadastro unicidade = await pessoaConsultas.VerificarUnicidadeAsync(
                pessoa.ValoresParaRestaurar(), pessoa.Id, cancellationToken);

            // Só o vínculo do Cliente exercido com outra pessoa é avaliado (CA-364 e CA-367); a vendedora é protegida antes da consulta (D2).
            Guid? outroVendedor = pessoa.Cliente is { Retirado: false, VendedorResponsavelId: Guid id } && id != pessoa.Id
                ? id
                : null;
            bool exercePapel = false;
            if (outroVendedor is Guid vendedorId)
            {
                await pessoaRepository.ProtegerVendedorAsync(vendedorId, cancellationToken);
                exercePapel = await pessoaConsultas.VendedorExercePapelAsync(vendedorId, cancellationToken);
            }

            Result restauracao = pessoa.Restaurar(unicidade, exercePapel);
            if (restauracao.IsFailure)
            {
                return Result<RestauracaoDto>.Failure(restauracao.Errors);
            }

            // O domínio decide desfazer o vínculo (RN-27); a Application só informa o resultado (CA-362 e CA-366).
            AvisoDto[] avisos = outroVendedor is not null && pessoa.Cliente?.VendedorResponsavelId is null
                ? [_clienteSemVendedorResponsavel]
                : [];

            try
            {
                await unitOfWork.SaveChangesAsync(cancellationToken);
                return Result<RestauracaoDto>.Success(new RestauracaoDto(avisos));
            }
            catch (Exception erro) when (erro is ConflitoDeEdicaoException or ValorUnicoEmUsoException)
            {
                if (tentativa > 1)
                {
                    return Result<RestauracaoDto>.Failure(ErrosDaPessoa.ConflitoDeEdicao);
                }
            }
        }
    }
}
