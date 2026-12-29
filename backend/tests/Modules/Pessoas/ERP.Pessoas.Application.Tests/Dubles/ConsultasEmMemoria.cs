using ERP.Pessoas.Application.Abstractions;

namespace ERP.Pessoas.Application.Tests.Dubles;

/// <summary>Consultas em memória: devolvem a pessoa guardada pelo teste, como a projeção da Infrastructure.</summary>
internal sealed class ConsultasEmMemoria : IPessoaConsultas
{
    public List<PessoaDto> Pessoas { get; } = [];

    public List<Guid> IdsProcurados { get; } = [];

    public Task<PessoaDto?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken)
    {
        IdsProcurados.Add(id);
        return Task.FromResult(Pessoas.SingleOrDefault(p => p.Id == id));
    }
}
