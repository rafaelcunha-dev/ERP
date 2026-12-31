using ERP.Pessoas.Application.Abstractions;
using ERP.Pessoas.Application.Restauracao;
using ERP.Pessoas.Application.Tests.Dubles;
using ERP.Pessoas.Domain;
using ERP.SharedKernel;

namespace ERP.Pessoas.Application.Tests;

/// <summary>Restauração com dublês, sem banco: unicidade, vendedor responsável no momento da restauração, aviso, proteção da vendedora e a nova tentativa (passo 4 da atividade 6.6).</summary>
/// <remarks>
/// A releitura do <see cref="BancoEmMemoria"/> devolve a instância já restaurada em memória; quando o banco real devolveria a pessoa
/// ainda excluída, o <see cref="BancoEmMemoria.AoConflitar"/> a devolve ao estado gravado. As duas operações reais ficam no LocalDB.
/// </remarks>
public class RestaurarPessoaHandlerTests
{
    private static readonly DateOnly _hoje = new(2026, 12, 31);

    private static readonly Guid _vendedoraB = Guid.CreateVersion7();

    private static readonly Error _emailEmUso =
        new("Pessoa.Email.JaCadastrado", "O e-mail já pertence a outra pessoa.", field: "Email");

    private static readonly Error _cpfEmUso =
        new("Pessoa.Documento.JaCadastrado", "O CPF já pertence a outra pessoa.", field: "Documento");

    private static readonly Error _codigoEmUso = new(
        "Vendedor.Codigo.JaCadastrado", "O código de vendedor já pertence a outro vendedor.", field: "Vendedor.Codigo");

    private static readonly Error _naoExcluida = new("Pessoa.Restauracao.NaoExcluida", "A pessoa não está excluída.");

    private static readonly Error _naoEncontrada =
        new("Pessoa.NaoEncontrada", "A pessoa não foi encontrada.", ErrorType.NotFound);

    private static readonly Error _conflito = new(
        "Pessoa.ConflitoDeEdicao",
        "A pessoa foi alterada por outro usuário e precisa ser aberta de novo.",
        ErrorType.Conflict);

    private static readonly AvisoDto _semVendedorResponsavel =
        new("Cliente.VendedorResponsavel.Desfeito", "O cliente ficou sem vendedor responsável.");

    private static CancellationToken Cancelamento => TestContext.Current.CancellationToken;

    private readonly ConsultasEmMemoria _consultas = new();

    private readonly BancoEmMemoria _banco;

    public RestaurarPessoaHandlerTests() => _banco = new BancoEmMemoria(_consultas);

    // Restauração (RN-27): a pessoa volta como estava, e a resposta traz a lista de avisos.

    [Fact]
    [Trait("CA", "CA-298")]
    public async Task A_pessoa_excluida_e_restaurada_e_gravada_uma_vez_sem_avisos()
    {
        Pessoa pessoa = GuardarExcluida(Cadastro() with { Cliente = new DadosCliente() });

        Result<RestauracaoDto> resultado = await RestaurarAsync(pessoa.Id);

        Assert.True(resultado.IsSuccess);
        Assert.Empty(resultado.Value.Avisos);
        Assert.False(pessoa.Excluida);
        Assert.NotNull(pessoa.Cliente);
        Assert.Equal(1, _banco.Gravacoes);
    }

    // Unicidade na restauração (RN-27): a consulta procura os valores guardados, e a recusa vem do domínio.

    [Fact]
    public async Task A_unicidade_consulta_os_valores_guardados_sem_a_propria_pessoa()
    {
        Pessoa pessoa = GuardarExcluida(ComValoresUnicos());

        await RestaurarAsync(pessoa.Id);

        Assert.Equal(
            [
                $"Email ana@empresa.com sem {pessoa.Id}",
                $"Documento 12345678909 sem {pessoa.Id}",
                $"CodigoVendedor V01 sem {pessoa.Id}",
            ],
            _consultas.Verificacoes);
    }

