using ERP.Pessoas.Application.ExclusaoDefinitiva;
using ERP.Pessoas.Application.Tests.Dubles;
using ERP.Pessoas.Domain;
using ERP.SharedKernel;

namespace ERP.Pessoas.Application.Tests;

/// <summary>Consulta prévia da exclusão definitiva com dublês, sem banco: a resposta sim ou não e a mesma recusa da exclusão definitiva (parte 5b da atividade 6.6).</summary>
/// <remarks>A condição do vínculo guardado está no LocalDB (<c>PessoaConsultasTests</c>); aqui, só a resposta da consulta.</remarks>
public class ConsultarExclusaoDefinitivaHandlerTests
{
    private static readonly DateOnly _hoje = new(2026, 12, 31);

    private static readonly Error _naoExcluida =
        new("Pessoa.ExclusaoDefinitiva.NaoExcluida", "A pessoa precisa ser excluída antes.");

    private static readonly Error _naoEncontrada =
        new("Pessoa.NaoEncontrada", "A pessoa não foi encontrada.", ErrorType.NotFound);

    private static CancellationToken Cancelamento => TestContext.Current.CancellationToken;

    private readonly ConsultasEmMemoria _consultas = new();

    private readonly BancoEmMemoria _banco;

    public ConsultarExclusaoDefinitivaHandlerTests() => _banco = new BancoEmMemoria(_consultas);

    // Aviso prévio (D11 da atividade 6.1): só sim ou não, sem gravar nada.

    [Fact]
    [Trait("CA", "CA-368")]
    public async Task Com_cliente_com_vinculo_guardado_a_resposta_e_sim_sem_gravar()
    {
        Pessoa vendedora = GuardarExcluida();
        _consultas.VendedoresComVinculosGuardados.Add(vendedora.Id);

        Result<ExclusaoDefinitivaDto> resultado = await ConsultarAsync(vendedora.Id);

        Assert.True(resultado.Value.PossuiClientesComVinculoGuardado);
        Assert.Equal(0, _banco.Gravacoes);
        Assert.True(vendedora.Excluida);
    }

    [Fact]
    [Trait("CA", "CA-369")]
    public async Task Sem_cliente_com_vinculo_guardado_a_resposta_e_nao()
    {
        Pessoa vendedora = GuardarExcluida();

        Result<ExclusaoDefinitivaDto> resultado = await ConsultarAsync(vendedora.Id);

        Assert.False(resultado.Value.PossuiClientesComVinculoGuardado);
        Assert.Equal(0, _banco.Gravacoes);
    }

    [Fact]
    public async Task A_consulta_pergunta_pelos_vinculos_guardados_da_propria_pessoa()
    {
        Pessoa vendedora = GuardarExcluida();

        await ConsultarAsync(vendedora.Id);

        Assert.Equal([$"VinculosGuardados {vendedora.Id}"], _consultas.Verificacoes);
    }

    // Recusas como as da própria exclusão definitiva (D11 da atividade 6.1).

    [Fact]
    public async Task A_pessoa_nao_excluida_tem_a_recusa_do_dominio_sem_consultar_os_vinculos()
    {
        Pessoa vendedora = Guardar();

        Result<ExclusaoDefinitivaDto> resultado = await ConsultarAsync(vendedora.Id);

        Assert.Equal([_naoExcluida], resultado.Errors);
        Assert.Empty(_consultas.Verificacoes);
    }

    [Fact]
    public async Task A_pessoa_nao_encontrada_e_recusada()
    {
        Result<ExclusaoDefinitivaDto> resultado = await ConsultarAsync(Guid.CreateVersion7());

        Assert.Equal([_naoEncontrada], resultado.Errors);
        Assert.Empty(_consultas.Verificacoes);
    }

    private Task<Result<ExclusaoDefinitivaDto>> ConsultarAsync(Guid id) =>
        new ConsultarExclusaoDefinitivaHandler(_banco, _consultas)
            .ExecutarAsync(new ConsultarExclusaoDefinitivaQuery(id), Cancelamento);

    private Pessoa Guardar()
    {
        DadosCadastroPessoa dados = new()
        {
            Tipo = TipoPessoa.Fisica,
            Nome = "Maria Silva",
            Email = "maria@empresa.com",
            Vendedor = new DadosVendedor(),
        };
        Pessoa pessoa = Pessoa.Cadastrar(dados, _hoje, VerificacoesDoCadastro.SemValoresEmUso).Value;
        _banco.Pessoas.Add(pessoa);
        return pessoa;
    }

    private Pessoa GuardarExcluida()
    {
        Pessoa pessoa = Guardar();
        Assert.True(pessoa.Excluir(possuiClientesVinculados: false).IsSuccess);
        return pessoa;
    }
}
