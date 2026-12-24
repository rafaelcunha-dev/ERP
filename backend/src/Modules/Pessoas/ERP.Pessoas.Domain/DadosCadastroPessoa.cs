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

    /// <summary>Papel Cliente; não informado (null) quando a pessoa não é cliente.</summary>
    public DadosCliente? Cliente { get; init; }

    /// <summary>Papel Fornecedor; não informado (null) quando a pessoa não é fornecedora.</summary>
    public DadosFornecedor? Fornecedor { get; init; }

    /// <summary>Papel Vendedor; não informado (null) quando a pessoa não é vendedora.</summary>
    public DadosVendedor? Vendedor { get; init; }

    /// <summary>Papel Transportadora; não informado (null) quando a pessoa não é transportadora.</summary>
    public DadosTransportadora? Transportadora { get; init; }

    /// <summary>Papel Colaborador; não informado (null) quando a pessoa não é colaboradora.</summary>
    public DadosColaborador? Colaborador { get; init; }

    /// <summary>Endereços, na ordem informada, que decide o principal (RN-22); não informado (null) ou vazio quando a pessoa não tem endereço.</summary>
    public IReadOnlyList<DadosEndereco>? Enderecos { get; init; }

    /// <summary>Contatos, na ordem informada; não informado (null) ou vazio quando a pessoa não tem contato.</summary>
    public IReadOnlyList<DadosContato>? Contatos { get; init; }
}
