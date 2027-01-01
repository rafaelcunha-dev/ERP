using ERP.Pessoas.Application.Alteracao;
using ERP.Pessoas.Domain;

namespace ERP.Api.Pessoas;

/// <summary>
/// Contrato da alteração (D17 da atividade 6.5): o formato da consulta, sem o id, a exclusão e os papéis retirados, com todos os
/// campos obrigatórios (D7 da atividade 6.1); o null vale "não informado", e a ausência é recusada pela leitura do JSON.
/// </summary>
/// <remarks>Public porque a action pública o recebe; a empresa vem só do token (ADR 0003, seção 2.2).</remarks>
public sealed record AlterarPessoaRequest
{
    /// <summary>
    /// A versão devolvida pela consulta, em Base64 (D8 da atividade 6.1). Anulável para o null chegar ao handler, que o recusa
    /// como a versão mal formada (D7 da atividade 6.11): sem o ?, o [Required] implícito do MVC o recusaria antes.
    /// </summary>
    public required string? Versao { get; init; }

    public required TipoPessoa Tipo { get; init; }

    public required string? Nome { get; init; }

    public required string? NomeFantasia { get; init; }

    public required string? RgInscricaoEstadual { get; init; }

    public required bool IsentoInscricaoEstadual { get; init; }

    public required DateOnly? DataNascimentoFundacao { get; init; }

    public required string? Email { get; init; }

    public required string? Celular { get; init; }

    public required string? Telefone { get; init; }

    public required string? Observacoes { get; init; }

    public required string? Responsavel { get; init; }

    public required IndicadorContribuinte IndicadorContribuinte { get; init; }

    public required bool? ConsumidorFinal { get; init; }

    public required string? InscricaoMunicipal { get; init; }

    public required string? InscricaoSuframa { get; init; }

    public required string? EmailNotaFiscal { get; init; }

    public required string? IdEstrangeiro { get; init; }

    public required string? Documento { get; init; }

    public required SituacaoPessoa Situacao { get; init; }

    public required ClienteRequest? Cliente { get; init; }

    public required FornecedorRequest? Fornecedor { get; init; }

    public required VendedorRequest? Vendedor { get; init; }

    public required TransportadoraRequest? Transportadora { get; init; }

    public required ColaboradorRequest? Colaborador { get; init; }

    /// <summary>A lista nula vale "nenhum item", como no cadastro (D20 da atividade 6.5).</summary>
    public required IReadOnlyList<EnderecoRequest>? Enderecos { get; init; }

    /// <summary>A lista nula vale "nenhum item", como no cadastro (D20 da atividade 6.5).</summary>
    public required IReadOnlyList<ContatoRequest>? Contatos { get; init; }

    /// <summary>O comando da Application, com o id da rota; a versão nula vai vazia, e o handler a recusa (D7 da atividade 6.11).</summary>
    public AlterarPessoaCommand ParaComando(Guid id) => new(id, Versao ?? string.Empty, new DadosAlteracaoPessoa
    {
        Comuns = new DadosComunsPessoa
        {
            Tipo = Tipo,
            Nome = Nome,
            NomeFantasia = NomeFantasia,
            RgInscricaoEstadual = RgInscricaoEstadual,
            IsentoInscricaoEstadual = IsentoInscricaoEstadual,
            DataNascimentoFundacao = DataNascimentoFundacao,
            Email = Email,
            Celular = Celular,
            Telefone = Telefone,
            Observacoes = Observacoes,
            Responsavel = Responsavel,
            IndicadorContribuinte = IndicadorContribuinte,
            ConsumidorFinal = ConsumidorFinal,
            InscricaoMunicipal = InscricaoMunicipal,
            InscricaoSuframa = InscricaoSuframa,
            EmailNotaFiscal = EmailNotaFiscal,
            IdEstrangeiro = IdEstrangeiro,
            Documento = Documento,
            Situacao = Situacao,
        },
        Cliente = Cliente?.ParaDados(),
        Fornecedor = Fornecedor?.ParaDados(),
        Vendedor = Vendedor?.ParaDados(),
        Transportadora = Transportadora?.ParaDados(),
        Colaborador = Colaborador?.ParaDados(),
        Enderecos = [.. (Enderecos ?? []).Select(endereco => new EnderecoDaAlteracao(endereco.Id, endereco.ParaDados()))],
        Contatos = [.. (Contatos ?? []).Select(contato => new ContatoDaAlteracao(contato.Id, contato.ParaDados()))],
    });
}

