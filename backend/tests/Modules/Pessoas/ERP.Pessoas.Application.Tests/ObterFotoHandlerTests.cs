using ERP.Pessoas.Application.FotoDaPessoa;
using ERP.Pessoas.Application.Tests.Dubles;
using ERP.Pessoas.Domain;
using ERP.SharedKernel;

namespace ERP.Pessoas.Application.Tests;

/// <summary>Leitura da foto com dublês, sem banco: a foto da porta de leitura, a pessoa sem foto e a pessoa não encontrada, com recusas diferentes (D2 e D19 da atividade 6.7).</summary>
/// <remarks>A pessoa excluída (D3) e a de outra empresa são regras da consulta real, provadas no LocalDB (<c>PessoaConsultasFotoTests</c>).</remarks>
public class ObterFotoHandlerTests
{
    private static CancellationToken Cancelamento => TestContext.Current.CancellationToken;

    private readonly ConsultasEmMemoria _consultas = new();

    [Fact]
    public async Task A_foto_encontrada_e_devolvida_como_a_porta_a_entregou()
    {
        PessoaDto pessoa = PessoaDtoDeTeste.Minima(Guid.CreateVersion7());
        _consultas.Pessoas.Add(pessoa);
        byte[] conteudo = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
        FotoDto foto = new(TipoFoto.Png, conteudo);
        _consultas.Fotos[pessoa.Id] = foto;

        Result<FotoDto> resultado = await ObterAsync(pessoa.Id);

        Assert.True(resultado.IsSuccess);
        Assert.Same(foto, resultado.Value);
    }

    [Fact]
    public async Task A_pessoa_sem_foto_e_recusada_com_a_foto_nao_encontrada()
    {
        PessoaDto pessoa = PessoaDtoDeTeste.Minima(Guid.CreateVersion7());
        _consultas.Pessoas.Add(pessoa);

        Result<FotoDto> resultado = await ObterAsync(pessoa.Id);

        Assert.Equal(
            [new Error("Pessoa.Foto.NaoEncontrada", "A pessoa não tem foto.", ErrorType.NotFound)],
            resultado.Errors);
    }

    [Fact]
    public async Task A_pessoa_que_nao_existe_e_recusada_como_nao_encontrada()
    {
        _consultas.Pessoas.Add(PessoaDtoDeTeste.Minima(Guid.CreateVersion7()));

        Result<FotoDto> resultado = await ObterAsync(Guid.CreateVersion7());

        Assert.Equal(
            [new Error("Pessoa.NaoEncontrada", "A pessoa não foi encontrada.", ErrorType.NotFound)],
            resultado.Errors);
    }

    private Task<Result<FotoDto>> ObterAsync(Guid pessoaId) =>
        new ObterFotoHandler(_consultas).ExecutarAsync(new ObterFotoQuery(pessoaId), Cancelamento);
}
