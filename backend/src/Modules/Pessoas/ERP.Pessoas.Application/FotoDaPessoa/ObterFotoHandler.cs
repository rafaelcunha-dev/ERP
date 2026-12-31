using ERP.Pessoas.Application.Abstractions;
using ERP.SharedKernel;

namespace ERP.Pessoas.Application.FotoDaPessoa;

/// <summary>Lê a foto da pessoa (ADR 0007, seção 4; D19 da atividade 6.7), também da excluída (D3): a pessoa sem foto e a não encontrada recebem 404 com códigos diferentes (D2).</summary>
public sealed class ObterFotoHandler(IPessoaConsultas pessoaConsultas)
{
    public async Task<Result<FotoDto>> ExecutarAsync(ObterFotoQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        FotoDto? foto = await pessoaConsultas.ObterFotoAsync(query.PessoaId, cancellationToken);
        if (foto is not null)
        {
            return Result<FotoDto>.Success(foto);
        }

        // Só sem foto: a segunda consulta separa a pessoa sem foto da não encontrada (D19).
        return await pessoaConsultas.PessoaExisteAsync(query.PessoaId, cancellationToken)
            ? Result<FotoDto>.Failure(ErrosDaPessoa.FotoNaoEncontrada)
            : Result<FotoDto>.Failure(ErrosDaPessoa.NaoEncontrada);
    }
}
