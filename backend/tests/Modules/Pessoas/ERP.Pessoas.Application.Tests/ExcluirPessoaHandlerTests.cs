using ERP.Pessoas.Application.Exclusao;
using ERP.Pessoas.Application.Tests.Dubles;
using ERP.Pessoas.Domain;
using ERP.SharedKernel;

namespace ERP.Pessoas.Application.Tests;

/// <summary>Exclusão com dublês, sem banco: clientes vinculados, pessoa não encontrada e a nova tentativa no conflito da gravação (passo 3 da atividade 6.6).</summary>
/// <remarks>
/// A releitura do <see cref="BancoEmMemoria"/> devolve a instância já excluída em memória; quando o banco real devolveria a pessoa
/// ainda não excluída, o <see cref="BancoEmMemoria.AoConflitar"/> a devolve ao estado gravado. As duas operações reais ficam no LocalDB.
/// </remarks>
public class ExcluirPessoaHandlerTests
{
    private static readonly DateOnly _hoje = new(2026, 12, 31);

    private static readonly Error _clientesVinculados = new(
        "Vendedor.ClientesVinculados",
        "O vendedor possui clientes vinculados; substitua ou remova o vendedor responsável desses clientes antes.");

    private static readonly Error _jaExcluida = new("Pessoa.Exclusao.JaExcluida", "A pessoa já está excluída.");

    private static readonly Error _naoEncontrada =
        new("Pessoa.NaoEncontrada", "A pessoa não foi encontrada.", ErrorType.NotFound);

    private static readonly Error _conflito = new(
        "Pessoa.ConflitoDeEdicao",
        "A pessoa foi alterada por outro usuário e precisa ser aberta de novo.",
        ErrorType.Conflict);

    private static CancellationToken Cancelamento => TestContext.Current.CancellationToken;

    private readonly ConsultasEmMemoria _consultas = new();

    private readonly BancoEmMemoria _banco;

    public ExcluirPessoaHandlerTests() => _banco = new BancoEmMemoria(_consultas);

    // Exclusão (RN-26 e RN-16): a Application pergunta pelos outros clientes vinculados, e a recusa vem do domínio.

    [Fact]
    public async Task A_pessoa_sem_clientes_vinculados_e_excluida_e_gravada_uma_vez()
    {
        Pessoa pessoa = Guardar(Cadastro());

        Result resultado = await ExcluirAsync(pessoa.Id);

        Assert.True(resultado.IsSuccess);
        Assert.True(pessoa.Excluida);
        Assert.Equal(1, _banco.Gravacoes);
    }

    [Fact]
    public async Task A_consulta_pergunta_pelos_clientes_vinculados_a_propria_pessoa()
    {
        Pessoa pessoa = Guardar(Cadastro() with { Vendedor = new DadosVendedor() });

        await ExcluirAsync(pessoa.Id);

        Assert.Equal([$"ClientesVinculados {pessoa.Id}"], _consultas.Verificacoes);
    }

    [Fact]
    [Trait("CA", "CA-353")]
    public async Task O_vendedor_com_outros_clientes_vinculados_nao_e_excluido()
    {
        Pessoa pessoa = Guardar(Cadastro() with { Vendedor = new DadosVendedor() });
        _consultas.VendedoresComOutrosClientes.Add(pessoa.Id);

        Result resultado = await ExcluirAsync(pessoa.Id);

        Assert.Equal([_clientesVinculados], resultado.Errors);
        Assert.False(pessoa.Excluida);
        Assert.Equal(0, _banco.Gravacoes);
    }

    [Fact]
    [Trait("CA", "CA-354")]
    [Trait("CA", "CA-361")]
    public async Task O_vendedor_sem_outros_clientes_vinculados_em_atividade_e_excluido()
    {
        Pessoa pessoa = Guardar(Cadastro() with { Vendedor = new DadosVendedor() });

        Result resultado = await ExcluirAsync(pessoa.Id);

        Assert.True(resultado.IsSuccess);
        Assert.True(pessoa.Excluida);
        Assert.Equal(1, _banco.Gravacoes);
    }

    [Fact]
    [Trait("CA", "CA-357")]
    public async Task A_propria_vendedora_e_excluida_com_o_vinculo_consigo_mesma()
    {
        Pessoa pessoa = Guardar(Cadastro() with { Vendedor = new DadosVendedor() });
        Assert.True(pessoa.IncluirCliente(new DadosCliente { VendedorResponsavelId = pessoa.Id }).IsSuccess);

        Result resultado = await ExcluirAsync(pessoa.Id);

        Assert.True(resultado.IsSuccess);
        Assert.True(pessoa.Excluida);
        Assert.Equal(pessoa.Id, pessoa.Cliente?.VendedorResponsavelId);
    }

    // Pessoa não encontrada (RF-10 e TESTE-02): a de outra empresa e a inexistente chegam iguais do repositório.