    [Theory]
    [Trait("CA", "CA-301")]
    [Trait("CA", "CA-302")]
    [Trait("CA", "CA-303")]
    [InlineData(ValorUnico.Email)]
    [InlineData(ValorUnico.Documento)]
    [InlineData(ValorUnico.CodigoVendedor)]
    public async Task O_valor_guardado_em_uso_recusa_a_restauracao_sem_gravar(ValorUnico valor)
    {
        Pessoa pessoa = GuardarExcluida(ComValoresUnicos());
        Error esperado = EmUso(valor);

        Result<RestauracaoDto> resultado = await RestaurarAsync(pessoa.Id);

        Assert.Equal([esperado], resultado.Errors);
        Assert.True(pessoa.Excluida);
        Assert.Equal(0, _banco.Gravacoes);
    }

    [Fact]
    [Trait("CA", "CA-508")]
    public async Task O_email_e_o_documento_em_uso_dao_os_dois_motivos_na_ordem()
    {
        Pessoa pessoa = GuardarExcluida(ComValoresUnicos());
        _consultas.EmailsEmUso.Add("ana@empresa.com");
        _consultas.DocumentosEmUso.Add("12345678909");

        Result<RestauracaoDto> resultado = await RestaurarAsync(pessoa.Id);

        Assert.Equal([_emailEmUso, _cpfEmUso], resultado.Errors);
        Assert.True(pessoa.Excluida);
    }

    [Fact]
    [Trait("CA", "CA-325")]
    public async Task O_codigo_do_vendedor_retirado_nao_e_consultado()
    {
        Pessoa pessoa = Guardar(ComValoresUnicos());
        Assert.True(pessoa.RetirarVendedor(possuiOutrosClientesVinculados: false).IsSuccess);
        Excluir(pessoa);
        _consultas.CodigosVendedorEmUso.Add("V01");

        Result<RestauracaoDto> resultado = await RestaurarAsync(pessoa.Id);

        Assert.True(resultado.IsSuccess);
        Assert.DoesNotContain(_consultas.Verificacoes, v => v.StartsWith("CodigoVendedor", StringComparison.Ordinal));
        Assert.True(pessoa.Vendedor?.Retirado);
    }

    // Pessoa não encontrada e não excluída: recusadas antes das consultas, sem gravar.

    [Fact]
    [Trait("CA", "CA-307")]
    [Trait("CA", "CA-308")]
    public async Task A_pessoa_nao_encontrada_e_recusada_sem_gravar()
    {
        Result<RestauracaoDto> resultado = await RestaurarAsync(Guid.CreateVersion7());

        Assert.Equal([_naoEncontrada], resultado.Errors);
        Assert.Equal(0, _banco.Gravacoes);
    }

    [Fact]
    [Trait("CA", "CA-300")]
    public async Task A_pessoa_nao_excluida_e_recusada_sem_consultas_e_sem_gravar()
    {
        Pessoa pessoa = Guardar(ComValoresUnicos());

        Result<RestauracaoDto> resultado = await RestaurarAsync(pessoa.Id);

        Assert.Equal([_naoExcluida], resultado.Errors);
        Assert.Empty(_consultas.Verificacoes);
        Assert.Equal(0, _banco.Gravacoes);
    }

    // Vendedor responsável no momento da restauração (RN-27): avaliado só no Cliente exercido, com outra pessoa; protegido antes da consulta (D2).

    [Fact]
    [Trait("CA", "CA-362")]
    public async Task A_vendedora_que_nao_exerce_o_papel_tem_o_vinculo_desfeito_com_o_aviso()
    {
        Pessoa pessoa = GuardarExcluida(ClienteDaVendedoraB());

        Result<RestauracaoDto> resultado = await RestaurarAsync(pessoa.Id);

        Assert.Equal([_semVendedorResponsavel], resultado.Value.Avisos);
        Assert.Null(pessoa.Cliente?.VendedorResponsavelId);
        Assert.False(pessoa.Excluida);
    }

