using ERP.Pessoas.Application.Abstractions;
using ERP.Pessoas.Application.Alteracao;
using ERP.Pessoas.Application.Tests.Dubles;
using ERP.Pessoas.Domain;
using ERP.SharedKernel;

namespace ERP.Pessoas.Application.Tests;

/// <summary>Alteração com dublês, sem banco: versão, pessoa não encontrada, plano dos papéis, unicidade sem a própria pessoa, vendedor responsável e recusas reunidas (passo 4b da atividade 6.5).</summary>
/// <remarks>Os vendedores B e C são só a resposta das consultas; as regras do banco são provadas no LocalDB.</remarks>
public class AlterarPessoaHandlerTests
{
    // 23h30 de 29/12/2026 em Brasília, como nos testes do cadastro.
    private static readonly DateTimeOffset _agora = new(2026, 12, 30, 2, 30, 0, TimeSpan.Zero);

    private static readonly DateOnly _hojeEmBrasilia = new(2026, 12, 29);

    private static readonly Guid _vendedorB = Guid.CreateVersion7();

    private static readonly Guid _vendedorC = Guid.CreateVersion7();

    private static readonly Error _nomeCurto =
        new("Pessoa.Nome.TamanhoMinimo", "O nome ou razão social tem no mínimo 3 caracteres.", field: "Nome");

    private static readonly Error _emailEmUso =
        new("Pessoa.Email.JaCadastrado", "O e-mail já pertence a outra pessoa.", field: "Email");

    private static readonly Error _cpfEmUso =
        new("Pessoa.Documento.JaCadastrado", "O CPF já pertence a outra pessoa.", field: "Documento");

    private static readonly Error _codigoEmUso = new(
        "Vendedor.Codigo.JaCadastrado", "O código de vendedor já pertence a outro vendedor.", field: "Vendedor.Codigo");

    private static readonly Error _vendedorInapto = new(
        "Cliente.VendedorResponsavel.Inapto",
        "O vendedor responsável deve ser uma pessoa ativa da mesma empresa, com o papel Vendedor ativo.",
        field: "Cliente.VendedorResponsavelId");

    private static readonly Error _clientesVinculados = new(
        "Vendedor.ClientesVinculados",
        "O vendedor possui clientes vinculados; substitua ou remova o vendedor responsável desses clientes antes.",
        field: "Vendedor");

    private static readonly Error _naoEncontrada =
        new("Pessoa.NaoEncontrada", "A pessoa não foi encontrada.", ErrorType.NotFound);

    private static readonly Error _conflito = new(
        "Pessoa.ConflitoDeEdicao",
        "A pessoa foi alterada por outro usuário e precisa ser aberta de novo.",
        ErrorType.Conflict);

    private static CancellationToken Cancelamento => TestContext.Current.CancellationToken;

    private readonly ConsultasEmMemoria _consultas = new();

    private readonly BancoEmMemoria _banco;

    public AlterarPessoaHandlerTests() => _banco = new BancoEmMemoria(_consultas);

    // Unicidade na alteração (RN-07, RN-14, RN-18 e RN-29): a consulta ignora a própria pessoa, e a recusa vem do domínio.

    [Fact]
    [Trait("CA", "CA-64")]
    [Trait("CA", "CA-69")]
    [Trait("CA", "CA-129")]
    [Trait("CA", "CA-133")]
    public async Task Os_valores_unicos_mantidos_sao_consultados_sem_a_propria_pessoa()
    {
        Pessoa pessoa = Guardar(Cadastro() with
        {
            Email = "ana@empresa.com",
            Documento = "12345678909",
            Vendedor = new DadosVendedor { Codigo = "V01" },
        });

        Result<PessoaDto> resultado = await AlterarAsync(pessoa.Id, Alteracao(Comuns() with
        {
            Email = "ANA@empresa.com",
            Documento = "12345678909",
        }) with { Vendedor = new DadosVendedor { Codigo = "V01" } });

        Assert.True(resultado.IsSuccess);
        Assert.Equal("ANA@empresa.com", pessoa.Email);
        Assert.Equal(
            [
                $"Email ANA@empresa.com sem {pessoa.Id}",
                $"Documento 12345678909 sem {pessoa.Id}",
                $"CodigoVendedor V01 sem {pessoa.Id}",
            ],
            _consultas.Verificacoes);
    }

    [Theory]
    [Trait("CA", "CA-252")]
    [Trait("CA", "CA-253")]
    [Trait("CA", "CA-254")]
    [InlineData(ValorUnico.Email)]
    [InlineData(ValorUnico.Documento)]
    [InlineData(ValorUnico.CodigoVendedor)]
    public async Task O_valor_unico_de_outra_pessoa_e_recusado_e_nada_e_gravado(ValorUnico valor)
    {
        Pessoa pessoa = Guardar(Cadastro() with { Vendedor = new DadosVendedor() });
        Error esperado = valor switch
        {
            ValorUnico.Email => _emailEmUso,
            ValorUnico.Documento => _cpfEmUso,
            _ => _codigoEmUso,
        };
        _ = valor switch
        {
            ValorUnico.Email => _consultas.EmailsEmUso.Add("ana@empresa.com"),
            ValorUnico.Documento => _consultas.DocumentosEmUso.Add("12345678909"),
            _ => _consultas.CodigosVendedorEmUso.Add("V01"),
        };

        // O CPF chega com a máscara e é consultado só com os dígitos (CA-253).
        Result<PessoaDto> resultado = await AlterarAsync(pessoa.Id, Alteracao(Comuns() with
        {
            Email = "ana@empresa.com",
            Documento = "123.456.789-09",
        }) with { Vendedor = new DadosVendedor { Codigo = "V01" } });

        Assert.Equal([esperado], resultado.Errors);
        Assert.Equal(0, _banco.Gravacoes);
    }

