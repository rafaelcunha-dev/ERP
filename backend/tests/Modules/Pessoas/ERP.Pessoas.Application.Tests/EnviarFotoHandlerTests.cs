using ERP.Pessoas.Application.FotoDaPessoa;
using ERP.Pessoas.Application.Tests.Dubles;
using ERP.Pessoas.Domain;
using ERP.SharedKernel;

namespace ERP.Pessoas.Application.Tests;

/// <summary>Envio da foto com dublês, sem banco: inclusão e troca (D15), ordem das recusas (D3, D13 e D20) e a nova tentativa (D7 e D20 da atividade 6.7).</summary>
/// <remarks>A tradução das recusas do banco e a corrida real com a exclusão definitiva estão no LocalDB (<c>FotoPessoaPersistenciaTests</c>); aqui, a outra operação é simulada pelo <see cref="BancoEmMemoria.AoConflitar"/>.</remarks>
public class EnviarFotoHandlerTests
{
    private static readonly DateOnly _hoje = new(2026, 12, 31);

    private static readonly byte[] _png = Arquivo([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A], 100);

    private static readonly byte[] _jpeg = Arquivo([0xFF, 0xD8, 0xFF], 100);

    private static readonly byte[] _pdfAcimaDoLimite = Arquivo([.. "%PDF-1.7"u8], Foto.TamanhoMaximo + 1);

    private static readonly Error _naoEncontrada =
        new("Pessoa.NaoEncontrada", "A pessoa não foi encontrada.", ErrorType.NotFound);

    private static readonly Error _pessoaExcluida =
        new("Pessoa.Excluida", "A pessoa está excluída e precisa ser restaurada antes.");

    private static readonly Error _formato =
        new("Foto.Formato", "A foto deve ser uma imagem PNG, JPEG ou WEBP.");

    private static readonly Error _tamanho =
        new("Foto.Tamanho", "A foto deve ter no máximo 2 MB (2.097.152 bytes).");

    private static readonly Error _conflito = new(
        "Pessoa.ConflitoDeEdicao",
        "A pessoa foi alterada por outro usuário e precisa ser aberta de novo.",
        ErrorType.Conflict);

    private static CancellationToken Cancelamento => TestContext.Current.CancellationToken;

    private readonly ConsultasEmMemoria _consultas = new();

    private readonly BancoEmMemoria _banco;

    public EnviarFotoHandlerTests() => _banco = new BancoEmMemoria(_consultas);

    // Inclusão e troca (D15): a foto nova entra na gravação; a guardada é trocada na mesma entidade.

    [Fact]
    public async Task A_pessoa_sem_foto_recebe_a_foto_com_uma_gravacao()
    {
        Pessoa pessoa = Guardar(Cadastro());

        Result resultado = await EnviarAsync(pessoa.Id, _png);

        Assert.True(resultado.IsSuccess);
        AssertFotoGuardada(pessoa.Id, TipoFoto.Png, _png);
        Assert.Equal(1, _banco.Gravacoes);
    }

    [Fact]
    public async Task A_pessoa_com_foto_tem_a_foto_trocada_na_mesma_entidade()
    {
        Pessoa pessoa = Guardar(Cadastro());
        FotoPessoa guardada = GuardarFoto(pessoa.Id, _png);

        Result resultado = await EnviarAsync(pessoa.Id, _jpeg);

        Assert.True(resultado.IsSuccess);
        Assert.Same(guardada, _banco.Fotos[pessoa.Id]);
        AssertFotoGuardada(pessoa.Id, TipoFoto.Jpeg, _jpeg);
        Assert.Equal(1, _banco.Gravacoes);
    }

    // Ordem das recusas, a da alteração (D20): pessoa não encontrada, pessoa excluída (D3 e D13) e os motivos da RN-08 (D10); nada é gravado.

    [Fact]
    public async Task A_pessoa_nao_encontrada_e_recusada_antes_da_foto()
    {
        Result resultado = await EnviarAsync(Guid.CreateVersion7(), _pdfAcimaDoLimite);

        Assert.Equal([_naoEncontrada], resultado.Errors);
        Assert.Empty(_banco.Fotos);
        Assert.Equal(0, _banco.Gravacoes);
    }

    [Fact]
    public async Task A_pessoa_excluida_e_recusada_e_a_foto_guardada_continua_a_mesma()
    {
        Pessoa pessoa = Guardar(Cadastro());
        GuardarFoto(pessoa.Id, _png);
        Excluir(pessoa);

        Result resultado = await EnviarAsync(pessoa.Id, _jpeg);

        Assert.Equal([_pessoaExcluida], resultado.Errors);
        AssertFotoGuardada(pessoa.Id, TipoFoto.Png, _png);
        Assert.Equal(0, _banco.Gravacoes);
    }

