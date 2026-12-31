using ERP.Pessoas.Application;
using ERP.Pessoas.Application.FotoDaPessoa;
using ERP.Pessoas.Domain;
using ERP.Pessoas.Infrastructure.Persistence;
using ERP.Pessoas.Infrastructure.Persistence.Consultas;

namespace ERP.Pessoas.Infrastructure.Tests;

/// <summary>
/// Consultas da foto (D19 da atividade 6.7) e o <c>temFoto</c> da consulta por id (D4 e D23), pela PessoaConsultas real: a foto e a
/// existência da pessoa, inclusive a excluída (D3 e RF-10), isoladas por empresa; a consulta da pessoa sem os bytes (CA-E06-25).
/// </summary>
public class PessoaConsultasFotoTests(BancoDeTeste banco)
{
    private const string ColunaDoConteudo = "Foto_Conteudo";

    private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x01, 0x02, 0x03, 0x04];

    private static CancellationToken Cancelamento => TestContext.Current.CancellationToken;

    // temFoto na consulta por id (D4 e D23).

    [Fact]
    [Trait("CA", "CA-E06-25")]
    public async Task A_pessoa_com_foto_vem_com_temFoto_sem_nenhum_comando_selecionar_o_conteudo()
    {
        (Guid empresa, Guid pessoaId) = await GravarPessoaAsync(comFoto: true);
        ComandosCapturados comandos = new();

        PessoaDto? lida = await ConsultarAsync(empresa, c => c.ObterPorIdAsync(pessoaId, Cancelamento), comandos);

        Assert.True(Assert.IsType<PessoaDto>(lida).TemFoto);
        Assert.Contains(comandos.Textos, texto => texto.Contains("[pessoas].[Fotos]", StringComparison.Ordinal));
        Assert.All(comandos.Textos, texto => Assert.DoesNotContain(ColunaDoConteudo, texto, StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_pessoa_sem_foto_vem_com_temFoto_falso()
    {
        (Guid empresa, Guid pessoaId) = await GravarPessoaAsync(comFoto: false);

        PessoaDto? lida = await ConsultarAsync(empresa, c => c.ObterPorIdAsync(pessoaId, Cancelamento));

        Assert.False(Assert.IsType<PessoaDto>(lida).TemFoto);
    }

    // Leitura da foto (D19).

    // Também é o controle do CA-E06-25: a captura enxerga a coluna do conteúdo quando a foto é lida.
    [Fact]
    public async Task A_foto_e_lida_com_o_tipo_e_os_mesmos_bytes()
    {
        (Guid empresa, Guid pessoaId) = await GravarPessoaAsync(comFoto: true);
        ComandosCapturados comandos = new();

        FotoDto? foto = await ConsultarAsync(empresa, c => c.ObterFotoAsync(pessoaId, Cancelamento), comandos);

        AssertFotoPng(foto);
        Assert.Contains(comandos.Textos, texto => texto.Contains(ColunaDoConteudo, StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_foto_da_pessoa_excluida_e_lida()
    {
        (Guid empresa, Guid pessoaId) = await GravarPessoaAsync(comFoto: true);
        await ExcluirAsync(empresa, pessoaId);

        AssertFotoPng(await ConsultarAsync(empresa, c => c.ObterFotoAsync(pessoaId, Cancelamento)));
    }

    [Fact]
    public async Task A_pessoa_sem_foto_nao_tem_foto_mas_existe()
    {
        (Guid empresa, Guid pessoaId) = await GravarPessoaAsync(comFoto: false);

        Assert.Null(await ConsultarAsync(empresa, c => c.ObterFotoAsync(pessoaId, Cancelamento)));
        Assert.True(await ConsultarAsync(empresa, c => c.PessoaExisteAsync(pessoaId, Cancelamento)));
    }

    // Existência da pessoa (D19): separa a pessoa sem foto da não encontrada.

    [Fact]
    public async Task A_pessoa_excluida_existe()
    {
        (Guid empresa, Guid pessoaId) = await GravarPessoaAsync(comFoto: false);
        await ExcluirAsync(empresa, pessoaId);

        Assert.True(await ConsultarAsync(empresa, c => c.PessoaExisteAsync(pessoaId, Cancelamento)));
    }

    [Fact]
    public async Task A_foto_e_a_pessoa_de_outra_empresa_nao_sao_encontradas()
    {
        (_, Guid pessoaId) = await GravarPessoaAsync(comFoto: true);
        Guid outraEmpresa = BancoDeTeste.NovaEmpresa();

        Assert.Null(await ConsultarAsync(outraEmpresa, c => c.ObterFotoAsync(pessoaId, Cancelamento)));
        Assert.False(await ConsultarAsync(outraEmpresa, c => c.PessoaExisteAsync(pessoaId, Cancelamento)));
    }

    [Fact]
    public async Task A_pessoa_inexistente_nao_existe()
    {
        (Guid empresa, _) = await GravarPessoaAsync(comFoto: false);

        Assert.False(await ConsultarAsync(empresa, c => c.PessoaExisteAsync(Guid.CreateVersion7(), Cancelamento)));
    }

    // Pessoa gravada numa empresa nova, com ou sem foto, pelo contexto sem interceptor.
    private async Task<(Guid Empresa, Guid PessoaId)> GravarPessoaAsync(bool comFoto)
    {
        Guid empresa = BancoDeTeste.NovaEmpresa();
        Pessoa pessoa = PessoasDeTeste.ComNome("Pessoa da Consulta da Foto");
        await using PessoasDbContext contexto = banco.CriarContexto(empresa);
        contexto.Pessoas.Add(pessoa);
        if (comFoto)
        {
            contexto.Add(FotoPessoa.Criar(pessoa.Id, Foto.Criar(_png).Value));
        }

        await contexto.SaveChangesAsync(Cancelamento);
        return (empresa, pessoa.Id);
    }

    // Como na operação real: a pessoa é carregada com as partes, excluída pelo domínio e gravada.
    private async Task ExcluirAsync(Guid empresa, Guid pessoaId)
    {
        await using PessoasDbContext contexto = banco.CriarContexto(empresa);
        Pessoa pessoa = await PessoasDeTeste.CarregarAsync(contexto, pessoaId);
        Assert.True(pessoa.Excluir(possuiClientesVinculados: false).IsSuccess);
        await contexto.SaveChangesAsync(Cancelamento);
    }

    // Cada consulta num contexto novo; com a captura, o contexto leva o interceptor (D22).
    private async Task<T> ConsultarAsync<T>(Guid empresa, Func<PessoaConsultas, Task<T>> consulta, ComandosCapturados? comandos = null)
    {
        await using PessoasDbContext contexto =
            comandos is null ? banco.CriarContexto(empresa) : banco.CriarContexto(empresa, comandos);
        return await consulta(new PessoaConsultas(contexto));
    }

    private static void AssertFotoPng(FotoDto? foto)
    {
        Assert.NotNull(foto);
        Assert.Equal(TipoFoto.Png, foto.Tipo);
        Assert.Equal(_png, foto.Conteudo.ToArray());
    }
}