    [Fact]
    [Trait("CA", "CA-319")]
    public async Task A_reinclusao_do_vendedor_com_o_codigo_guardado_livre_e_aceita()
    {
        Pessoa pessoa = VendedorRetiradoComV01();

        Result<PessoaDto> resultado =
            await AlterarAsync(pessoa.Id, Alteracao() with { Vendedor = new DadosVendedor { Codigo = "V01" } });

        Assert.True(resultado.IsSuccess);
        Assert.False(pessoa.Vendedor?.Retirado);
        Assert.Equal("V01", pessoa.Vendedor?.Codigo);
    }

    [Fact]
    [Trait("CA", "CA-320")]
    [Trait("CA", "CA-323")]
    public async Task A_reinclusao_do_vendedor_com_o_codigo_guardado_em_uso_e_recusada()
    {
        Pessoa pessoa = VendedorRetiradoComV01();
        _consultas.CodigosVendedorEmUso.Add("V01");

        Result<PessoaDto> resultado =
            await AlterarAsync(pessoa.Id, Alteracao() with { Vendedor = new DadosVendedor { Codigo = "V01" } });

        Assert.Equal([_codigoEmUso], resultado.Errors);
        Assert.True(pessoa.Vendedor?.Retirado);
        Assert.Equal("V01", pessoa.Vendedor?.Codigo);
        Assert.Equal(0, _banco.Gravacoes);
    }

    [Theory]
    [Trait("CA", "CA-321")]
    [Trait("CA", "CA-322")]
    [InlineData("V02")]
    [InlineData(null)]
    public async Task A_reinclusao_do_vendedor_com_outro_codigo_ou_sem_codigo_e_aceita(string? codigo)
    {
        Pessoa pessoa = VendedorRetiradoComV01();
        _consultas.CodigosVendedorEmUso.Add("V01");

        Result<PessoaDto> resultado =
            await AlterarAsync(pessoa.Id, Alteracao() with { Vendedor = new DadosVendedor { Codigo = codigo } });

        Assert.True(resultado.IsSuccess);
        Assert.False(pessoa.Vendedor?.Retirado);
        Assert.Equal(codigo, pessoa.Vendedor?.Codigo);
        Assert.Equal(
            codigo is not null,
            _consultas.Verificacoes.Exists(v => v.StartsWith("CodigoVendedor", StringComparison.Ordinal)));
    }

    // Vendedor responsável (RN-16 e RN-29): o handler consulta o vendedor indicado, e o domínio decide o "manter" e a autoindicação.

    [Fact]
    [Trait("CA", "CA-338")]
    [Trait("CA", "CA-339")]
    public async Task A_indicacao_de_vendedor_inapto_e_recusada()
    {
        Pessoa pessoa = Guardar(Cadastro() with { Cliente = new DadosCliente() });

        Result<PessoaDto> resultado = await AlterarAsync(
            pessoa.Id, Alteracao() with { Cliente = new DadosCliente { VendedorResponsavelId = _vendedorB } });

        Assert.Equal([_vendedorInapto], resultado.Errors);
        Assert.Null(pessoa.Cliente?.VendedorResponsavelId);
        Assert.Contains($"Vendedor {_vendedorB}", _consultas.Verificacoes);
        Assert.Equal(0, _banco.Gravacoes);
    }

    [Fact]
    [Trait("CA", "CA-343")]
    public async Task A_substituicao_por_vendedor_inapto_e_recusada()
    {
        Pessoa pessoa = Guardar(Cadastro() with { Cliente = ClienteDe(_vendedorC) });

        Result<PessoaDto> resultado = await AlterarAsync(
            pessoa.Id, Alteracao() with { Cliente = new DadosCliente { VendedorResponsavelId = _vendedorB } });

        Assert.Equal([_vendedorInapto], resultado.Errors);
        Assert.Equal(_vendedorC, pessoa.Cliente?.VendedorResponsavelId);
        Assert.Equal(0, _banco.Gravacoes);
    }

    [Fact]
    [Trait("CA", "CA-340")]
    [Trait("CA", "CA-348")]
    [Trait("CA", "CA-349")]
    public async Task A_reinclusao_do_cliente_com_o_vendedor_guardado_inapto_e_recusada()
    {
        Pessoa pessoa = ClienteRetiradoComB();

        Result<PessoaDto> resultado = await AlterarAsync(
            pessoa.Id, Alteracao() with { Cliente = new DadosCliente { VendedorResponsavelId = _vendedorB } });

        Assert.Equal([_vendedorInapto], resultado.Errors);
        Assert.True(pessoa.Cliente?.Retirado);
        Assert.Equal(_vendedorB, pessoa.Cliente?.VendedorResponsavelId);
        Assert.Contains($"Vendedor {_vendedorB}", _consultas.Verificacoes);
        Assert.Equal(0, _banco.Gravacoes);
    }

    [Theory]
    [Trait("CA", "CA-341")]
    [Trait("CA", "CA-342")]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_reinclusao_do_cliente_com_outro_vendedor_apto_ou_sem_vendedor_e_aceita(bool comOVendedorC)
    {
        Pessoa pessoa = ClienteRetiradoComB();
        _consultas.VendedoresAptos.Add(_vendedorC);
        Guid? vendedor = comOVendedorC ? _vendedorC : null;

        Result<PessoaDto> resultado = await AlterarAsync(
            pessoa.Id, Alteracao() with { Cliente = new DadosCliente { VendedorResponsavelId = vendedor } });

        Assert.True(resultado.IsSuccess);
        Assert.False(pessoa.Cliente?.Retirado);
        Assert.Equal(vendedor, pessoa.Cliente?.VendedorResponsavelId);
    }

