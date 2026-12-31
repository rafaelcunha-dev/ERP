using ERP.Pessoas.Domain;
using ERP.Pessoas.Infrastructure.Persistence;
using ERP.Pessoas.Infrastructure.Persistence.Configurations;
using Microsoft.EntityFrameworkCore;

namespace ERP.Pessoas.Infrastructure.Tests;

/// <summary>Gravação da foto da pessoa (D5, D7 e D14 a D17 da atividade 6.7): tabela própria, com o Id da pessoa, isolada por empresa e sem mudar a versão da pessoa.</summary>
public class FotoPessoaPersistenciaTests(BancoDeTeste banco)
{
    private static readonly byte[] _png = Imagem(0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A);
    private static readonly byte[] _jpeg = Imagem(0xFF, 0xD8, 0xFF);

    private static CancellationToken Cancelamento => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_foto_e_lida_com_o_tipo_e_os_mesmos_bytes()
    {
        (Guid empresa, Pessoa pessoa) = await GravarPessoaAsync();
        await GravarFotoAsync(empresa, pessoa.Id, _png);

        FotoPessoa? lida = await LerFotoAsync(empresa, pessoa.Id);

        Assert.NotNull(lida);
        Assert.Equal(TipoFoto.Png, lida.Foto.Tipo);
        Assert.Equal(_png, lida.Foto.Conteudo.ToArray());
    }

    [Fact]
    public async Task A_troca_grava_a_nova_foto_na_mesma_linha()
    {
        (Guid empresa, Pessoa pessoa) = await GravarPessoaAsync();
        await GravarFotoAsync(empresa, pessoa.Id, _png);

        await TrocarFotoAsync(empresa, pessoa.Id, _jpeg);

        await using PessoasDbContext contexto = banco.CriarContexto(empresa);
        FotoPessoa lida = await contexto.Set<FotoPessoa>().SingleAsync(f => f.Id == pessoa.Id, Cancelamento);
        Assert.Equal(TipoFoto.Jpeg, lida.Foto.Tipo);
        Assert.Equal(_jpeg, lida.Foto.Conteudo.ToArray());
    }

    [Fact]
    public async Task A_pessoa_de_outra_empresa_nao_encontra_a_foto()
    {
        (Guid empresa, Pessoa pessoa) = await GravarPessoaAsync();
        await GravarFotoAsync(empresa, pessoa.Id, _png);

        Assert.Null(await LerFotoAsync(BancoDeTeste.NovaEmpresa(), pessoa.Id));
        Assert.NotNull(await LerFotoAsync(empresa, pessoa.Id));
    }

    // Base da D7: o envio que perde para a exclusão definitiva é recusado pela FK, sem foto órfã.
    [Fact]
    public async Task A_foto_de_uma_pessoa_inexistente_e_recusada_pelo_banco()
    {
        Guid empresa = BancoDeTeste.NovaEmpresa();
        Guid inexistente = Guid.CreateVersion7();

        await Assert.ThrowsAsync<DbUpdateException>(() => GravarFotoAsync(empresa, inexistente, _png));

        Assert.Null(await LerFotoAsync(empresa, inexistente));
    }

    [Fact]
    public async Task Enviar_trocar_e_remover_a_foto_nao_muda_a_versao_da_pessoa()
    {
        (Guid empresa, Pessoa pessoa) = await GravarPessoaAsync();
        byte[] versao = await VersaoAsync(empresa, pessoa.Id);

        await GravarFotoAsync(empresa, pessoa.Id, _png);
        await TrocarFotoAsync(empresa, pessoa.Id, _jpeg);
        await RemoverFotoAsync(empresa, pessoa.Id);

        Assert.Equal(versao, await VersaoAsync(empresa, pessoa.Id));
        Assert.Null(await LerFotoAsync(empresa, pessoa.Id));
    }

    private async Task<(Guid Empresa, Pessoa Pessoa)> GravarPessoaAsync()
    {
        Guid empresa = BancoDeTeste.NovaEmpresa();
        Pessoa pessoa = PessoasDeTeste.ComNome("Pessoa com Foto");
        await using PessoasDbContext contexto = banco.CriarContexto(empresa);
        contexto.Pessoas.Add(pessoa);
        await contexto.SaveChangesAsync(Cancelamento);
        return (empresa, pessoa);
    }

    private async Task GravarFotoAsync(Guid empresa, Guid pessoaId, byte[] bytes)
    {
        await using PessoasDbContext contexto = banco.CriarContexto(empresa);
        contexto.Add(FotoPessoa.Criar(pessoaId, Foto.Criar(bytes).Value));
        await contexto.SaveChangesAsync(Cancelamento);
    }

    private async Task TrocarFotoAsync(Guid empresa, Guid pessoaId, byte[] bytes)
    {
        await using PessoasDbContext contexto = banco.CriarContexto(empresa);
        FotoPessoa foto = await contexto.Set<FotoPessoa>().SingleAsync(f => f.Id == pessoaId, Cancelamento);
        foto.Trocar(Foto.Criar(bytes).Value);
        await contexto.SaveChangesAsync(Cancelamento);
    }

    private async Task RemoverFotoAsync(Guid empresa, Guid pessoaId)
    {
        await using PessoasDbContext contexto = banco.CriarContexto(empresa);
        contexto.Remove(await contexto.Set<FotoPessoa>().SingleAsync(f => f.Id == pessoaId, Cancelamento));
        await contexto.SaveChangesAsync(Cancelamento);
    }

    private async Task<FotoPessoa?> LerFotoAsync(Guid empresa, Guid pessoaId)
    {
        await using PessoasDbContext contexto = banco.CriarContexto(empresa);
        return await contexto.Set<FotoPessoa>().SingleOrDefaultAsync(f => f.Id == pessoaId, Cancelamento);
    }

    private async Task<byte[]> VersaoAsync(Guid empresa, Guid pessoaId)
    {
        await using PessoasDbContext contexto = banco.CriarContexto(empresa);
        return await contexto.Pessoas
            .Where(p => p.Id == pessoaId)
            .Select(p => EF.Property<byte[]>(p, PessoaConfiguration.RowVersionProperty))
            .SingleAsync(Cancelamento);
    }

    // Assinatura do formato e, depois dela, bytes diferentes de zero, para a comparação valer o conteúdo todo.
    private static byte[] Imagem(params byte[] assinatura)
    {
        byte[] bytes = new byte[64];
        assinatura.CopyTo(bytes, 0);
        for (int i = assinatura.Length; i < bytes.Length; i++)
        {
            bytes[i] = (byte)i;
        }

        return bytes;
    }
}