    [Fact]
    [Trait("CA", "CA-363")]
    [Trait("CA", "CA-366")]
    public async Task A_vendedora_que_exerce_o_papel_mantem_o_vinculo_sem_aviso_protegida_antes_da_consulta()
    {
        Pessoa pessoa = GuardarExcluida(ClienteDaVendedoraB());
        _consultas.VendedoresQueExercemOPapel.Add(_vendedoraB);

        Result<RestauracaoDto> resultado = await RestaurarAsync(pessoa.Id);

        Assert.Empty(resultado.Value.Avisos);
        Assert.Equal(_vendedoraB, pessoa.Cliente?.VendedorResponsavelId);
        Assert.Equal([_vendedoraB], _banco.Protegidos);
        Assert.Equal(
            [$"Email maria@empresa.com sem {pessoa.Id}", $"Proteção {_vendedoraB}", $"ExercePapel {_vendedoraB}"],
            _consultas.Verificacoes);
    }

    [Fact]
    [Trait("CA", "CA-364")]
    public async Task A_propria_vendedora_volta_com_o_vinculo_sem_protecao_e_sem_consulta_da_aptidao()
    {
        Pessoa pessoa = Guardar(Cadastro() with { Vendedor = new DadosVendedor() });
        Assert.True(pessoa.IncluirCliente(new DadosCliente { VendedorResponsavelId = pessoa.Id }).IsSuccess);
        Excluir(pessoa);

        Result<RestauracaoDto> resultado = await RestaurarAsync(pessoa.Id);

        Assert.Empty(resultado.Value.Avisos);
        Assert.Equal(pessoa.Id, pessoa.Cliente?.VendedorResponsavelId);
        Assert.Empty(_banco.Protegidos);
        Assert.DoesNotContain(_consultas.Verificacoes, v => v.StartsWith("ExercePapel", StringComparison.Ordinal));
    }

    [Fact]
    [Trait("CA", "CA-367")]
    public async Task O_cliente_retirado_nao_avalia_o_vendedor_guardado_e_nao_recebe_aviso()
    {
        Pessoa pessoa = Guardar(ClienteDaVendedoraB());
        Assert.True(pessoa.RetirarCliente().IsSuccess);
        Excluir(pessoa);

        Result<RestauracaoDto> resultado = await RestaurarAsync(pessoa.Id);

        Assert.Empty(resultado.Value.Avisos);
        Assert.Equal(_vendedoraB, pessoa.Cliente?.VendedorResponsavelId);
        Assert.True(pessoa.Cliente?.Retirado);
        Assert.Empty(_banco.Protegidos);
        Assert.DoesNotContain(_consultas.Verificacoes, v => v.StartsWith("ExercePapel", StringComparison.Ordinal));
    }

    // Operação única (RN-27): a pessoa e o vínculo desfeito vão numa gravação; a falha chega a quem chamou, sem sucesso.

    [Fact]
    [Trait("CA", "CA-371")]
    public async Task A_falha_da_gravacao_chega_a_quem_chamou()
    {
        Pessoa pessoa = GuardarExcluida(ClienteDaVendedoraB());
        InvalidOperationException falha = new("Falha da gravação.");
        _banco.FalhaNaGravacao = falha;

        InvalidOperationException lancada =
            await Assert.ThrowsAsync<InvalidOperationException>(() => RestaurarAsync(pessoa.Id));

        Assert.Same(falha, lancada);
        Assert.Equal(1, _banco.Gravacoes);
    }

    // Conflito na gravação (RNF-03): outra operação gravou depois da leitura; a restauração lê e verifica de novo, uma vez.