    [Fact]
    public async Task A_pessoa_excluida_e_recusada_antes_da_foto()
    {
        Pessoa pessoa = Guardar(Cadastro());
        Excluir(pessoa);

        Result resultado = await EnviarAsync(pessoa.Id, _pdfAcimaDoLimite);

        Assert.Equal([_pessoaExcluida], resultado.Errors);
        Assert.Empty(_banco.Fotos);
        Assert.Equal(0, _banco.Gravacoes);
    }

    [Fact]
    public async Task A_foto_invalida_recebe_os_motivos_da_RN_08_sem_gravar()
    {
        Pessoa pessoa = Guardar(Cadastro());

        Result resultado = await EnviarAsync(pessoa.Id, _pdfAcimaDoLimite);

        Assert.Equal([_formato, _tamanho], resultado.Errors);
        Assert.Empty(_banco.Fotos);
        Assert.Equal(0, _banco.Gravacoes);
    }

    // Conflito na gravação (D20): outra operação gravou depois da leitura; de novo, uma vez, com o estado gravado.

    [Fact]
    public async Task No_conflito_com_outro_envio_a_nova_tentativa_troca_a_foto_que_ele_gravou()
    {
        Pessoa pessoa = Guardar(Cadastro());
        _banco.ConflitosNaGravacao.Enqueue(pessoa.Id);
        _banco.AoConflitar = () => GuardarFoto(pessoa.Id, _jpeg);

        Result resultado = await EnviarAsync(pessoa.Id, _png);

        Assert.True(resultado.IsSuccess);
        AssertFotoGuardada(pessoa.Id, TipoFoto.Png, _png);
        Assert.Equal(2, _banco.Gravacoes);
    }

    [Fact]
    public async Task No_conflito_com_a_exclusao_definitiva_o_envio_recebe_o_404_da_pessoa()
    {
        Pessoa pessoa = Guardar(Cadastro());
        _banco.ConflitosNaGravacao.Enqueue(pessoa.Id);
        _banco.AoConflitar = () => _banco.Pessoas.Remove(pessoa);

        Result resultado = await EnviarAsync(pessoa.Id, _png);

        Assert.Equal([_naoEncontrada], resultado.Errors);
        Assert.Empty(_banco.Fotos);
        Assert.Equal(2, _banco.Leituras);
        Assert.Equal(1, _banco.Gravacoes);
    }

    [Fact]
    public async Task O_segundo_conflito_vira_o_conflito_de_edicao()
    {
        Pessoa pessoa = Guardar(Cadastro());
        _banco.ConflitosNaGravacao.Enqueue(pessoa.Id);
        _banco.ConflitosNaGravacao.Enqueue(pessoa.Id);

        Result resultado = await EnviarAsync(pessoa.Id, _png);

        Assert.Equal([_conflito], resultado.Errors);
        Assert.Empty(_banco.Fotos);
        Assert.Equal(2, _banco.Gravacoes);
    }

    private static byte[] Arquivo(byte[] assinatura, int tamanho)
    {
        byte[] bytes = new byte[tamanho];
        assinatura.CopyTo(bytes, 0);
        return bytes;
    }

    private static void Excluir(Pessoa pessoa) =>
        Assert.True(pessoa.Excluir(possuiClientesVinculados: false).IsSuccess);

    private static DadosCadastroPessoa Cadastro() => new()
    {
        Tipo = TipoPessoa.Fisica,
        Nome = "Maria Silva",
        Email = "maria@empresa.com",
    };

    private Task<Result> EnviarAsync(Guid pessoaId, byte[] conteudo) =>
        new EnviarFotoHandler(_banco, _banco, _banco)
            .ExecutarAsync(new EnviarFotoCommand(pessoaId, conteudo), Cancelamento);

    private Pessoa Guardar(DadosCadastroPessoa dados)
    {
        Pessoa pessoa = Pessoa.Cadastrar(dados, _hoje, VerificacoesDoCadastro.SemValoresEmUso).Value;
        _banco.Pessoas.Add(pessoa);
        return pessoa;
    }

    private FotoPessoa GuardarFoto(Guid pessoaId, byte[] conteudo)
    {
        FotoPessoa foto = FotoPessoa.Criar(pessoaId, Foto.Criar(conteudo).Value);
        _banco.Fotos[pessoaId] = foto;
        return foto;
    }

    private void AssertFotoGuardada(Guid pessoaId, TipoFoto tipo, byte[] conteudo)
    {
        Foto foto = _banco.Fotos[pessoaId].Foto;
        Assert.Equal(tipo, foto.Tipo);
        Assert.Equal(conteudo, foto.Conteudo.ToArray());
    }
}
