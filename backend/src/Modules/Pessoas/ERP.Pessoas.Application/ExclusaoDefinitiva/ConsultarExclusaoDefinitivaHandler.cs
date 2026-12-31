using ERP.Pessoas.Application.Abstractions;
using ERP.Pessoas.Domain;
using ERP.SharedKernel;

namespace ERP.Pessoas.Application.ExclusaoDefinitiva;

/// <summary>Diz, antes da confirmação, se a exclusão definitiva removerá vínculos guardados (CA-368 e CA-369); recusa como a própria exclusão definitiva e não grava nada.</summary>
public sealed class ConsultarExclusaoDefinitivaHandler(IPessoaRepository pessoaRepository, IPessoaConsultas pessoaConsultas)
{
    public async Task<Result<ExclusaoDefinitivaDto>> ExecutarAsync(
        ConsultarExclusaoDefinitivaQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        // A pessoa é lida como na exclusão definitiva, para a recusa vir da mesma regra do domínio (RN-28; D8 da atividade 6.6).
        Pessoa? pessoa = await pessoaRepository.ObterPorIdAsync(query.Id, cancellationToken);
        if (pessoa is null)
        {
            return Result<ExclusaoDefinitivaDto>.Failure(ErrosDaPessoa.NaoEncontrada);
        }

        Result verificacao = pessoa.VerificarExclusaoDefinitiva();
        if (verificacao.IsFailure)
        {
            return Result<ExclusaoDefinitivaDto>.Failure(verificacao.Errors);
        }

        bool possuiVinculos = await pessoaConsultas.PossuiClientesComVinculoGuardadoAsync(pessoa.Id, cancellationToken);
        return Result<ExclusaoDefinitivaDto>.Success(new ExclusaoDefinitivaDto(possuiVinculos));
    }
}
