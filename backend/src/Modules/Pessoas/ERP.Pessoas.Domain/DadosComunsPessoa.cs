namespace ERP.Pessoas.Domain;

/// <summary>Dados comuns de uma pessoa, como chegaram, sem papéis, endereços e contatos: o cadastro e a alteração aplicam as mesmas regras (RN-24).</summary>
public sealed record DadosComunsPessoa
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

    /// <summary>Texto livre, guardado como digitado.</summary>
    public string? Observacoes { get; init; }

    public string? Responsavel { get; init; }

    /// <summary>Não informado (0) vale o padrão, não contribuinte.</summary>
    public IndicadorContribuinte IndicadorContribuinte { get; init; }

    /// <summary>Não informado (null) vale o padrão, sim; não indica revenda.</summary>
    public bool? ConsumidorFinal { get; init; }

    public string? InscricaoMunicipal { get; init; }

    public string? InscricaoSuframa { get; init; }

    /// <summary>E-mail para o XML da nota fiscal.</summary>
    public string? EmailNotaFiscal { get; init; }

    public string? IdEstrangeiro { get; init; }

    /// <summary>CPF (pessoa física) ou CNPJ (pessoa jurídica), com ou sem máscara.</summary>
    public string? Documento { get; init; }

    /// <summary>Situação da pessoa (RN-25); não informada (0) vale o padrão, ativa.</summary>
    public SituacaoPessoa Situacao { get; init; }
}
