using System.Reflection;
using ERP.BuildingBlocks.Infrastructure;
using ERP.Pessoas.Domain;
using ERP.Pessoas.Infrastructure.Persistence;
using ERP.SharedKernel;
using Microsoft.EntityFrameworkCore;

namespace ERP.Pessoas.Infrastructure.Tests;

/// <summary>Agregado Pessoa gravado e lido sem perda (CA-E04-06): dados comuns, papéis, endereços, contatos e marcas.</summary>
public class AgregadoSemPerdaTests(BancoDeTeste banco)
{
    private static readonly DateOnly _hoje = new(2026, 12, 27);

    private static CancellationToken Cancelamento => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_pessoa_com_todas_as_partes_e_lida_igual_a_gravada()
    {
        Guid empresa = BancoDeTeste.NovaEmpresa();
        Pessoa vendedora = Cadastrar(new DadosCadastroPessoa
        {
            Tipo = TipoPessoa.Fisica,
            Nome = "Vendedora Responsável",
            Email = "vendedora@empresa.com",
            Vendedor = new DadosVendedor { Codigo = "V-001" },
        });
        Pessoa original = Cadastrar(DadosCompletos(vendedora.Id));

        await using (PessoasDbContext cadastro = banco.CriarContexto(empresa))
        {
            cadastro.Pessoas.AddRange(vendedora, original);
            await cadastro.SaveChangesAsync(Cancelamento);
        }

        // As marcas são gravadas numa alteração, como na operação real; o original recebe as mesmas operações em memória.
        await using (PessoasDbContext alteracao = banco.CriarContexto(empresa))
        {
            Pessoa carregada = await CarregarAsync(alteracao, original.Id);
            RetirarTransportadoraEExcluir(carregada);
            await alteracao.SaveChangesAsync(Cancelamento);
        }

        RetirarTransportadoraEExcluir(original);

        await using PessoasDbContext leitura = banco.CriarContexto(empresa);
        Pessoa lida = await CarregarAsync(leitura, original.Id);

        AssertMesmosDados(original, lida);
        AssertMesmosDados(original.Cliente!, lida.Cliente!);
        AssertMesmosDados(original.Fornecedor!, lida.Fornecedor!);
        AssertMesmosDados(original.Vendedor!, lida.Vendedor!);
        AssertMesmosDados(original.Transportadora!, lida.Transportadora!);
        AssertMesmosDados(original.Colaborador!, lida.Colaborador!);
        AssertMesmasPartes(original.Enderecos, lida.Enderecos);
        AssertMesmasPartes(original.Contatos, lida.Contatos);

        // As marcas do critério, além da comparação geral.
        Assert.True(lida.Excluida);
        Assert.True(lida.Transportadora!.Retirado);
    }

    // Valor diferente do padrão em todo campo: um valor perdido não volta igual por coincidência.
    private static DadosCadastroPessoa DadosCompletos(Guid vendedorResponsavelId) => new()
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

    private static Pessoa Cadastrar(DadosCadastroPessoa dados)
    {
        var resultado = Pessoa.Cadastrar(dados, _hoje);
        Assert.True(resultado.IsSuccess, string.Join(" ", resultado.Errors.Select(erro => erro.Message)));
        return resultado.Value;
    }

    private static void RetirarTransportadoraEExcluir(Pessoa pessoa)
    {
        Assert.True(pessoa.RetirarTransportadora().IsSuccess);
        Assert.True(pessoa.Excluir(possuiClientesVinculados: false).IsSuccess);
    }

    // O filtro de exclusão é desligado para ler a pessoa excluída; o de empresa continua (ADR 0003).
    // AsSingleQuery: com duas coleções, o EF Core avisa sobre a consulta cartesiana, e o aviso vira exceção (D14).
    private static Task<Pessoa> CarregarAsync(PessoasDbContext contexto, Guid pessoaId) =>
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
            .SingleAsync(p => p.Id == pessoaId, Cancelamento);

    // A ordem das coleções não é gravada (nenhum requisito pede): as partes são comparadas pelo Id.
    private static void AssertMesmasPartes<TParte>(IReadOnlyList<TParte> esperadas, IReadOnlyList<TParte> lidas)
        where TParte : Entity
    {
        Assert.Equal(esperadas.Count, lidas.Count);
        foreach ((TParte esperada, TParte lida) in esperadas.OrderBy(p => p.Id).Zip(lidas.OrderBy(p => p.Id)))
        {
            AssertMesmosDados(esperada, lida);
        }
    }

    // Toda propriedade pública, exceto as partes do agregado, comparadas à parte: uma propriedade nova entra sozinha.
    private static void AssertMesmosDados(object esperado, object lido)
    {
        Type tipo = esperado.GetType();
        Assert.Equal(tipo, lido.GetType());

        foreach (PropertyInfo propriedade in tipo.GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (EhParteDoAgregado(propriedade.PropertyType))
            {
                continue;
            }

            object? valorEsperado = propriedade.GetValue(esperado);
            object? valorLido = propriedade.GetValue(lido);
            Assert.True(
                Equals(valorEsperado, valorLido),
                $"{tipo.Name}.{propriedade.Name}: gravado {valorEsperado ?? "null"}, lido {valorLido ?? "null"}.");
        }
    }

    private static bool EhParteDoAgregado(Type tipo) =>
        typeof(Papel).IsAssignableFrom(tipo)
        || (tipo.IsGenericType && tipo.GetGenericTypeDefinition() == typeof(IReadOnlyList<>));
}