    [Fact]
    [Trait("CA", "CA-295")]
    [Trait("CA", "CA-296")]
    public async Task A_pessoa_nao_encontrada_e_recusada_sem_gravar()
    {
        Result resultado = await ExcluirAsync(Guid.CreateVersion7());

        Assert.Equal([_naoEncontrada], resultado.Errors);
        Assert.Equal(0, _banco.Gravacoes);
    }

    [Fact]
    public async Task A_pessoa_ja_excluida_e_recusada_sem_consultar_os_clientes_e_sem_gravar()
    {
        Pessoa pessoa = Guardar(Cadastro());
        Assert.True(pessoa.Excluir(possuiClientesVinculados: false).IsSuccess);

        Result resultado = await ExcluirAsync(pessoa.Id);

        Assert.Equal([_jaExcluida], resultado.Errors);
        Assert.Empty(_consultas.Verificacoes);
        Assert.Equal(0, _banco.Gravacoes);
    }

    // Conflito na gravação (RNF-03): outra operação gravou a pessoa depois da leitura; a exclusão lê e verifica de novo, uma vez.

    [Fact]
    [Trait("CA", "CA-448")]
    public async Task No_conflito_com_a_pessoa_excluida_por_outro_usuario_a_recusa_e_a_de_ja_excluida()
    {
        Pessoa pessoa = Guardar(Cadastro());
        _banco.ConflitosNaGravacao.Enqueue(pessoa.Id);

        Result resultado = await ExcluirAsync(pessoa.Id);

        Assert.Equal([_jaExcluida], resultado.Errors);
        Assert.Equal(2, _banco.Leituras);
        Assert.Equal(1, _banco.Gravacoes);
    }

    [Fact]
    [Trait("CA", "CA-450")]
    public async Task No_conflito_com_um_cliente_vinculado_por_outro_usuario_a_recusa_e_a_dos_clientes_vinculados()
    {
        Pessoa pessoa = Guardar(Cadastro() with { Vendedor = new DadosVendedor() });
        _banco.ConflitosNaGravacao.Enqueue(pessoa.Id);
        _banco.AoConflitar = () =>
        {
            VoltarAoEstadoGravado(pessoa);
            _consultas.VendedoresComOutrosClientes.Add(pessoa.Id);
        };

        Result resultado = await ExcluirAsync(pessoa.Id);

        Assert.Equal([_clientesVinculados], resultado.Errors);
        Assert.False(pessoa.Excluida);
        Assert.Equal(2, _banco.Leituras);
        Assert.Equal(1, _banco.Gravacoes);
    }

    [Fact]
    public async Task No_conflito_sem_mudanca_que_impeca_a_nova_tentativa_grava()
    {
        Pessoa pessoa = Guardar(Cadastro());
        _banco.ConflitosNaGravacao.Enqueue(pessoa.Id);
        _banco.AoConflitar = () => VoltarAoEstadoGravado(pessoa);

        Result resultado = await ExcluirAsync(pessoa.Id);

        Assert.True(resultado.IsSuccess);
        Assert.True(pessoa.Excluida);
        Assert.Equal(2, _banco.Gravacoes);
    }

    [Fact]
    public async Task O_segundo_conflito_vira_o_conflito_de_edicao()
    {
        Pessoa pessoa = Guardar(Cadastro());
        _banco.ConflitosNaGravacao.Enqueue(pessoa.Id);
        _banco.ConflitosNaGravacao.Enqueue(pessoa.Id);
        _banco.AoConflitar = () => VoltarAoEstadoGravado(pessoa);

        Result resultado = await ExcluirAsync(pessoa.Id);

        Assert.Equal([_conflito], resultado.Errors);
        Assert.Equal(2, _banco.Gravacoes);
    }

    // O banco real descarta a exclusão pendente e relê a pessoa gravada, ainda não excluída; em memória, a mesma instância volta a esse estado.
    private static void VoltarAoEstadoGravado(Pessoa pessoa) =>
        Assert.True(pessoa.Restaurar(VerificacoesDoCadastro.SemValoresEmUso, vendedorResponsavelExercePapel: true).IsSuccess);

    private Task<Result> ExcluirAsync(Guid id) =>
        new ExcluirPessoaHandler(_banco, _banco, _consultas).ExecutarAsync(new ExcluirPessoaCommand(id), Cancelamento);

    private Pessoa Guardar(DadosCadastroPessoa dados)
    {
        Pessoa pessoa = Pessoa.Cadastrar(dados, _hoje, VerificacoesDoCadastro.SemValoresEmUso).Value;
        _banco.Pessoas.Add(pessoa);
        return pessoa;
    }

    private static DadosCadastroPessoa Cadastro() => new()
    {
        Tipo = TipoPessoa.Fisica,
        Nome = "Maria Silva",
        Email = "maria@empresa.com",
    };
}
