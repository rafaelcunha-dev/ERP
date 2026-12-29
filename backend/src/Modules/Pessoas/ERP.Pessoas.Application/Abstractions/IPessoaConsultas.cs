namespace ERP.Pessoas.Application.Abstractions;

/// <summary>Porta de leitura do Cadastro de Pessoas (ADR 0002, seções 3 e 4): projeta direto para DTO, sem carregar o agregado.</summary>
public interface IPessoaConsultas
{
    /// <summary>A pessoa da empresa atual com o id, inclusive a excluída (RF-10), ou null; a de outra empresa não é encontrada.</summary>
    Task<PessoaDto?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken);
}
