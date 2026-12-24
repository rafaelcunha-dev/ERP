namespace ERP.Pessoas.Domain;

/// <summary>Dados informados para o papel Colaborador (RN-20), como chegaram: a validação fica em <see cref="Pessoa.Cadastrar"/>.</summary>
public sealed record DadosColaborador
{
    /// <summary>Cargo ou função.</summary>
    public string? Cargo { get; init; }

    /// <summary>Salário em reais; sem valor padrão: não informado (null). Dado confidencial (RNF-02).</summary>
    public decimal? Salario { get; init; }

    public DateOnly? DataAdmissao { get; init; }
}
