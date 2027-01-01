using ERP.Pessoas.Domain;

namespace ERP.Pessoas.Application.Alteracao;

/// <summary>Estado completo da pessoa, como chegou (D5 da atividade 6.1): o papel que não veio é retirado, e o endereço ou contato que não veio é removido; a aptidão do vendedor informada é ignorada (RN-16).</summary>
public sealed record DadosAlteracaoPessoa
{
    public required DadosComunsPessoa Comuns { get; init; }

    public DadosCliente? Cliente { get; init; }

    public DadosFornecedor? Fornecedor { get; init; }

    public DadosVendedor? Vendedor { get; init; }

    public DadosTransportadora? Transportadora { get; init; }

    public DadosColaborador? Colaborador { get; init; }

    /// <summary>Endereços enviados: com o id, alterados; sem o id, incluídos; os guardados que não vieram são removidos.</summary>
    public IReadOnlyList<EnderecoDaAlteracao> Enderecos { get; init; } = [];

    /// <summary>Contatos enviados, com a mesma regra dos endereços.</summary>
    public IReadOnlyList<ContatoDaAlteracao> Contatos { get; init; } = [];
}

/// <summary>Endereço enviado na alteração: com o id, alteração do endereço guardado; sem o id, inclusão (D8 da atividade 6.5).</summary>
public sealed record EnderecoDaAlteracao(Guid? Id, DadosEndereco Dados);

/// <summary>Contato enviado na alteração: com o id, alteração do contato guardado; sem o id, inclusão (D8 da atividade 6.5).</summary>
public sealed record ContatoDaAlteracao(Guid? Id, DadosContato Dados);