    [Fact]
    [Trait("CA", "CA-344")]
    [Trait("CA", "CA-345")]
    public async Task Manter_o_vendedor_responsavel_inapto_e_aceito()
    {
        Pessoa pessoa = Guardar(Cadastro() with { Cliente = ClienteDe(_vendedorB) });

        Result<PessoaDto> resultado = await AlterarAsync(
            pessoa.Id,
            Alteracao() with { Cliente = new DadosCliente { LimiteCredito = 1500m, VendedorResponsavelId = _vendedorB } });

        Assert.True(resultado.IsSuccess);
        Assert.Equal(1500m, pessoa.Cliente?.LimiteCredito);
        Assert.Equal(_vendedorB, pessoa.Cliente?.VendedorResponsavelId);
    }

    [Theory]
    [Trait("CA", "CA-346")]
    [Trait("CA", "CA-347")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_alteracao_da_propria_pessoa_vendedora_e_aceita_sem_consultar_os_clientes(bool bloquearAPessoa)
    {
        Pessoa pessoa = Guardar(Cadastro() with { Vendedor = new DadosVendedor() });
        _consultas.VendedoresComOutrosClientes.Add(pessoa.Id);

        Result<PessoaDto> resultado = await AlterarAsync(
            pessoa.Id,
            Alteracao(Comuns() with { Situacao = bloquearAPessoa ? SituacaoPessoa.Bloqueada : SituacaoPessoa.Ativa })
                with { Vendedor = new DadosVendedor { Ativo = bloquearAPessoa ? null : false } });

        Assert.True(resultado.IsSuccess);
        Assert.Equal(bloquearAPessoa ? SituacaoPessoa.Bloqueada : SituacaoPessoa.Ativa, pessoa.Situacao);
        Assert.Equal(bloquearAPessoa, pessoa.Vendedor?.Ativo);
        Assert.False(pessoa.Vendedor?.Retirado);
        Assert.DoesNotContain($"ClientesVinculados {pessoa.Id}", _consultas.Verificacoes);
    }

    [Fact]
    [Trait("CA", "CA-350")]
    [Trait("CA", "CA-351")]
    public async Task A_retirada_do_vendedor_com_outros_clientes_vinculados_e_recusada()
    {
        Pessoa pessoa = Guardar(Cadastro() with { Vendedor = new DadosVendedor() });
        _consultas.VendedoresComOutrosClientes.Add(pessoa.Id);

        Result<PessoaDto> resultado = await AlterarAsync(pessoa.Id, Alteracao());

        Assert.Equal([_clientesVinculados], resultado.Errors);
        Assert.False(pessoa.Vendedor?.Retirado);
        Assert.Contains($"ClientesVinculados {pessoa.Id}", _consultas.Verificacoes);
        Assert.Equal(0, _banco.Gravacoes);
    }

    [Fact]
    [Trait("CA", "CA-352")]
    [Trait("CA", "CA-360")]
    public async Task A_retirada_do_vendedor_sem_outros_clientes_vinculados_e_aceita()
    {
        Pessoa pessoa = Guardar(Cadastro() with { Vendedor = new DadosVendedor() });

        Result<PessoaDto> resultado = await AlterarAsync(pessoa.Id, Alteracao());

        Assert.True(resultado.IsSuccess);
        Assert.True(pessoa.Vendedor?.Retirado);
        Assert.Contains($"ClientesVinculados {pessoa.Id}", _consultas.Verificacoes);
        Assert.Equal(1, _banco.Gravacoes);
    }

    // Ordem e tudo ou nada (RN-16 e RN-24): o Cliente é aplicado antes do Vendedor, e uma recusa basta para nada ser gravado.

    [Theory]
    [Trait("CA", "CA-356")]
    [Trait("CA", "CA-358")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_retirada_do_vendedor_com_o_proprio_vinculo_desfeito_na_mesma_operacao_e_aceita(
        bool trocarPeloVendedorC)
    {
        Pessoa pessoa = ClienteEVendedorDeSiMesma();
        _consultas.VendedoresAptos.Add(_vendedorC);
        Guid? vendedor = trocarPeloVendedorC ? _vendedorC : null;

        Result<PessoaDto> resultado = await AlterarAsync(
            pessoa.Id, Alteracao() with { Cliente = new DadosCliente { VendedorResponsavelId = vendedor } });

        Assert.True(resultado.IsSuccess);
        Assert.True(pessoa.Vendedor?.Retirado);
        Assert.False(pessoa.Cliente?.Retirado);
        Assert.Equal(vendedor, pessoa.Cliente?.VendedorResponsavelId);
        Assert.Equal(1, _banco.Gravacoes);
    }

    [Fact]
    [Trait("CA", "CA-359")]
    public async Task A_retirada_do_vendedor_com_a_troca_por_vendedor_inapto_e_recusada_inteira()
    {
        Pessoa pessoa = ClienteEVendedorDeSiMesma();

        Result<PessoaDto> resultado = await AlterarAsync(
            pessoa.Id, Alteracao() with { Cliente = new DadosCliente { VendedorResponsavelId = _vendedorC } });

        Assert.Equal([_vendedorInapto, _clientesVinculados], resultado.Errors);
        Assert.False(pessoa.Vendedor?.Retirado);
        Assert.Equal(pessoa.Id, pessoa.Cliente?.VendedorResponsavelId);
        Assert.Equal(0, _banco.Gravacoes);
    }

    // Autoindicação pelo resultado da alteração (RN-16 e RN-24; D5 e D6 da atividade 6.11): vale o Vendedor como fica depois
    // da operação. Na recusa, o "nada gravado" é a ausência de gravação: o dublê não desfaz as mudanças já feitas na instância.

    [Theory]
    [Trait("CA", "CA-514")]
    [Trait("CA", "CA-515")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_autoindicacao_com_o_vendedor_incluido_ou_ativado_na_mesma_alteracao_e_aceita(bool vendedorGuardadoInativo)
    {
        Pessoa pessoa = Guardar(Cadastro() with
        {
            Cliente = new DadosCliente(),
            Vendedor = vendedorGuardadoInativo ? new DadosVendedor { Ativo = false } : null,
        });

        Result<PessoaDto> resultado = await AlterarAsync(pessoa.Id, Alteracao() with
        {
            Cliente = new DadosCliente { VendedorResponsavelId = pessoa.Id },
            Vendedor = new DadosVendedor { Ativo = true },
        });

        Assert.True(resultado.IsSuccess, string.Join("; ", resultado.Errors.Select(e => e.Code)));
        Assert.True(pessoa.Vendedor is { Retirado: false, Ativo: true });
        Assert.Equal(pessoa.Id, pessoa.Cliente?.VendedorResponsavelId);
        Assert.Equal(1, _banco.Gravacoes);
    }

    [Theory]
    [Trait("CA", "CA-516")]
    [Trait("CA", "CA-517")]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_autoindicacao_com_o_vendedor_inativado_ou_incluido_inativo_na_mesma_alteracao_e_recusada_inteira(
        bool vendedorGuardadoAtivo)
    {
        Pessoa pessoa = Guardar(Cadastro() with
        {
            Cliente = new DadosCliente(),
            Vendedor = vendedorGuardadoAtivo ? new DadosVendedor() : null,
        });

        Result<PessoaDto> resultado = await AlterarAsync(pessoa.Id, Alteracao() with
        {
            Cliente = new DadosCliente { VendedorResponsavelId = pessoa.Id },
            Vendedor = new DadosVendedor { Ativo = false },
        });

        Assert.Equal([_vendedorInapto], resultado.Errors);
        Assert.Equal(0, _banco.Gravacoes);
    }

    // Regra entre pessoas sob operações simultâneas (RNF-03; D23 e D24): o vínculo novo protege a pessoa vendedora antes da consulta.
    // A recusa pela aptidão na nova tentativa é provada no LocalDB, porque o dublê relê a mesma instância, já vinculada.

    [Fact]
    [Trait("CA", "CA-451")]
    public async Task O_vendedor_novo_e_protegido_antes_da_consulta_da_aptidao()
    {
        Pessoa pessoa = Guardar(Cadastro() with { Cliente = new DadosCliente() });
        _consultas.VendedoresAptos.Add(_vendedorB);

        Result<PessoaDto> resultado = await AlterarAsync(
            pessoa.Id, Alteracao() with { Cliente = new DadosCliente { VendedorResponsavelId = _vendedorB } });

        Assert.True(resultado.IsSuccess);
        Assert.Equal([_vendedorB], _banco.Protegidos);
        Assert.True(
            _consultas.Verificacoes.IndexOf($"Proteção {_vendedorB}") < _consultas.Verificacoes.IndexOf($"Vendedor {_vendedorB}"));
    }

    [Fact]
    [Trait("CA", "CA-451")]
    public async Task O_vendedor_mantido_nao_e_protegido()
    {
        Pessoa pessoa = Guardar(Cadastro() with { Cliente = ClienteDe(_vendedorB) });

        Result<PessoaDto> resultado = await AlterarAsync(
            pessoa.Id, Alteracao() with { Cliente = new DadosCliente { VendedorResponsavelId = _vendedorB } });

        Assert.True(resultado.IsSuccess);
        Assert.Empty(_banco.Protegidos);
    }

    [Fact]
    [Trait("CA", "CA-451")]
    public async Task A_autoindicacao_nao_protege_a_propria_pessoa()
    {
        Pessoa pessoa = Guardar(Cadastro() with { Cliente = new DadosCliente(), Vendedor = new DadosVendedor() });

        await AlterarAsync(
            pessoa.Id,
            Alteracao() with
            {
                Cliente = new DadosCliente { VendedorResponsavelId = pessoa.Id },
                Vendedor = new DadosVendedor(),
            });

        Assert.Empty(_banco.Protegidos);
    }

    [Fact]
    [Trait("CA", "CA-451")]
    public async Task A_troca_de_vendedor_protege_so_o_novo()
    {
        Pessoa pessoa = Guardar(Cadastro() with { Cliente = ClienteDe(_vendedorC) });
        _consultas.VendedoresAptos.Add(_vendedorB);

        Result<PessoaDto> resultado = await AlterarAsync(
            pessoa.Id, Alteracao() with { Cliente = new DadosCliente { VendedorResponsavelId = _vendedorB } });

        Assert.True(resultado.IsSuccess);
        Assert.Equal([_vendedorB], _banco.Protegidos);
    }

    [Fact]
    [Trait("CA", "CA-451")]
    public async Task A_reinclusao_do_cliente_com_o_vendedor_guardado_protege_o_vendedor()
    {
        Pessoa pessoa = ClienteRetiradoComB();
        _consultas.VendedoresAptos.Add(_vendedorB);

        Result<PessoaDto> resultado = await AlterarAsync(
            pessoa.Id, Alteracao() with { Cliente = new DadosCliente { VendedorResponsavelId = _vendedorB } });

        Assert.True(resultado.IsSuccess);
        Assert.Equal([_vendedorB], _banco.Protegidos);
    }

    [Fact]
    [Trait("CA", "CA-451")]
    public async Task O_conflito_no_vendedor_ainda_apto_grava_na_nova_tentativa()
    {
        Pessoa pessoa = Guardar(Cadastro() with { Cliente = new DadosCliente() });
        _consultas.VendedoresAptos.Add(_vendedorB);
        _banco.ConflitosNaGravacao.Enqueue(_vendedorB);

        Result<PessoaDto> resultado = await AlterarAsync(
            pessoa.Id, Alteracao() with { Cliente = new DadosCliente { VendedorResponsavelId = _vendedorB } });

        Assert.True(resultado.IsSuccess);
        Assert.Equal(_vendedorB, pessoa.Cliente?.VendedorResponsavelId);
        Assert.Equal(2, _banco.Leituras);
        Assert.Equal(2, _banco.Gravacoes);
    }

    [Fact]
    [Trait("CA", "CA-451")]
    public async Task O_segundo_conflito_no_vendedor_vira_o_conflito_de_edicao()
    {
        Pessoa pessoa = Guardar(Cadastro() with { Cliente = new DadosCliente() });
        _consultas.VendedoresAptos.Add(_vendedorB);
        _banco.ConflitosNaGravacao.Enqueue(_vendedorB);
        _banco.ConflitosNaGravacao.Enqueue(_vendedorB);

        Result<PessoaDto> resultado = await AlterarAsync(
            pessoa.Id, Alteracao() with { Cliente = new DadosCliente { VendedorResponsavelId = _vendedorB } });

        Assert.Equal([_conflito], resultado.Errors);
        Assert.Equal(2, _banco.Gravacoes);
    }

    // Pessoa não encontrada (RF-10 e TESTE-02): a de outra empresa, a excluída de outra empresa e a inexistente chegam iguais do repositório.

    [Fact]
    [Trait("CA", "CA-255")]
    [Trait("CA", "CA-256")]
    [Trait("CA", "CA-435")]
    public async Task A_pessoa_nao_encontrada_e_recusada_sem_gravacao()
    {
        Result<PessoaDto> resultado = await AlterarAsync(Guid.CreateVersion7(), Alteracao());

        Assert.Equal([_naoEncontrada], resultado.Errors);
        Assert.Empty(_consultas.Verificacoes);
        Assert.Equal(0, _banco.Gravacoes);
    }

    // Comportamento do caso de uso.

    [Fact]
    public async Task A_alteracao_aceita_grava_uma_vez_e_devolve_a_leitura_feita_depois_da_gravacao()
    {
        Pessoa pessoa = Guardar(Cadastro());

        Result<PessoaDto> resultado = await AlterarAsync(pessoa.Id, Alteracao(Comuns() with { Nome = "Maria Souza" }));

        Assert.True(resultado.IsSuccess);
        Assert.Equal("Maria Souza", pessoa.Nome);
        Assert.Equal(1, _banco.Gravacoes);
        Assert.Equal([pessoa.Id], _consultas.IdsProcurados);
        Assert.Same(Assert.Single(_consultas.Pessoas), resultado.Value);
    }

    [Fact]
    public async Task Cada_papel_e_incluido_alterado_ou_retirado_conforme_o_enviado()
    {
        Pessoa pessoa = Guardar(Cadastro() with
        {
            Fornecedor = new DadosFornecedor { PrazoEntregaDias = 5 },
            Colaborador = new DadosColaborador(),
        });
        Guid fornecedorId = pessoa.Fornecedor!.Id;

        Result<PessoaDto> resultado = await AlterarAsync(pessoa.Id, Alteracao() with
        {
            Fornecedor = new DadosFornecedor { PrazoEntregaDias = 10 },
            Transportadora = new DadosTransportadora { ContatoResponsavel = "João" },
        });

        Assert.True(resultado.IsSuccess);
        Assert.Equal(fornecedorId, pessoa.Fornecedor.Id);
        Assert.Equal(10, pessoa.Fornecedor.PrazoEntregaDias);
        Assert.False(pessoa.Transportadora?.Retirado);
        Assert.Equal("João", pessoa.Transportadora?.ContatoResponsavel);
        Assert.True(pessoa.Colaborador?.Retirado);
    }

    [Fact]
    public async Task As_recusas_vem_juntas_na_ordem_dos_campos_com_o_caminho_do_papel()
    {
        Pessoa pessoa = Guardar(Cadastro() with { Cliente = new DadosCliente(), Vendedor = new DadosVendedor() });
        _consultas.CodigosVendedorEmUso.Add("V01");

        Result<PessoaDto> resultado = await AlterarAsync(pessoa.Id, Alteracao(Comuns() with { Nome = "Al" }) with
        {
            Cliente = new DadosCliente { LimiteCredito = -0.01m },
            Vendedor = new DadosVendedor { Codigo = "V01" },
        });

        Assert.Equal(
            [
                _nomeCurto,
                new Error(
                    "Cliente.LimiteCredito.ForaDoIntervalo",
                    "O limite de crédito deve estar entre 0,00 e 9.999.999.999.999,99.",
                    field: "Cliente.LimiteCredito"),
                _codigoEmUso,
            ],
            resultado.Errors);
        Assert.Equal("Maria Silva", pessoa.Nome);
        Assert.Equal(0, _banco.Gravacoes);
    }

    [Theory]
    [InlineData("")]
    [InlineData("não é Base64")]
    public async Task A_versao_mal_formada_e_recusada_antes_da_leitura(string versao)
    {
        Pessoa pessoa = Guardar(Cadastro());

        Result<PessoaDto> resultado = await AlterarAsync(pessoa.Id, Alteracao(), versao);

        Assert.Equal(
            [new Error("Pessoa.Versao.Invalida", "A versão da pessoa não é válida.", field: "Versao")],
            resultado.Errors);
        Assert.Equal(0, _banco.Leituras);
        Assert.Equal(0, _banco.Gravacoes);
    }

    [Fact]
    public async Task A_versao_que_nao_confere_e_recusada_com_o_conflito()
    {
        Pessoa pessoa = Guardar(Cadastro());
        _banco.ComVersaoDiferente.Add(pessoa.Id);

        Result<PessoaDto> resultado = await AlterarAsync(pessoa.Id, Alteracao(Comuns() with { Nome = "Maria Souza" }));

        Assert.Equal([_conflito], resultado.Errors);
        Assert.Equal("Maria Silva", pessoa.Nome);
        Assert.Empty(_consultas.Verificacoes);
        Assert.Equal(0, _banco.Gravacoes);
    }

    [Fact]
    public async Task O_conflito_na_gravacao_vira_a_mesma_recusa()
    {
        Pessoa pessoa = Guardar(Cadastro());
        _banco.ConflitosNaGravacao.Enqueue(pessoa.Id);

        Result<PessoaDto> resultado = await AlterarAsync(pessoa.Id, Alteracao(Comuns() with { Nome = "Maria Souza" }));

        Assert.Equal([_conflito], resultado.Errors);
        Assert.Equal(1, _banco.Gravacoes);
        Assert.Empty(_consultas.IdsProcurados);
    }

    [Fact]
    public async Task A_pessoa_excluida_recebe_so_a_recusa_do_dominio()
    {
        Pessoa pessoa = Guardar(Cadastro() with { Vendedor = new DadosVendedor() });
        Assert.True(pessoa.Excluir(possuiClientesVinculados: false).IsSuccess);

        Result<PessoaDto> resultado =
            await AlterarAsync(pessoa.Id, Alteracao() with { Cliente = new DadosCliente() });

        Assert.Equal(
            [new Error("Pessoa.Excluida", "A pessoa está excluída e precisa ser restaurada antes.")],
            resultado.Errors);
        Assert.Empty(_consultas.Verificacoes);
        Assert.Equal(0, _banco.Gravacoes);
    }

    // Operações simultâneas (RNF-03 e D10): o índice único recusa a gravação, e a alteração é aplicada de novo sobre a pessoa relida.

    [Theory]
    [InlineData(ValorUnico.Email)]
    [InlineData(ValorUnico.Documento)]
    [InlineData(ValorUnico.CodigoVendedor)]
    public async Task O_valor_gravado_por_outra_operacao_vira_a_recusa_de_unicidade_do_campo(ValorUnico valor)
    {
        Pessoa pessoa = Guardar(Cadastro() with { Vendedor = new DadosVendedor() });
        _banco.ValorGravadoPorOutraOperacao = valor;

        Result<PessoaDto> resultado = await AlterarAsync(
            pessoa.Id,
            Alteracao(Comuns() with { Documento = "12345678909" }) with { Vendedor = new DadosVendedor { Codigo = "V01" } });

        Error esperado = valor switch
        {
            ValorUnico.Email => _emailEmUso,
            ValorUnico.Documento => _cpfEmUso,
            _ => _codigoEmUso,
        };
        Assert.Equal([esperado], resultado.Errors);
        Assert.Equal(2, _banco.Leituras);
        Assert.Equal(1, _banco.Gravacoes);
        Assert.Empty(_consultas.IdsProcurados);
    }

    // Endereços e contatos (RN-22, RN-23 e D5 da atividade 6.1): com o id, alterado; sem o id, incluído; o guardado que não veio, removido.

    [Fact]
    public async Task A_comparacao_altera_inclui_e_remove_os_enderecos_e_os_contatos()
    {
        // CA-E06-07, parte da Application: o resultado sobre a pessoa; a resposta da Api fica no passo 5.
        Pessoa pessoa = Guardar(Cadastro() with
        {
            Cliente = new DadosCliente(),
            Fornecedor = new DadosFornecedor(),
            Enderecos = [DadosDoEndereco("Sede", principal: true), DadosDoEndereco("Filial")],
            Contatos = [new DadosContato { Nome = "Financeiro" }],
        });
        Guid primeiroId = pessoa.Enderecos[0].Id;
        Guid segundoId = pessoa.Enderecos[1].Id;

        Result<PessoaDto> primeira = await AlterarAsync(pessoa.Id, Alteracao() with
        {
            Cliente = new DadosCliente(),
            Enderecos = [new(primeiroId, DadosDoEndereco("Sede Nova", principal: true)), new(null, DadosDoEndereco("Depósito"))],
        });

        Assert.True(primeira.IsSuccess);
        Assert.Collection(
            pessoa.Enderecos,
            endereco =>
            {
                Assert.Equal(primeiroId, endereco.Id);
                Assert.Equal("Sede Nova", endereco.NomeLocal);
                Assert.True(endereco.Principal);
            },
            endereco =>
            {
                Assert.NotEqual(segundoId, endereco.Id);
                Assert.Equal("Depósito", endereco.NomeLocal);
                Assert.False(endereco.Principal);
            });
        Assert.Empty(pessoa.Contatos);
        Assert.True(pessoa.Fornecedor?.Retirado);

        Guid novoId = pessoa.Enderecos[1].Id;
        Result<PessoaDto> segunda = await AlterarAsync(pessoa.Id, Alteracao() with
        {
            Cliente = new DadosCliente(),
            Fornecedor = new DadosFornecedor { PrazoEntregaDias = 7 },
            Enderecos = [new(primeiroId, DadosDoEndereco("Sede Nova", principal: true)), new(novoId, DadosDoEndereco("Depósito"))],
        });

        Assert.True(segunda.IsSuccess);
        Assert.False(pessoa.Fornecedor?.Retirado);
        Assert.Equal(7, pessoa.Fornecedor?.PrazoEntregaDias);
        Assert.Equal([primeiroId, novoId], pessoa.Enderecos.Select(endereco => endereco.Id));
        Assert.Equal(2, _banco.Gravacoes);
    }

    [Fact]
    public async Task O_novo_principal_depois_do_antigo_na_lista_troca_o_principal()
    {
        Pessoa pessoa = Guardar(Cadastro() with { Enderecos = [DadosDoEndereco("A", principal: true), DadosDoEndereco("B")] });
        (Guid a, Guid b) = (pessoa.Enderecos[0].Id, pessoa.Enderecos[1].Id);

        Result<PessoaDto> resultado = await AlterarAsync(pessoa.Id, Alteracao() with
        {
            Enderecos = [new(a, DadosDoEndereco("A")), new(b, DadosDoEndereco("B", principal: true))],
        });

        Assert.True(resultado.IsSuccess);
        Assert.Equal([false, true], pessoa.Enderecos.Select(endereco => endereco.Principal));
    }

    [Fact]
    [Trait("CA", "CA-510")]
    public async Task Com_dois_enderecos_marcados_vale_o_ultimo_da_lista()
    {
        Pessoa pessoa = Guardar(Cadastro() with { Enderecos = [DadosDoEndereco("A", principal: true), DadosDoEndereco("B")] });
        (Guid a, Guid b) = (pessoa.Enderecos[0].Id, pessoa.Enderecos[1].Id);

        Result<PessoaDto> resultado = await AlterarAsync(pessoa.Id, Alteracao() with
        {
            Enderecos = [new(a, DadosDoEndereco("A", principal: true)), new(b, DadosDoEndereco("B", principal: true))],
        });

        Assert.True(resultado.IsSuccess);
        Assert.Equal([false, true], pessoa.Enderecos.Select(endereco => endereco.Principal));
    }

    [Fact]
    public async Task O_endereco_ou_contato_de_outra_pessoa_e_recusado_no_campo_do_item()
    {
        // CA-E06-08, parte da Application: a outra pessoa nem é carregada, e nada é gravado.
        Pessoa pessoa = Guardar(Cadastro() with { Enderecos = [DadosDoEndereco("Sede", principal: true)] });
        Pessoa outra = Guardar(Cadastro() with
        {
            Enderecos = [DadosDoEndereco("Outra Sede", principal: true)],
            Contatos = [new DadosContato { Nome = "Outro Contato" }],
        });

        Result<PessoaDto> resultado = await AlterarAsync(pessoa.Id, Alteracao() with
        {
            Enderecos =
            [
                new(pessoa.Enderecos[0].Id, DadosDoEndereco("Sede", principal: true)),
                new(outra.Enderecos[0].Id, DadosDoEndereco("Filial")),
            ],
            Contatos = [new(outra.Contatos[0].Id, new DadosContato { Nome = "Financeiro" })],
        });

        Assert.Equal(
            [
                new Error("Endereco.NaoEncontrado", "O endereço não foi encontrado.", field: "Enderecos[1]"),
                new Error("Contato.NaoEncontrado", "O contato não foi encontrado.", field: "Contatos[0]"),
            ],
            resultado.Errors);
        Assert.Equal("Outra Sede", Assert.Single(outra.Enderecos).NomeLocal);
        Assert.Equal("Outro Contato", Assert.Single(outra.Contatos).Nome);
        Assert.Equal(0, _banco.Gravacoes);
    }

    [Fact]
    public async Task O_mesmo_id_enviado_duas_vezes_e_recusado_no_segundo_item()
    {
        Pessoa pessoa = Guardar(Cadastro() with
        {
            Enderecos = [DadosDoEndereco("Sede", principal: true)],
            Contatos = [new DadosContato { Nome = "Financeiro" }],
        });
        (Guid endereco, Guid contato) = (pessoa.Enderecos[0].Id, pessoa.Contatos[0].Id);

        Result<PessoaDto> resultado = await AlterarAsync(pessoa.Id, Alteracao() with
        {
            Enderecos =
            [
                new(endereco, DadosDoEndereco("Sede", principal: true)),
                new(endereco, DadosDoEndereco("Outra", principal: true)),
            ],
            Contatos =
            [
                new(contato, new DadosContato { Nome = "Financeiro" }),
                new(contato, new DadosContato { Nome = "Compras" }),
            ],
        });

        const string repetido = "O mesmo endereço ou contato foi enviado mais de uma vez.";
        Assert.Equal(
            [
                new Error("Pessoa.ItemRepetido", repetido, field: "Enderecos[1]"),
                new Error("Pessoa.ItemRepetido", repetido, field: "Contatos[1]"),
            ],
            resultado.Errors);
        Assert.Equal(0, _banco.Gravacoes);
    }

    [Fact]
    public async Task As_recusas_dos_enderecos_vem_na_ordem_da_lista()
    {
        Pessoa pessoa = Guardar(Cadastro() with { Enderecos = [DadosDoEndereco("Sede", principal: true)] });

        // O item 1, marcado, é aplicado antes do item 0; recusado, ele não troca a marca, e o item 0 também é recusado por ela.
        Result<PessoaDto> resultado = await AlterarAsync(pessoa.Id, Alteracao() with
        {
            Enderecos =
            [
                new(pessoa.Enderecos[0].Id, DadosDoEndereco("Sede") with { Uf = "XX" }),
                new(null, DadosDoEndereco("Filial", principal: true) with { Cep = null }),
            ],
        });

        Assert.Equal(
            [
                new Error("Endereco.Uf.Invalido", "A UF é inválida.", field: "Enderecos[0].Uf"),
                new Error(
                    "Endereco.Principal.Obrigatorio", "A pessoa com endereços precisa ter um endereço principal.",
                    field: "Enderecos[0].Principal"),
                new Error("Endereco.Cep.Obrigatorio", "O CEP é obrigatório.", field: "Enderecos[1].Cep"),
            ],
            resultado.Errors);
        Assert.Equal(0, _banco.Gravacoes);
    }

    [Fact]
    public async Task A_remocao_do_principal_sem_outro_marcado_e_recusada()
    {
        Pessoa pessoa = Guardar(Cadastro() with { Enderecos = [DadosDoEndereco("A", principal: true), DadosDoEndereco("B")] });

        Result<PessoaDto> resultado = await AlterarAsync(
            pessoa.Id, Alteracao() with { Enderecos = [new(pessoa.Enderecos[1].Id, DadosDoEndereco("B"))] });

        Assert.Equal(
            [
                new Error(
                    "Endereco.Remocao.Principal", "Defina outro endereço como principal antes de remover este.",
                    field: "Enderecos"),
            ],
            resultado.Errors);
        Assert.Equal(2, pessoa.Enderecos.Count);
        Assert.Equal(0, _banco.Gravacoes);
    }

    [Fact]
    public async Task A_remocao_de_todos_os_enderecos_e_aceita()
    {
        Pessoa pessoa = Guardar(Cadastro() with { Enderecos = [DadosDoEndereco("A", principal: true), DadosDoEndereco("B")] });

        Result<PessoaDto> resultado = await AlterarAsync(pessoa.Id, Alteracao());

        Assert.True(resultado.IsSuccess);
        Assert.Empty(pessoa.Enderecos);
    }

    [Fact]
    [Trait("CA", "CA-507")]
    public async Task O_nome_curto_e_o_celular_longo_vem_juntos_na_ordem_dos_campos()
    {
        Pessoa pessoa = Guardar(Cadastro());

        Result<PessoaDto> resultado =
            await AlterarAsync(pessoa.Id, Alteracao(Comuns() with { Nome = "Al", Celular = "1234567890123456" }));

        Assert.Equal(
            [
                _nomeCurto,
                new Error("Pessoa.Celular.TamanhoMaximo", "O celular tem no máximo 15 caracteres.", field: "Celular"),
            ],
            resultado.Errors);
        Assert.Equal("Maria Silva", pessoa.Nome);
        Assert.Equal(0, _banco.Gravacoes);
    }

    private Task<Result<PessoaDto>> AlterarAsync(Guid id, DadosAlteracaoPessoa dados, string versao = "AAAAAAAAB9E=") =>
        new AlterarPessoaHandler(_banco, _banco, _consultas, new RelogioDeTeste(_agora))
            .ExecutarAsync(new AlterarPessoaCommand(id, versao, dados), Cancelamento);

    // A pessoa guardada: no repositório, para a alteração, e na consulta, para a resposta.
    private Pessoa Guardar(DadosCadastroPessoa dados)
    {
        Pessoa pessoa = Pessoa.Cadastrar(dados, _hojeEmBrasilia, VerificacoesDoCadastro.SemValoresEmUso).Value;
        _banco.Pessoas.Add(pessoa);
        _consultas.Pessoas.Add(PessoaDtoDeTeste.Minima(pessoa.Id));
        return pessoa;
    }

    private Pessoa VendedorRetiradoComV01()
    {
        Pessoa pessoa = Guardar(Cadastro() with { Vendedor = new DadosVendedor { Codigo = "V01" } });
        Assert.True(pessoa.RetirarVendedor(possuiOutrosClientesVinculados: false).IsSuccess);
        return pessoa;
    }

    private Pessoa ClienteRetiradoComB()
    {
        Pessoa pessoa = Guardar(Cadastro() with { Cliente = ClienteDe(_vendedorB) });
        Assert.True(pessoa.RetirarCliente().IsSuccess);
        return pessoa;
    }

    // A pessoa cliente e vendedora que é o seu próprio vendedor responsável (CA-95), sem outro cliente vinculado.
    private Pessoa ClienteEVendedorDeSiMesma()
    {
        Pessoa pessoa = Guardar(Cadastro() with { Cliente = new DadosCliente(), Vendedor = new DadosVendedor() });
        Assert.True(pessoa.AlterarCliente(new DadosCliente { VendedorResponsavelId = pessoa.Id }).IsSuccess);
        return pessoa;
    }

    // O cliente gravado com o vendedor responsável, já apto no momento da indicação.
    private static DadosCliente ClienteDe(Guid vendedorId) =>
        new() { VendedorResponsavelId = vendedorId, VendedorResponsavelApto = true };

    private static DadosCadastroPessoa Cadastro() => new()
    {
        Tipo = TipoPessoa.Fisica,
        Nome = "Maria Silva",
        Email = "maria@empresa.com",
    };

    private static DadosComunsPessoa Comuns() => new()
    {
        Tipo = TipoPessoa.Fisica,
        Nome = "Maria Silva",
        Email = "maria@empresa.com",
    };

    // Endereço válido, identificado pelo nome do local.
    private static DadosEndereco DadosDoEndereco(string nomeLocal, bool principal = false) => new()
    {
        NomeLocal = nomeLocal,
        Cep = "01310100",
        Logradouro = "Avenida Paulista",
        Numero = "1000",
        Bairro = "Bela Vista",
        Cidade = "São Paulo",
        Uf = "SP",
        Principal = principal,
    };

    // O estado enviado: só os dados comuns; cada teste acrescenta os papéis, os endereços e os contatos que envia.
    private static DadosAlteracaoPessoa Alteracao(DadosComunsPessoa? comuns = null) => new() { Comuns = comuns ?? Comuns() };
}
