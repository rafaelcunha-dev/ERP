using ERP.Pessoas.Application.ExclusaoDefinitiva;
using ERP.Pessoas.Application.Tests.Dubles;
using ERP.Pessoas.Domain;
using ERP.SharedKernel;

namespace ERP.Pessoas.Application.Tests;

/// <summary>Exclusão definitiva com dublês, sem banco: verificação do domínio, vínculos guardados desfeitos na mesma gravação e a nova tentativa (parte 5a da atividade 6.6).</summary>
/// <remarks>A cascata das partes e a remoção no banco real estão no LocalDB (<c>ExclusaoDefinitivaTests</c>); aqui, a remoção só vale na gravação aceita.</remarks>
public class ExcluirPessoaDefinitivamenteHandlerTests
{
    private static readonly DateOnly _hoje = new(2026, 12, 31);

    private static readonly Error _naoExcluida =
        new("Pessoa.ExclusaoDefinitiva.NaoExcluida", "A pessoa precisa ser excluída antes.");

    private static readonly Error _naoEncontrada =
        new("Pessoa.NaoEncontrada", "A pessoa não foi encontrada.", ErrorType.NotFound);

    private static readonly Error _conflito = new(
        "Pessoa.ConflitoDeEdicao",
        "A pessoa foi alterada por outro usuário e precisa ser aberta de novo.",
        ErrorType.Conflict);

    private static CancellationToken Cancelamento => TestContext.Current.CancellationToken;

    private readonly ConsultasEmMemoria _consultas = new();

    private readonly BancoEmMemoria _banco;

    public ExcluirPessoaDefinitivamenteHandlerTests() => _banco = new BancoEmMemoria(_consultas);

    // Exclusão definitiva (RN-28): só a pessoa excluída, verificada pelo domínio.

    [Fact]
    [Trait("CA", "CA-309")]
    public async Task A_pessoa_excluida_e_removida_com_uma_gravacao()
    {
        Pessoa pessoa = GuardarExcluida(Cadastro() with { Cliente = new DadosCliente() });

        Result resultado = await ExcluirDefinitivamenteAsync(pessoa.Id);

        Assert.True(resultado.IsSuccess);
        Assert.Equal([pessoa], _banco.Removidas);
        Assert.Equal(1, _banco.Gravacoes);
    }

    [Fact]
    [Trait("CA", "CA-311")]
    public async Task A_pessoa_nao_excluida_e_recusada_sem_ler_os_clientes_e_sem_remover()
    {
        Pessoa vendedora = Guardar(Cadastro() with { Vendedor = new DadosVendedor() });
        Pessoa cliente = GuardarExcluida(ClienteDe(vendedora));

        Result resultado = await ExcluirDefinitivamenteAsync(vendedora.Id);

        Assert.Equal([_naoExcluida], resultado.Errors);
        Assert.Equal(vendedora.Id, cliente.Cliente?.VendedorResponsavelId);
        Assert.Empty(_banco.Removidas);
        Assert.Equal(0, _banco.Gravacoes);
    }

    [Fact]
    [Trait("CA", "CA-312")]
    [Trait("CA", "CA-313")]
    public async Task A_pessoa_nao_encontrada_e_recusada_sem_remover()
    {
        Result resultado = await ExcluirDefinitivamenteAsync(Guid.CreateVersion7());

        Assert.Equal([_naoEncontrada], resultado.Errors);
        Assert.Equal(0, _banco.Gravacoes);
    }

    // Vínculos guardados com a pessoa vendedora (RN-28): desfeitos na mesma gravação da remoção.

    [Fact]
    [Trait("CA", "CA-365")]
    public async Task Os_clientes_excluido_e_retirado_ficam_sem_vendedor_na_mesma_gravacao_da_remocao()
    {
        Pessoa vendedora = Guardar(Cadastro() with { Vendedor = new DadosVendedor() });
        Pessoa excluido = GuardarExcluida(ClienteDe(vendedora));
        Pessoa retirado = Guardar(ClienteDe(vendedora));
        Assert.True(retirado.RetirarCliente().IsSuccess);
        Excluir(vendedora);

        Result resultado = await ExcluirDefinitivamenteAsync(vendedora.Id);

        Assert.True(resultado.IsSuccess);
        Assert.Null(excluido.Cliente?.VendedorResponsavelId);
        Assert.Null(retirado.Cliente?.VendedorResponsavelId);
        Assert.Equal([vendedora], _banco.Removidas);
        Assert.Equal(1, _banco.Gravacoes);
    }

    [Fact]
    [Trait("CA", "CA-372")]
    public async Task A_vendedora_com_o_papel_ja_retirado_tambem_desfaz_os_vinculos_guardados()
    {
        Pessoa vendedora = Guardar(Cadastro() with { Vendedor = new DadosVendedor() });
        Pessoa cliente = GuardarExcluida(ClienteDe(vendedora));
        Assert.True(vendedora.RetirarVendedor(possuiOutrosClientesVinculados: false).IsSuccess);
        Excluir(vendedora);

        Result resultado = await ExcluirDefinitivamenteAsync(vendedora.Id);

        Assert.True(resultado.IsSuccess);
        Assert.Null(cliente.Cliente?.VendedorResponsavelId);
        Assert.Equal([vendedora], _banco.Removidas);
    }

