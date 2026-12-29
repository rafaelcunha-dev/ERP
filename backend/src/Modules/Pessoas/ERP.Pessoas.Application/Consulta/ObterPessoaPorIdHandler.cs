using ERP.Pessoas.Application.Abstractions;
using ERP.SharedKernel;

namespace ERP.Pessoas.Application.Consulta;

/// <summary>Consulta uma pessoa pelo id (RF-10): a pessoa excluída vem só para leitura; a inexistente e a de outra empresa, não encontradas.</summary>
public sealed class ObterPessoaPorIdHandler(IPessoaConsultas pessoaConsultas)
{
    public async Task<Result<PessoaDto>> ExecutarAsync(ObterPessoaPorIdQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        PessoaDto? pessoa = await pessoaConsultas.ObterPorIdAsync(query.Id, cancellationToken);

        return pessoa is null ? Result<PessoaDto>.Failure(ErrosDaPessoa.NaoEncontrada) : Result<PessoaDto>.Success(pessoa);
    }
}