    [Fact]
    [Trait("CA", "CA-E06-19")]
    public async Task No_conflito_com_a_vendedora_excluida_depois_da_protecao_o_vinculo_e_desfeito_com_o_aviso()
    {
        Pessoa pessoa = GuardarExcluida(ClienteDaVendedoraB());
        _consultas.VendedoresQueExercemOPapel.Add(_vendedoraB);
        _banco.ConflitosNaGravacao.Enqueue(_vendedoraB);
        _banco.AoConflitar = () =>
        {
            Excluir(pessoa);
            _consultas.VendedoresQueExercemOPapel.Remove(_vendedoraB);
        };

        Result<RestauracaoDto> resultado = await RestaurarAsync(pessoa.Id);

        Assert.Equal([_semVendedorResponsavel], resultado.Value.Avisos);
        Assert.Null(pessoa.Cliente?.VendedorResponsavelId);
        Assert.Equal([_vendedoraB, _vendedoraB], _banco.Protegidos);
        Assert.Equal(2, _banco.Gravacoes);
    }

    [Fact]
    public async Task No_conflito_com_a_pessoa_restaurada_por_outro_usuario_a_recusa_e_a_de_nao_excluida()
    {
        Pessoa pessoa = GuardarExcluida(Cadastro());
        _banco.ConflitosNaGravacao.Enqueue(pessoa.Id);

        Result<RestauracaoDto> resultado = await RestaurarAsync(pessoa.Id);

        Assert.Equal([_naoExcluida], resultado.Errors);
        Assert.Equal(2, _banco.Leituras);
        Assert.Equal(1, _banco.Gravacoes);
    }

    [Fact]
    public async Task No_valor_unico_gravado_por_outra_operacao_a_nova_tentativa_recusa_com_o_valor_em_uso()
    {
        Pessoa pessoa = GuardarExcluida(ComValoresUnicos());
        _banco.ValorGravadoPorOutraOperacao = ValorUnico.Email;
        _banco.AoConflitar = () =>
        {
            Excluir(pessoa);
            _consultas.EmailsEmUso.Add("ana@empresa.com");
        };

        Result<RestauracaoDto> resultado = await RestaurarAsync(pessoa.Id);

        Assert.Equal([_emailEmUso], resultado.Errors);
        Assert.True(pessoa.Excluida);
        Assert.Equal(1, _banco.Gravacoes);
    }

    [Fact]
    public async Task O_segundo_conflito_vira_o_conflito_de_edicao()
    {
        Pessoa pessoa = GuardarExcluida(Cadastro());
        _banco.ConflitosNaGravacao.Enqueue(pessoa.Id);
        _banco.ConflitosNaGravacao.Enqueue(pessoa.Id);
        _banco.AoConflitar = () => Excluir(pessoa);

        Result<RestauracaoDto> resultado = await RestaurarAsync(pessoa.Id);

        Assert.Equal([_conflito], resultado.Errors);
        Assert.Equal(2, _banco.Gravacoes);
    }

    private Error EmUso(ValorUnico valor)
    {
        switch (valor)
        {
            case ValorUnico.Email:
                _consultas.EmailsEmUso.Add("ana@empresa.com");
                return _emailEmUso;
            case ValorUnico.Documento:
                _consultas.DocumentosEmUso.Add("12345678909");
                return _cpfEmUso;
            default:
                _consultas.CodigosVendedorEmUso.Add("V01");
                return _codigoEmUso;
        }
    }

    // O banco real descarta a restauração pendente e relê a pessoa gravada, ainda excluída; em memória, a mesma instância volta a esse estado.
    private static void Excluir(Pessoa pessoa) =>
        Assert.True(pessoa.Excluir(possuiClientesVinculados: false).IsSuccess);

    private Task<Result<RestauracaoDto>> RestaurarAsync(Guid id) =>
        new RestaurarPessoaHandler(_banco, _banco, _consultas).ExecutarAsync(new RestaurarPessoaCommand(id), Cancelamento);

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

    private static DadosCadastroPessoa ComValoresUnicos() => Cadastro() with
    {
        Email = "ana@empresa.com",
        Documento = "123.456.789-09",
        Vendedor = new DadosVendedor { Codigo = "V01" },
    };

    private static DadosCadastroPessoa ClienteDaVendedoraB() => Cadastro() with
    {
        Cliente = new DadosCliente { VendedorResponsavelId = _vendedoraB, VendedorResponsavelApto = true },
    };
}
