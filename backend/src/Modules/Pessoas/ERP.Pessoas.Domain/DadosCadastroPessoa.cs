namespace ERP.Pessoas.Domain;

/// <summary>Dados informados no cadastro de uma pessoa, como chegaram: a normalização e a validação ficam em <see cref="Pessoa.Cadastrar"/>.</summary>
public sealed record DadosCadastroPessoa
{
    public TipoPessoa Tipo { get; init; }

    /// <summary>Nome (pessoa física) ou razão social (pessoa jurídica).</summary>
    public string? Nome { get; init; }

    /// <summary>Nome fantasia (pessoa jurídica) ou apelido (pessoa física).</summary>
    public string? NomeFantasia { get; init; }

    /// <summary>RG (pessoa física) ou inscrição estadual (pessoa jurídica); ignorado quando há isenção.</summary>
    public string? RgInscricaoEstadual { get; init; }

    public bool IsentoInscricaoEstadual { get; init; }

    /// <summary>Data de nascimento (pessoa física) ou de fundação (pessoa jurídica).</summary>
    public DateOnly? DataNascimentoFundacao { get; init; }

    public string? Email { get; init; }

    /// <summary>Celular, com ou sem máscara.</summary>
    public string? Celular { get; init; }

    /// <summary>Telefone, com ou sem máscara.</summary>
    public string? Telefone { get; init; }

    /// <summary>CPF (pessoa física) ou CNPJ (pessoa jurídica), com ou sem máscara.</summary>
    public string? Documento { get; init; }
}