/// <summary>Papel Cliente na alteração; sem a aptidão do vendedor, que é sempre a da consulta (RN-16).</summary>
public sealed record ClienteRequest
{
    public required decimal LimiteCredito { get; init; }

    public required decimal DescontoFixo { get; init; }

    public required Guid? CondicaoPagamentoId { get; init; }

    public required bool BloqueioAutomaticoAtraso { get; init; }

    public required Guid? VendedorResponsavelId { get; init; }

    public DadosCliente ParaDados() => new()
    {
        LimiteCredito = LimiteCredito,
        DescontoFixo = DescontoFixo,
        CondicaoPagamentoId = CondicaoPagamentoId,
        BloqueioAutomaticoAtraso = BloqueioAutomaticoAtraso,
        VendedorResponsavelId = VendedorResponsavelId,
    };
}

/// <summary>Papel Fornecedor na alteração (RN-17).</summary>
public sealed record FornecedorRequest
{
    public required int PrazoEntregaDias { get; init; }

    public required decimal PedidoMinimo { get; init; }

    public required TipoFrete FretePadrao { get; init; }

    public required string? ChavePix { get; init; }

    public DadosFornecedor ParaDados() => new()
    {
        PrazoEntregaDias = PrazoEntregaDias,
        PedidoMinimo = PedidoMinimo,
        FretePadrao = FretePadrao,
        ChavePix = ChavePix,
    };
}

/// <summary>Papel Vendedor na alteração (RN-18).</summary>
public sealed record VendedorRequest
{
    public required string? Codigo { get; init; }

    public required string? NomeExibicao { get; init; }

    public required decimal ComissaoPadrao { get; init; }

    public required decimal MetaMensal { get; init; }

    public required bool? Ativo { get; init; }

    public required DateOnly? DataAdmissao { get; init; }

    public required DateOnly? DataInativacao { get; init; }

    public DadosVendedor ParaDados() => new()
    {
        Codigo = Codigo,
        NomeExibicao = NomeExibicao,
        ComissaoPadrao = ComissaoPadrao,
        MetaMensal = MetaMensal,
        Ativo = Ativo,
        DataAdmissao = DataAdmissao,
        DataInativacao = DataInativacao,
    };
}

/// <summary>Papel Transportadora na alteração (RN-19).</summary>
public sealed record TransportadoraRequest
{
    public required string? ContatoResponsavel { get; init; }

    public required string? SiteRastreio { get; init; }

    public DadosTransportadora ParaDados() => new() { ContatoResponsavel = ContatoResponsavel, SiteRastreio = SiteRastreio };
}

/// <summary>Papel Colaborador na alteração (RN-20); o salário é dado confidencial (RNF-02).</summary>
public sealed record ColaboradorRequest
{
    public required string? Cargo { get; init; }

    public required decimal? Salario { get; init; }

    public required DateOnly? DataAdmissao { get; init; }

    public DadosColaborador ParaDados() => new() { Cargo = Cargo, Salario = Salario, DataAdmissao = DataAdmissao };
}

/// <summary>Endereço na alteração: com o id, o endereço guardado; com o id nulo, um endereço novo (D8 da atividade 6.5).</summary>
public sealed record EnderecoRequest
{
    public required Guid? Id { get; init; }

    public required string? NomeLocal { get; init; }

    public required string? Cep { get; init; }

    public required string? Logradouro { get; init; }

    public required string? Numero { get; init; }

    public required string? Complemento { get; init; }

    public required string? Bairro { get; init; }

    public required string? Cidade { get; init; }

    public required string? Uf { get; init; }

    public required string? CodigoIbge { get; init; }

    public required bool Principal { get; init; }

    public DadosEndereco ParaDados() => new()
    {
        NomeLocal = NomeLocal,
        Cep = Cep,
        Logradouro = Logradouro,
        Numero = Numero,
        Complemento = Complemento,
        Bairro = Bairro,
        Cidade = Cidade,
        Uf = Uf,
        CodigoIbge = CodigoIbge,
        Principal = Principal,
    };
}

/// <summary>Contato na alteração: com o id, o contato guardado; com o id nulo, um contato novo (D8 da atividade 6.5).</summary>
public sealed record ContatoRequest
{
    public required Guid? Id { get; init; }

    public required string? Nome { get; init; }

    public required string? Departamento { get; init; }

    public required string? Email { get; init; }

    public required string? Celular { get; init; }

    public required string? Telefone { get; init; }

    public DadosContato ParaDados() => new()
    {
        Nome = Nome,
        Departamento = Departamento,
        Email = Email,
        Celular = Celular,
        Telefone = Telefone,
    };
}
