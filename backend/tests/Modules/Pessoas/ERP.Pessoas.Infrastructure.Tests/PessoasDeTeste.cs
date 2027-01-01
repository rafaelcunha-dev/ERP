using ERP.BuildingBlocks.Infrastructure;
using ERP.Pessoas.Domain;
using ERP.Pessoas.Infrastructure.Persistence;
using ERP.SharedKernel;
using Microsoft.EntityFrameworkCore;

namespace ERP.Pessoas.Infrastructure.Tests;

/// <summary>Pessoas montadas pelo domínio para os testes de integração do módulo.</summary>
internal static class PessoasDeTeste
{
    /// <summary>Data atual usada nos testes.</summary>
    public static readonly DateOnly Hoje = new(2026, 12, 27);

    /// <summary>Cadastra com a data atual dos testes e exige sucesso, com os erros na mensagem.</summary>
    public static Pessoa Cadastrar(DadosCadastroPessoa dados)
    {
        Result<Pessoa> resultado = Pessoa.Cadastrar(dados, Hoje, VerificacoesDoCadastro.SemValoresEmUso);
        Assert.True(resultado.IsSuccess, string.Join(" ", resultado.Errors.Select(erro => erro.Message)));
        return resultado.Value;
    }

    /// <summary>Pessoa física só com os dados obrigatórios; o e-mail é único, para não esbarrar no índice único (RN-07).</summary>
    public static Pessoa ComNome(string nome) => Cadastrar(new DadosCadastroPessoa
    {
        Tipo = TipoPessoa.Fisica,
        Nome = nome,
        Email = $"{Guid.CreateVersion7():N}@teste.com",
    });

    /// <summary>Carrega a pessoa com todas as partes, inclusive a excluída; o filtro de empresa continua (ADR 0003).</summary>
    /// <remarks>AsSingleQuery: com duas coleções, o EF Core avisa sobre a consulta cartesiana, e o aviso vira exceção (D14).</remarks>
    public static Task<Pessoa> CarregarAsync(PessoasDbContext contexto, Guid pessoaId) =>
        contexto.Pessoas
            .IgnoreQueryFilters([TenantDbContext.SoftDeleteFilter])
            .Include(p => p.Cliente)
            .Include(p => p.Fornecedor)
            .Include(p => p.Vendedor)
            .Include(p => p.Transportadora)
            .Include(p => p.Colaborador)
            .Include(p => p.Enderecos)
            .Include(p => p.Contatos)
            .AsSingleQuery()
            .SingleAsync(p => p.Id == pessoaId, TestContext.Current.CancellationToken);

    /// <summary>Valor diferente do padrão em todo campo, com os cinco papéis, dois endereços e dois contatos: um valor perdido não volta igual por coincidência.</summary>
    public static DadosCadastroPessoa DadosCompletos(Guid vendedorResponsavelId) => new()
    {
        Tipo = TipoPessoa.Juridica,
        Nome = "Comércio de Peças Conceição Ltda.",
        NomeFantasia = "Peças Conceição",
        IsentoInscricaoEstadual = true,
        DataNascimentoFundacao = new DateOnly(2001, 3, 15),
        Email = "contato@pecasconceicao.com.br",
        Celular = "(11) 98765-4321",
        Telefone = "(11) 3333-4444",
        Observacoes = "Atende só pela manhã.",
        Responsavel = "José da Silva",
        IndicadorContribuinte = IndicadorContribuinte.ContribuinteIsento,
        ConsumidorFinal = false,
        InscricaoMunicipal = "1234567",
        InscricaoSuframa = "123456789",
        EmailNotaFiscal = "nfe@pecasconceicao.com.br",
        IdEstrangeiro = "EX-12345",
        Documento = "11.222.333/0001-81",
        Situacao = SituacaoPessoa.Bloqueada,
        Cliente = new DadosCliente
        {
            LimiteCredito = 12345.67m,
            DescontoFixo = 12.5m,
            CondicaoPagamentoId = Guid.CreateVersion7(),
            BloqueioAutomaticoAtraso = true,
            VendedorResponsavelId = vendedorResponsavelId,
            VendedorResponsavelApto = true,
        },
        Fornecedor = new DadosFornecedor
        {
            PrazoEntregaDias = 7,
            PedidoMinimo = 500.25m,
            FretePadrao = TipoFrete.Fob,
            ChavePix = "pix@pecasconceicao.com.br",
        },
        Vendedor = new DadosVendedor
        {
            Codigo = "V-002",
            NomeExibicao = "Conceição",
            ComissaoPadrao = 7.25m,
            MetaMensal = 50000.5m,
            Ativo = false,
            DataAdmissao = new DateOnly(2020, 1, 10),
            DataInativacao = new DateOnly(2026, 6, 30),
        },
        Transportadora = new DadosTransportadora
        {
            ContatoResponsavel = "Ana Souza",
            SiteRastreio = "https://rastreio.pecasconceicao.com.br",
        },
        Colaborador = new DadosColaborador
        {
            Cargo = "Representante",
            Salario = 4321.09m,
            DataAdmissao = new DateOnly(2019, 5, 2),
        },
        Enderecos =
        [
            new DadosEndereco
            {
                NomeLocal = "Matriz",
                Cep = "01001-000",
                Logradouro = "Praça da Sé",
                Numero = "100",
                Complemento = "Sala 2",
                Bairro = "Sé",
                Cidade = "São Paulo",
                Uf = "sp",
                CodigoIbge = "3550308",
            },
            new DadosEndereco
            {
                NomeLocal = "Entrega",
                Cep = "20040002",
                Logradouro = "Rua da Assembleia",
                Numero = "S/N",
                Complemento = "Galpão 3",
                Bairro = "Centro",
                Cidade = "Rio de Janeiro",
                Uf = "RJ",
                CodigoIbge = "3304557",
                Principal = true,
            },
        ],
        Contatos =
        [
            new DadosContato
            {
                Nome = "Carlos Lima",
                Departamento = "Compras",
                Email = "carlos@pecasconceicao.com.br",
                Celular = "(11) 91234-5678",
                Telefone = "(11) 3333-5555",
            },
            new DadosContato
            {
                Nome = "Beatriz Rocha",
                Departamento = "Financeiro",
                Email = "beatriz@pecasconceicao.com.br",
                Celular = "(21) 99876-5432",
                Telefone = "(21) 2222-3333",
            },
        ],
    };
}
