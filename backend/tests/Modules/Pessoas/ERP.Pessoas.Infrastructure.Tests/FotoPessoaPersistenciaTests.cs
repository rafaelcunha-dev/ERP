using ERP.Pessoas.Application.Abstractions;
using ERP.Pessoas.Application.Exclusao;
using ERP.Pessoas.Application.ExclusaoDefinitiva;
using ERP.Pessoas.Application.FotoDaPessoa;
using ERP.Pessoas.Domain;
using ERP.Pessoas.Infrastructure.Persistence;
using ERP.Pessoas.Infrastructure.Persistence.Configurations;
using ERP.Pessoas.Infrastructure.Persistence.Consultas;
using ERP.Pessoas.Infrastructure.Persistence.Repositories;
using ERP.SharedKernel;
using Microsoft.EntityFrameworkCore;

namespace ERP.Pessoas.Infrastructure.Tests;

/// <summary>
/// Gravação da foto da pessoa (D5, D7, D14 a D17 e D20 da atividade 6.7): tabela própria, com o Id da pessoa, isolada por empresa e
/// sem mudar a versão da pessoa; o envio e a remoção pelos handlers reais, com as recusas do banco levadas à nova tentativa.
/// </summary>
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

    // Envio e remoção pelos handlers reais (D7 e D20): a outra operação é gravada por outro contexto logo depois da primeira leitura
    // da foto, entre a leitura e a gravação do handler; a recusa do banco vira o conflito, e a nova tentativa relê o estado gravado.

    [Fact]
    [Trait("CA", "CA-E06-26")]
    public async Task O_envio_que_perde_para_a_exclusao_definitiva_recebe_o_404_da_pessoa_sem_foto_guardada()
    {
        (Guid empresa, Pessoa pessoa) = await GravarPessoaAsync();
        await using PessoasDbContext envio = banco.CriarContexto(empresa);
        FotosComOperacaoNoMeio fotos = new(new FotoPessoaRepository(envio), () => ExcluirDefinitivamenteAsync(empresa, pessoa.Id));

        Result resultado = await EnviarAsync(envio, fotos, pessoa.Id, _png);

        Assert.Equal("Pessoa.NaoEncontrada", Assert.Single(resultado.Errors).Code);
        Assert.Equal(1, fotos.OperacoesNoMeio);
        Assert.Null(await LerFotoAsync(empresa, pessoa.Id));
    }

    [Fact]
    public async Task O_envio_que_perde_para_outro_envio_troca_a_foto_que_ele_gravou()
    {
        (Guid empresa, Pessoa pessoa) = await GravarPessoaAsync();
        await using PessoasDbContext envio = banco.CriarContexto(empresa);
        FotosComOperacaoNoMeio fotos = new(new FotoPessoaRepository(envio), () => GravarFotoAsync(empresa, pessoa.Id, _jpeg));

        Result resultado = await EnviarAsync(envio, fotos, pessoa.Id, _png);

        Assert.True(resultado.IsSuccess);
        Assert.Equal(1, fotos.OperacoesNoMeio);
        AssertFoto(await LerFotoAsync(empresa, pessoa.Id), TipoFoto.Png, _png);
    }

    [Fact]
    public async Task O_envio_que_perde_para_a_remocao_inclui_a_foto_de_novo()
    {
        (Guid empresa, Pessoa pessoa) = await GravarPessoaAsync();
        await GravarFotoAsync(empresa, pessoa.Id, _png);
        await using PessoasDbContext envio = banco.CriarContexto(empresa);
        FotosComOperacaoNoMeio fotos = new(new FotoPessoaRepository(envio), () => RemoverFotoAsync(empresa, pessoa.Id));

        Result resultado = await EnviarAsync(envio, fotos, pessoa.Id, _jpeg);

        Assert.True(resultado.IsSuccess);
        Assert.Equal(1, fotos.OperacoesNoMeio);
        AssertFoto(await LerFotoAsync(empresa, pessoa.Id), TipoFoto.Jpeg, _jpeg);
    }

    [Fact]
    public async Task A_remocao_que_perde_para_outra_remocao_tem_sucesso_sem_foto_guardada()
    {
        (Guid empresa, Pessoa pessoa) = await GravarPessoaAsync();
        await GravarFotoAsync(empresa, pessoa.Id, _png);
        await using PessoasDbContext remocao = banco.CriarContexto(empresa);
        FotosComOperacaoNoMeio fotos = new(new FotoPessoaRepository(remocao), () => RemoverFotoAsync(empresa, pessoa.Id));

        Result resultado = await RemoverPeloHandlerAsync(remocao, fotos, pessoa.Id);

        Assert.True(resultado.IsSuccess);
        Assert.Equal(1, fotos.OperacoesNoMeio);
        Assert.Null(await LerFotoAsync(empresa, pessoa.Id));
    }

    [Fact]
    public async Task O_envio_a_troca_e_a_remocao_pelos_handlers_nao_mudam_a_versao_da_pessoa()
    {
        (Guid empresa, Pessoa pessoa) = await GravarPessoaAsync();
        byte[] versao = await VersaoAsync(empresa, pessoa.Id);

        foreach (byte[] bytes in new[] { _png, _jpeg })
        {
            await using PessoasDbContext envio = banco.CriarContexto(empresa);
            Assert.True((await EnviarAsync(envio, new FotoPessoaRepository(envio), pessoa.Id, bytes)).IsSuccess);
        }

        await using (PessoasDbContext remocao = banco.CriarContexto(empresa))
        {
            Assert.True((await RemoverPeloHandlerAsync(remocao, new FotoPessoaRepository(remocao), pessoa.Id)).IsSuccess);
        }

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

    private static Task<Result> EnviarAsync(PessoasDbContext contexto, IFotoPessoaRepository fotos, Guid pessoaId, byte[] bytes) =>
        new EnviarFotoHandler(new PessoaRepository(contexto), fotos, contexto)
            .ExecutarAsync(new EnviarFotoCommand(pessoaId, bytes), Cancelamento);

    private static Task<Result> RemoverPeloHandlerAsync(PessoasDbContext contexto, IFotoPessoaRepository fotos, Guid pessoaId) =>
        new RemoverFotoHandler(new PessoaRepository(contexto), fotos, contexto)
            .ExecutarAsync(new RemoverFotoCommand(pessoaId), Cancelamento);

    // A exclusão e a exclusão definitiva inteiras, pelos handlers reais, aceitas, cada uma no seu contexto: a pessoa lida pelo envio
    // ainda não estava excluída, e por isso a verificação do domínio (D13) deixou o envio seguir.
    private async Task ExcluirDefinitivamenteAsync(Guid empresa, Guid pessoaId)
    {
        await using (PessoasDbContext exclusao = banco.CriarContexto(empresa))
        {
            Result excluida = await new ExcluirPessoaHandler(new PessoaRepository(exclusao), exclusao, new PessoaConsultas(exclusao))
                .ExecutarAsync(new ExcluirPessoaCommand(pessoaId), Cancelamento);
            Assert.True(excluida.IsSuccess);
        }

        await using PessoasDbContext remocao = banco.CriarContexto(empresa);
        Result removida = await new ExcluirPessoaDefinitivamenteHandler(new PessoaRepository(remocao), remocao)
            .ExecutarAsync(new ExcluirPessoaDefinitivamenteCommand(pessoaId), Cancelamento);
        Assert.True(removida.IsSuccess);
    }

    private static void AssertFoto(FotoPessoa? foto, TipoFoto tipo, byte[] bytes)
    {
        Assert.NotNull(foto);
        Assert.Equal(tipo, foto.Foto.Tipo);
        Assert.Equal(bytes, foto.Foto.Conteudo.ToArray());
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

    // O repositório real, com outra operação gravada logo depois da primeira leitura da foto: entre a leitura e a gravação do
    // handler, como numa corrida real; na nova tentativa, a leitura já vê o estado gravado.
    private sealed class FotosComOperacaoNoMeio(IFotoPessoaRepository fotos, Func<Task> operacao) : IFotoPessoaRepository
    {
        public int OperacoesNoMeio { get; private set; }

        public async Task<FotoPessoa?> ObterAsync(Guid pessoaId, CancellationToken cancellationToken)
        {
            FotoPessoa? foto = await fotos.ObterAsync(pessoaId, cancellationToken);
            if (OperacoesNoMeio == 0)
            {
                OperacoesNoMeio++;
                await operacao();
            }

            return foto;
        }

        public void Adicionar(FotoPessoa foto) => fotos.Adicionar(foto);

        public void Remover(FotoPessoa foto) => fotos.Remover(foto);
    }
}
