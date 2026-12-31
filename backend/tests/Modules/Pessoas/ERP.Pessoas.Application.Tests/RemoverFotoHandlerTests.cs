using ERP.Pessoas.Application.FotoDaPessoa;
using ERP.Pessoas.Application.Tests.Dubles;
using ERP.Pessoas.Domain;
using ERP.SharedKernel;

namespace ERP.Pessoas.Application.Tests;

/// <summary>Remoção da foto com dublês, sem banco: 204 também sem foto (D2), recusa da pessoa excluída (D3 e D13) e a nova tentativa (D7 e D20 da atividade 6.7).</summary>
/// <remarks>A tradução das recusas do banco está no LocalDB (<c>FotoPessoaPersistenciaTests</c>); aqui, a outra operação é simulada pelo <see cref="BancoEmMemoria.AoConflitar"/>.</remarks>
public class RemoverFotoHandlerTests
{
    private static readonly DateOnly _hoje = new(2026, 12, 31);

    private static readonly byte[] _png = Arquivo([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A], 100);

    private static readonly byte[] _jpeg = Arquivo([0xFF, 0xD8, 0xFF], 100);

    private static readonly Error _naoEncontrada =
        new("Pessoa.NaoEncontrada", "A pessoa não foi encontrada.", ErrorType.NotFound);

    private static readonly Error _pessoaExcluida =
        new("Pessoa.Excluida", "A pessoa está excluída e precisa ser restaurada antes.");

    private static readonly Error _conflito = new(
        "Pessoa.ConflitoDeEdicao",
        "A pessoa foi alterada por outro usuário e precisa ser aberta de novo.",
        ErrorType.Conflict);

    private static CancellationToken Cancelamento => TestContext.Current.CancellationToken;

    private readonly ConsultasEmMemoria _consultas = new();

    private readonly BancoEmMemoria _banco;

    public RemoverFotoHandlerTests() => _banco = new BancoEmMemoria(_consultas);

    // Remoção (D2): a foto guardada sai na gravação; sem foto, o estado pedido já existe, e nada é gravado.

    [Fact]
    public async Task A_foto_guardada_e_removida_com_uma_gravacao()
    {
        Pessoa pessoa = Guardar(Cadastro());
        GuardarFoto(pessoa.Id, _png);

        Result resultado = await RemoverAsync(pessoa.Id);

        Assert.True(resultado.IsSuccess);
        Assert.Empty(_banco.Fotos);
        Assert.Equal(1, _banco.Gravacoes);
    }

    [Fact]
    public async Task A_pessoa_sem_foto_tem_sucesso_sem_gravar()
    {
        Pessoa pessoa = Guardar(Cadastro());

        Result resultado = await RemoverAsync(pessoa.Id);

        Assert.True(resultado.IsSuccess);
        Assert.Equal(0, _banco.Gravacoes);
    }

    // Recusas (D3, D13 e D20): pessoa não encontrada e pessoa excluída, com ou sem foto; nada é gravado.

    [Fact]
    public async Task A_pessoa_nao_encontrada_e_recusada()
    {
        Result resultado = await RemoverAsync(Guid.CreateVersion7());

        Assert.Equal([_naoEncontrada], resultado.Errors);
        Assert.Equal(0, _banco.Gravacoes);
    }

    [Fact]
    public async Task A_pessoa_excluida_e_recusada_e_a_foto_guardada_continua()
    {
        Pessoa pessoa = Guardar(Cadastro());
        FotoPessoa guardada = GuardarFoto(pessoa.Id, _png);
        Excluir(pessoa);

        Result resultado = await RemoverAsync(pessoa.Id);

        Assert.Equal([_pessoaExcluida], resultado.Errors);
        Assert.Same(guardada, _banco.Fotos[pessoa.Id]);
        Assert.Equal(0, _banco.Gravacoes);
    }

    [Fact]
    public async Task A_pessoa_excluida_sem_foto_tambem_e_recusada()
    {
        Pessoa pessoa = Guardar(Cadastro());
        Excluir(pessoa);

        Result resultado = await RemoverAsync(pessoa.Id);

        Assert.Equal([_pessoaExcluida], resultado.Errors);
        Assert.Equal(0, _banco.Gravacoes);
    }

    // Conflito na gravação (D20): outra operação gravou depois da leitura; de novo, uma vez, com o estado gravado.

    [Fact]
    public async Task No_conflito_com_outra_remocao_a_nova_tentativa_tem_sucesso_sem_gravar()
    {
        Pessoa pessoa = Guardar(Cadastro());
        GuardarFoto(pessoa.Id, _png);
        _banco.ConflitosNaGravacao.Enqueue(pessoa.Id);
        _banco.AoConflitar = () => _banco.Fotos.Remove(pessoa.Id);

        Result resultado = await RemoverAsync(pessoa.Id);

        Assert.True(resultado.IsSuccess);
        Assert.Empty(_banco.Fotos);
        Assert.Equal(2, _banco.Leituras);
        Assert.Equal(1, _banco.Gravacoes);
    }

    [Fact]
    public async Task No_conflito_com_um_envio_a_nova_tentativa_remove_a_foto_que_ele_gravou()
    {
        Pessoa pessoa = Guardar(Cadastro());
        GuardarFoto(pessoa.Id, _png);
        _banco.ConflitosNaGravacao.Enqueue(pessoa.Id);
        _banco.AoConflitar = () => GuardarFoto(pessoa.Id, _jpeg);

        Result resultado = await RemoverAsync(pessoa.Id);

        Assert.True(resultado.IsSuccess);
        Assert.Empty(_banco.Fotos);
        Assert.Equal(2, _banco.Gravacoes);
    }

    [Fact]
    public async Task No_conflito_com_a_exclusao_definitiva_a_remocao_recebe_o_404_da_pessoa()
    {
        Pessoa pessoa = Guardar(Cadastro());
        GuardarFoto(pessoa.Id, _png);
        _banco.ConflitosNaGravacao.Enqueue(pessoa.Id);
        _banco.AoConflitar = () =>
        {
            _banco.Pessoas.Remove(pessoa);
            _banco.Fotos.Remove(pessoa.Id);
        };

        Result resultado = await RemoverAsync(pessoa.Id);

        Assert.Equal([_naoEncontrada], resultado.Errors);
        Assert.Equal(2, _banco.Leituras);
        Assert.Equal(1, _banco.Gravacoes);
    }

    [Fact]
    public async Task O_segundo_conflito_vira_o_conflito_de_edicao()
    {
        Pessoa pessoa = Guardar(Cadastro());
        FotoPessoa guardada = GuardarFoto(pessoa.Id, _png);
        _banco.ConflitosNaGravacao.Enqueue(pessoa.Id);
        _banco.ConflitosNaGravacao.Enqueue(pessoa.Id);

        Result resultado = await RemoverAsync(pessoa.Id);

        Assert.Equal([_conflito], resultado.Errors);
        Assert.Same(guardada, _banco.Fotos[pessoa.Id]);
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

    private Task<Result> RemoverAsync(Guid pessoaId) =>
        new RemoverFotoHandler(_banco, _banco, _banco)
            .ExecutarAsync(new RemoverFotoCommand(pessoaId), Cancelamento);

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
}