    // Operação única (RN-28): a falha da gravação chega a quem chamou, sem nada removido.

    [Fact]
    [Trait("CA", "CA-370")]
    public async Task A_falha_da_gravacao_chega_a_quem_chamou_sem_nada_removido()
    {
        Pessoa vendedora = Guardar(Cadastro() with { Vendedor = new DadosVendedor() });
        GuardarExcluida(ClienteDe(vendedora));
        Excluir(vendedora);
        InvalidOperationException falha = new("Falha da gravação.");
        _banco.FalhaNaGravacao = falha;

        InvalidOperationException lancada =
            await Assert.ThrowsAsync<InvalidOperationException>(() => ExcluirDefinitivamenteAsync(vendedora.Id));

        Assert.Same(falha, lancada);
        Assert.Empty(_banco.Removidas);
        Assert.Contains(vendedora, _banco.Pessoas);
    }

    // Conflito na gravação (RNF-03): outra operação gravou a pessoa ou um cliente depois da leitura; de novo, uma vez.

    [Fact]
    public async Task No_conflito_com_um_cliente_restaurado_por_outra_operacao_a_nova_tentativa_remove()
    {
        Pessoa vendedora = Guardar(Cadastro() with { Vendedor = new DadosVendedor() });
        Pessoa cliente = GuardarExcluida(ClienteDe(vendedora));
        Excluir(vendedora);
        _banco.ConflitosNaGravacao.Enqueue(cliente.Id);
        _banco.AoConflitar = () =>
            Assert.True(cliente.Restaurar(VerificacoesDoCadastro.SemValoresEmUso, vendedorResponsavelExercePapel: false).IsSuccess);

        Result resultado = await ExcluirDefinitivamenteAsync(vendedora.Id);

        Assert.True(resultado.IsSuccess);
        Assert.False(cliente.Excluida);
        Assert.Equal([vendedora], _banco.Removidas);
        Assert.Equal(2, _banco.Gravacoes);
    }

    [Fact]
    public async Task No_conflito_com_a_pessoa_restaurada_por_outra_operacao_a_recusa_e_a_de_nao_excluida()
    {
        Pessoa pessoa = GuardarExcluida(Cadastro());
        _banco.ConflitosNaGravacao.Enqueue(pessoa.Id);
        _banco.AoConflitar = () =>
            Assert.True(pessoa.Restaurar(VerificacoesDoCadastro.SemValoresEmUso, vendedorResponsavelExercePapel: true).IsSuccess);

        Result resultado = await ExcluirDefinitivamenteAsync(pessoa.Id);

        Assert.Equal([_naoExcluida], resultado.Errors);
        Assert.Empty(_banco.Removidas);
        Assert.Equal(2, _banco.Leituras);
        Assert.Equal(1, _banco.Gravacoes);
    }

    [Fact]
    public async Task O_segundo_conflito_vira_o_conflito_de_edicao()
    {
        Pessoa pessoa = GuardarExcluida(Cadastro());
        _banco.ConflitosNaGravacao.Enqueue(pessoa.Id);
        _banco.ConflitosNaGravacao.Enqueue(pessoa.Id);

        Result resultado = await ExcluirDefinitivamenteAsync(pessoa.Id);

        Assert.Equal([_conflito], resultado.Errors);
        Assert.Empty(_banco.Removidas);
        Assert.Equal(2, _banco.Gravacoes);
    }

    private static void Excluir(Pessoa pessoa) =>
        Assert.True(pessoa.Excluir(possuiClientesVinculados: false).IsSuccess);

    private Task<Result> ExcluirDefinitivamenteAsync(Guid id) =>
        new ExcluirPessoaDefinitivamenteHandler(_banco, _banco)
            .ExecutarAsync(new ExcluirPessoaDefinitivamenteCommand(id), Cancelamento);

    private Pessoa Guardar(DadosCadastroPessoa dados)
    {
        Pessoa pessoa = Pessoa.Cadastrar(dados, _hoje, VerificacoesDoCadastro.SemValoresEmUso).Value;
        _banco.Pessoas.Add(pessoa);
        return pessoa;
    }

    private Pessoa GuardarExcluida(DadosCadastroPessoa dados)
    {
        Pessoa pessoa = Guardar(dados);
        Excluir(pessoa);
        return pessoa;
    }

    private static DadosCadastroPessoa Cadastro() => new()
    {
        Tipo = TipoPessoa.Fisica,
        Nome = "Maria Silva",
        Email = "maria@empresa.com",
    };

    private static DadosCadastroPessoa ClienteDe(Pessoa vendedora) => Cadastro() with
    {
        Email = "ana@empresa.com",
        Cliente = new DadosCliente { VendedorResponsavelId = vendedora.Id, VendedorResponsavelApto = true },
    };
}
