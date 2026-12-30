using ERP.Pessoas.Domain;

namespace ERP.Pessoas.Application.Alteracao;

/// <summary>Estado completo da pessoa, como chegou (D5 da atividade 6.1): o papel que não veio é retirado; a aptidão do vendedor informada é ignorada (RN-16).</summary>
public sealed record DadosAlteracaoPessoa
{
    public required DadosComunsPessoa Comuns { get; init; }

    public DadosCliente? Cliente { get; init; }

    public DadosFornecedor? Fornecedor { get; init; }

    public DadosVendedor? Vendedor { get; init; }

    public DadosTransportadora? Transportadora { get; init; }

    public DadosColaborador? Colaborador { get; init; }
}
