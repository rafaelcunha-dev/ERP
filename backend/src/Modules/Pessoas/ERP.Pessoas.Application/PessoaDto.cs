using ERP.Pessoas.Domain;

namespace ERP.Pessoas.Application;

/// <summary>
/// Pessoa no formato do contrato de alteração, com o id, a versão, a marca de excluída, a indicação de foto e os papéis retirados
/// (D16 da atividade 6.1; RF-10; D4 da atividade 6.7). Devolvida pela consulta, pelo cadastro e pela alteração; a pessoa excluída
/// vem só para leitura.
/// </summary>
public sealed record PessoaDto
{
    public required Guid Id { get; init; }

    /// <summary>A rowversion da pessoa em Base64 (D8 da atividade 6.1); muda a cada gravação do agregado.</summary>
    public required string Versao { get; init; }

    public required bool Excluida { get; init; }

    /// <summary>Se a pessoa tem foto (D4 da atividade 6.7): o cliente sabe se pede a foto sem baixar os bytes.</summary>
    public required bool TemFoto { get; init; }

    public required TipoPessoa Tipo { get; init; }

    public required string Nome { get; init; }

    public string? NomeFantasia { get; init; }

    public string? RgInscricaoEstadual { get; init; }

    public bool IsentoInscricaoEstadual { get; init; }

    public DateOnly? DataNascimentoFundacao { get; init; }

    public required string Email { get; init; }

    public string? Celular { get; init; }

    public string? Telefone { get; init; }

    public string? Observacoes { get; init; }

    public string? Responsavel { get; init; }

    public required IndicadorContribuinte IndicadorContribuinte { get; init; }

    public required bool ConsumidorFinal { get; init; }

    public string? InscricaoMunicipal { get; init; }

    public string? InscricaoSuframa { get; init; }

    public string? EmailNotaFiscal { get; init; }

    public string? IdEstrangeiro { get; init; }

    /// <summary>Só os dígitos, sem máscara (D15 da atividade 6.1); null quando não informado.</summary>
    public string? Documento { get; init; }

    /// <summary>A situação guardada; a exclusão fica em <see cref="Excluida"/> (D15 da atividade 6.1).</summary>
    public required SituacaoPessoa Situacao { get; init; }

    public ClienteDto? Cliente { get; init; }

    public FornecedorDto? Fornecedor { get; init; }

    public VendedorDto? Vendedor { get; init; }

    public TransportadoraDto? Transportadora { get; init; }

    public ColaboradorDto? Colaborador { get; init; }

    public required IReadOnlyList<EnderecoDto> Enderecos { get; init; }

    public required IReadOnlyList<ContatoDto> Contatos { get; init; }

    /// <summary>Dados guardados dos papéis retirados, para a revisão na reinclusão (RN-29; D16 da atividade 6.1).</summary>
    public required PapeisDto PapeisRetirados { get; init; }
}

/// <summary>Um papel por propriedade, null quando não há; usado nos papéis retirados.</summary>
public sealed record PapeisDto
{
    public ClienteDto? Cliente { get; init; }

    public FornecedorDto? Fornecedor { get; init; }

    public VendedorDto? Vendedor { get; init; }

    public TransportadoraDto? Transportadora { get; init; }

    public ColaboradorDto? Colaborador { get; init; }
}

public sealed record ClienteDto(
    decimal LimiteCredito,
    decimal DescontoFixo,
    Guid? CondicaoPagamentoId,
    bool BloqueioAutomaticoAtraso,
    Guid? VendedorResponsavelId);

public sealed record FornecedorDto(int PrazoEntregaDias, decimal PedidoMinimo, TipoFrete FretePadrao, string? ChavePix);

public sealed record VendedorDto(
    string? Codigo,
    string? NomeExibicao,
    decimal ComissaoPadrao,
    decimal MetaMensal,
    bool Ativo,
    DateOnly? DataAdmissao,
    DateOnly? DataInativacao);

public sealed record TransportadoraDto(string? ContatoResponsavel, string? SiteRastreio);

public sealed record ColaboradorDto(string? Cargo, decimal? Salario, DateOnly? DataAdmissao);

public sealed record EnderecoDto(
    Guid Id,
    string NomeLocal,
    string Cep,
    string Logradouro,
    string Numero,
    string? Complemento,
    string Bairro,
    string Cidade,
    string Uf,
    string? CodigoIbge,
    bool Principal);

public sealed record ContatoDto(
    Guid Id,
    string Nome,
    string? Departamento,
    string? Email,
    string? Celular,
    string? Telefone);
