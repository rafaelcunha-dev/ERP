using ERP.Pessoas.Application.Consulta;
using ERP.Pessoas.Application.Tests.Dubles;
using ERP.Pessoas.Domain;
using ERP.SharedKernel;

namespace ERP.Pessoas.Application.Tests;

/// <summary>Consulta por id (RF-10) com dublês, sem banco: devolve a pessoa da porta de leitura ou a recusa NotFound.</summary>
public class ObterPessoaPorIdHandlerTests
{
    private static CancellationToken Cancelamento => TestContext.Current.CancellationToken;

    private readonly ConsultasEmMemoria _consultas = new();

    [Fact]
    public async Task A_pessoa_encontrada_e_devolvida_como_a_porta_a_entregou()
    {
        PessoaDto pessoa = Pessoa(Guid.CreateVersion7());
        _consultas.Pessoas.Add(pessoa);

        Result<PessoaDto> resultado = await ConsultarAsync(pessoa.Id);

        Assert.True(resultado.IsSuccess);
        Assert.Same(pessoa, resultado.Value);
        Assert.Equal([pessoa.Id], _consultas.IdsProcurados);
    }

    [Fact]
    [Trait("CA", "CA-426")]
    public async Task A_pessoa_que_nao_existe_e_recusada_como_nao_encontrada()
    {
        _consultas.Pessoas.Add(Pessoa(Guid.CreateVersion7()));

        Result<PessoaDto> resultado = await ConsultarAsync(Guid.CreateVersion7());

        Assert.Equal(
            [new Error("Pessoa.NaoEncontrada", "A pessoa não foi encontrada.", ErrorType.NotFound)],
            resultado.Errors);
    }

    private Task<Result<PessoaDto>> ConsultarAsync(Guid id) =>
        new ObterPessoaPorIdHandler(_consultas).ExecutarAsync(new ObterPessoaPorIdQuery(id), Cancelamento);

    // Pessoa mínima: o handler não lê os dados, só a devolve.
    private static PessoaDto Pessoa(Guid id) => new()
    {
        Id = id,
        Versao = "AAAAAAAAB9E=",
        Excluida = false,
        Tipo = TipoPessoa.Fisica,
        Nome = "Ana Souza",
        Email = "ana@empresa.com",
        IndicadorContribuinte = IndicadorContribuinte.NaoContribuinte,
        ConsumidorFinal = true,
        Situacao = SituacaoPessoa.Ativa,
        Enderecos = [],
        Contatos = [],
        PapeisRetirados = new PapeisDto(),
    };
}
