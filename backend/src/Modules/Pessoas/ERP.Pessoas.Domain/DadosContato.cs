namespace ERP.Pessoas.Domain;

/// <summary>Dados informados para um contato (RN-23), como chegaram: a normalização e a validação ficam na <see cref="Pessoa"/>, no cadastro, na inclusão e na alteração.</summary>
public sealed record DadosContato
{
    public string? Nome { get; init; }

    public string? Departamento { get; init; }

    public string? Email { get; init; }

    /// <summary>Celular, com ou sem máscara.</summary>
    public string? Celular { get; init; }

    /// <summary>Telefone, com ou sem máscara.</summary>
    public string? Telefone { get; init; }
}
