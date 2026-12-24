namespace ERP.Pessoas.Domain;

/// <summary>Dados informados para o papel Vendedor (RN-18), como chegaram: a validação fica em <see cref="Pessoa.Cadastrar"/>.</summary>
public sealed record DadosVendedor
{
    /// <summary>Código do vendedor; a unicidade é verificada pela Application.</summary>
    public string? Codigo { get; init; }

    public string? NomeExibicao { get; init; }

    /// <summary>Comissão padrão em porcentagem; não informada (0) é o padrão, 0,00.</summary>
    public decimal ComissaoPadrao { get; init; }

    /// <summary>Meta mensal em reais; não informada (0) é o padrão, 0,00.</summary>
    public decimal MetaMensal { get; init; }

    /// <summary>Não informado (null) vale o padrão, ativo.</summary>
    public bool? Ativo { get; init; }

    public DateOnly? DataAdmissao { get; init; }

    /// <summary>Registro opcional: não altera a situação do vendedor.</summary>
    public DateOnly? DataInativacao { get; init; }
}
