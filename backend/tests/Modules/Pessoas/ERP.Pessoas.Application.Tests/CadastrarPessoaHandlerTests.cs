using ERP.Pessoas.Application.Cadastro;
using ERP.Pessoas.Application.Abstractions;
using ERP.Pessoas.Application.Tests.Dubles;
using ERP.Pessoas.Domain;
using ERP.SharedKernel;

namespace ERP.Pessoas.Application.Tests;

/// <summary>Cadastro com dublês, sem banco: data de Brasília, gravação única, resposta lida depois da gravação e as consultas de unicidade e do vendedor (passos 3 e 4b da D12).</summary>
public class CadastrarPessoaHandlerTests
{
    // 23h30 de 29/12/2026 em Brasília (CA-E06-04).
    private static readonly DateTimeOffset _agora = new(2026, 12, 30, 2, 30, 0, TimeSpan.Zero);

    private static readonly DateOnly _hojeEmBrasilia = new(2026, 12, 29);

    private static readonly Guid _vendedorId = Guid.CreateVersion7();

    private static readonly Error _nomeCurto =
        new("Pessoa.Nome.TamanhoMinimo", "O nome ou razão social tem no mínimo 3 caracteres.", field: "Nome");

    private static readonly Error _emailEmUso =
        new("Pessoa.Email.JaCadastrado", "O e-mail já pertence a outra pessoa.", field: "Email");

    private static readonly Error _vendedorInapto = new(
        "Cliente.VendedorResponsavel.Inapto",
        "O vendedor responsável deve ser uma pessoa ativa da mesma empresa, com o papel Vendedor ativo.",
        field: "Cliente.VendedorResponsavelId");

    private static CancellationToken Cancelamento => TestContext.Current.CancellationToken;

    private readonly ConsultasEmMemoria _consultas = new();

    private readonly BancoEmMemoria _banco;

    public CadastrarPessoaHandlerTests() => _banco = new BancoEmMemoria(_consultas);

    [Fact]
    public async Task O_cadastro_aceito_grava_a_pessoa_uma_vez_e_devolve_a_leitura_feita_depois_da_gravacao()
    {
        Result<PessoaDto> resultado = await CadastrarAsync(Dados());

        Assert.True(resultado.IsSuccess);
        Pessoa gravada = Assert.Single(_banco.Pessoas);
        Assert.Equal("Maria Silva", gravada.Nome);
        Assert.Equal(1, _banco.Gravacoes);
        Assert.Equal([gravada.Id], _consultas.IdsProcurados);
        Assert.Same(Assert.Single(_consultas.Pessoas), resultado.Value);
    }

    [Fact]
    [Trait("CA", "CA-504")]
    public async Task As_recusas_do_dominio_vem_juntas_na_ordem_dos_campos_e_nada_e_gravado_nem_lido()
    {
        Result<PessoaDto> resultado = await CadastrarAsync(Dados() with { Nome = "Al", Email = "ana.empresa.com" });

        Assert.Equal(
            [
                _nomeCurto,
                new Error("Pessoa.Email.FormatoInvalido", "O e-mail não está num formato válido.", field: "Email"),
            ],
            resultado.Errors);
        Assert.Empty(_banco.Pessoas);
        Assert.Equal(0, _banco.Gravacoes);
        Assert.Empty(_consultas.IdsProcurados);
    }

    [Fact]
    public async Task As_23h30_em_Brasilia_o_nascimento_no_dia_seguinte_e_recusado()
    {
        Result<PessoaDto> resultado =
            await CadastrarAsync(Dados() with { DataNascimentoFundacao = _hojeEmBrasilia.AddDays(1) });

        Assert.Equal(
            [
                new Error(
                    "Pessoa.DataNascimentoFundacao.ForaDoIntervalo",
                    "A data de nascimento ou fundação deve estar entre 01/01/1800 e a data atual.",
                    field: "DataNascimentoFundacao"),
            ],
            resultado.Errors);
        Assert.Equal(0, _banco.Gravacoes);
    }

    [Fact]
    public async Task As_23h30_em_Brasilia_o_nascimento_no_proprio_dia_e_aceito()
    {
        Result<PessoaDto> resultado = await CadastrarAsync(Dados() with { DataNascimentoFundacao = _hojeEmBrasilia });

        Assert.True(resultado.IsSuccess);
        Assert.Equal(_hojeEmBrasilia, Assert.Single(_banco.Pessoas).DataNascimentoFundacao);
    }

    [Fact]
    public async Task A_aptidao_do_vendedor_informada_no_pedido_e_ignorada()
    {
        DadosCadastroPessoa dados = Dados() with
        {
            Cliente = new DadosCliente { VendedorResponsavelId = _vendedorId, VendedorResponsavelApto = true },
        };

        Result<PessoaDto> resultado = await CadastrarAsync(dados);

        Assert.Equal([_vendedorInapto], resultado.Errors);
        Assert.Equal(0, _banco.Gravacoes);
    }

    // Várias recusas na mesma operação (QUESTÃO-12).

    [Fact]
    [Trait("CA", "CA-505")]
    public async Task O_email_fora_do_formato_tem_um_unico_motivo_e_nao_e_consultado()
    {
        _consultas.EmailsEmUso.Add("ana silva@empresa");

        Result<PessoaDto> resultado = await CadastrarAsync(Dados() with { Email = "ana silva@empresa" });

        Assert.Equal(
            [new Error("Pessoa.Email.FormatoInvalido", "O e-mail não está num formato válido.", field: "Email")],
            resultado.Errors);
        Assert.Empty(_consultas.Verificacoes);
    }

    [Fact]
    [Trait("CA", "CA-506")]
    public async Task A_recusa_de_unicidade_vem_na_mesma_lista_das_recusas_do_dominio_e_nada_e_gravado()
    {
        _consultas.EmailsEmUso.Add("ana@empresa.com");

        Result<PessoaDto> resultado = await CadastrarAsync(Dados() with { Nome = "Al", Email = "ana@empresa.com" });

        Assert.Equal([_nomeCurto, _emailEmUso], resultado.Errors);
        Assert.Equal(0, _banco.Gravacoes);
    }

    // Unicidade (RN-07, RN-14 e RN-18): o handler consulta os valores aptos, e o domínio recusa.

    [Fact]
    [Trait("CA", "CA-66")]
    public async Task O_email_em_uso_e_recusado()
    {
        _consultas.EmailsEmUso.Add("ana@empresa.com");

        Result<PessoaDto> resultado = await CadastrarAsync(Dados() with { Email = "ana@empresa.com" });

        Assert.Equal([_emailEmUso], resultado.Errors);
        Assert.Equal(0, _banco.Gravacoes);
    }

    [Fact]
    [Trait("CA", "CA-61")]
    public async Task O_documento_e_consultado_sem_a_mascara_e_recusado_quando_em_uso()
    {
        _consultas.DocumentosEmUso.Add("12345678000190");

        Result<PessoaDto> resultado =
            await CadastrarAsync(Dados() with { Tipo = TipoPessoa.Juridica, Documento = "12.345.678/0001-90" });

        Assert.Equal(
            [new Error("Pessoa.Documento.JaCadastrado", "O CNPJ já pertence a outra pessoa.", field: "Documento")],
            resultado.Errors);
        Assert.Contains("Documento 12345678000190", _consultas.Verificacoes);
    }

    [Fact]
    [Trait("CA", "CA-112")]
    public async Task O_codigo_de_vendedor_em_uso_e_recusado()
    {
        _consultas.CodigosVendedorEmUso.Add("V01");

        Result<PessoaDto> resultado =
            await CadastrarAsync(Dados() with { Vendedor = new DadosVendedor { Codigo = "V01" } });

        Assert.Equal(
            [
                new Error(
                    "Vendedor.Codigo.JaCadastrado", "O código de vendedor já pertence a outro vendedor.",
                    field: "Vendedor.Codigo"),
            ],
            resultado.Errors);
    }

    [Fact]
    [Trait("CA", "CA-279")]
    public async Task O_documento_recusado_pelo_tamanho_nao_e_consultado()
    {
        _consultas.DocumentosEmUso.Add("12345678000190");

        Result<PessoaDto> resultado =
            await CadastrarAsync(Dados() with { Tipo = TipoPessoa.Juridica, Documento = "12..345.678/0001-90" });

        Assert.Equal(
            [new Error("Documento.TamanhoMaximo", "O CNPJ tem no máximo 18 caracteres.", field: "Documento")],
            resultado.Errors);
        Assert.Equal(["Email maria@empresa.com"], _consultas.Verificacoes);
    }

    [Fact]
    [Trait("CA", "CA-240")]
    public async Task O_email_de_um_contato_nao_e_consultado()
    {
        _consultas.EmailsEmUso.Add("financeiro@empresa.com");

        Result<PessoaDto> resultado = await CadastrarAsync(Dados() with
        {
            Contatos = [new DadosContato { Nome = "Financeiro", Email = "financeiro@empresa.com" }],
        });

        Assert.True(resultado.IsSuccess);
        Assert.Equal(["Email maria@empresa.com"], _consultas.Verificacoes);
    }

    [Fact]
    public async Task So_os_valores_informados_sao_consultados()
    {
        Result<PessoaDto> resultado = await CadastrarAsync(Dados() with { Cliente = new DadosCliente() });

        Assert.True(resultado.IsSuccess);
        Assert.Equal(["Email maria@empresa.com"], _consultas.Verificacoes);
    }

    // Vendedor responsável (RN-16): o handler consulta o vendedor indicado, e o domínio aceita ou recusa.

    [Fact]
    [Trait("CA", "CA-91")]
    public async Task O_vendedor_responsavel_apto_e_aceito_e_guardado()
    {
        _consultas.VendedoresAptos.Add(_vendedorId);

        Result<PessoaDto> resultado =
            await CadastrarAsync(Dados() with { Cliente = new DadosCliente { VendedorResponsavelId = _vendedorId } });

        Assert.True(resultado.IsSuccess);
        Assert.Equal(_vendedorId, Assert.Single(_banco.Pessoas).Cliente?.VendedorResponsavelId);
        Assert.Contains($"Vendedor {_vendedorId}", _consultas.Verificacoes);
    }

    [Fact]
    [Trait("CA", "CA-92")]
    [Trait("CA", "CA-93")]
    [Trait("CA", "CA-336")]
    [Trait("CA", "CA-337")]
    public async Task O_vendedor_responsavel_inapto_e_recusado()
    {
        Result<PessoaDto> resultado =
            await CadastrarAsync(Dados() with { Cliente = new DadosCliente { VendedorResponsavelId = _vendedorId } });

        Assert.Equal([_vendedorInapto], resultado.Errors);
        Assert.Contains($"Vendedor {_vendedorId}", _consultas.Verificacoes);
        Assert.Equal(0, _banco.Gravacoes);
    }

    // Regra entre pessoas sob operações simultâneas (RNF-03; D23 e D24): o vendedor indicado é protegido antes da consulta.

    [Fact]
    [Trait("CA", "CA-451")]
    public async Task O_cadastro_com_vendedor_protege_o_vendedor_antes_da_consulta()
    {
        _consultas.VendedoresAptos.Add(_vendedorId);

        Result<PessoaDto> resultado =
            await CadastrarAsync(Dados() with { Cliente = new DadosCliente { VendedorResponsavelId = _vendedorId } });

        Assert.True(resultado.IsSuccess);
        Assert.Equal([_vendedorId], _banco.Protegidos);
        Assert.True(
            _consultas.Verificacoes.IndexOf($"Proteção {_vendedorId}") < _consultas.Verificacoes.IndexOf($"Vendedor {_vendedorId}"));
    }

    [Fact]
    [Trait("CA", "CA-451")]
    public async Task O_conflito_no_vendedor_no_cadastro_recusa_pela_aptidao()
    {
        _consultas.VendedoresAptos.Add(_vendedorId);
        _banco.ConflitosNaGravacao.Enqueue(_vendedorId);
        _banco.AoConflitar = () => _consultas.VendedoresAptos.Remove(_vendedorId); // O papel Vendedor foi retirado nesse meio-tempo.

        Result<PessoaDto> resultado =
            await CadastrarAsync(Dados() with { Cliente = new DadosCliente { VendedorResponsavelId = _vendedorId } });

        Assert.Equal([_vendedorInapto], resultado.Errors);
        Assert.Empty(_banco.Pessoas);
        Assert.Equal(1, _banco.Gravacoes);
    }

    [Fact]
    [Trait("CA", "CA-451")]
    public async Task O_conflito_no_vendedor_ainda_apto_cadastra_na_nova_tentativa()
    {
        _consultas.VendedoresAptos.Add(_vendedorId);
        _banco.ConflitosNaGravacao.Enqueue(_vendedorId);

        Result<PessoaDto> resultado =
            await CadastrarAsync(Dados() with { Cliente = new DadosCliente { VendedorResponsavelId = _vendedorId } });

        Assert.True(resultado.IsSuccess);
        Assert.Equal(_vendedorId, Assert.Single(_banco.Pessoas).Cliente?.VendedorResponsavelId);
        Assert.Equal(2, _banco.Gravacoes);
    }

    [Fact]
    [Trait("CA", "CA-451")]
    public async Task O_segundo_conflito_no_vendedor_no_cadastro_vira_o_conflito_de_edicao()
    {
        _consultas.VendedoresAptos.Add(_vendedorId);
        _banco.ConflitosNaGravacao.Enqueue(_vendedorId);
        _banco.ConflitosNaGravacao.Enqueue(_vendedorId);

        Result<PessoaDto> resultado =
            await CadastrarAsync(Dados() with { Cliente = new DadosCliente { VendedorResponsavelId = _vendedorId } });

        Assert.Equal("Pessoa.ConflitoDeEdicao", Assert.Single(resultado.Errors).Code);
        Assert.Empty(_banco.Pessoas);
    }

    // Operações simultâneas (RNF-03): o índice único recusa a gravação, e o domínio cria a mesma recusa de sem a corrida.

    [Theory]
    [Trait("CA", "CA-449")]
    [InlineData(ValorUnico.Email)]
    [InlineData(ValorUnico.Documento)]
    [InlineData(ValorUnico.CodigoVendedor)]
    public async Task O_valor_gravado_por_outra_operacao_depois_da_consulta_vira_a_recusa_de_unicidade_do_campo(
        ValorUnico valor)
    {
        _banco.ValorGravadoPorOutraOperacao = valor;

        Result<PessoaDto> resultado = await CadastrarAsync(
            Dados() with { Documento = "12345678909", Vendedor = new DadosVendedor { Codigo = "V01" } });

        Error esperado = valor switch
        {
            ValorUnico.Email => _emailEmUso,
            ValorUnico.Documento =>
                new Error("Pessoa.Documento.JaCadastrado", "O CPF já pertence a outra pessoa.", field: "Documento"),
            _ => new Error(
                "Vendedor.Codigo.JaCadastrado", "O código de vendedor já pertence a outro vendedor.",
                field: "Vendedor.Codigo"),
        };
        Assert.Equal([esperado], resultado.Errors);
        Assert.Empty(_banco.Pessoas);
        Assert.Empty(_consultas.IdsProcurados);
    }

    private Task<Result<PessoaDto>> CadastrarAsync(DadosCadastroPessoa dados) =>
        new CadastrarPessoaHandler(_banco, _banco, _consultas, new RelogioDeTeste(_agora))
            .ExecutarAsync(new CadastrarPessoaCommand(dados), Cancelamento);

    // Cadastro válido de base, como o DadosPessoaValidos dos testes do domínio.
    private static DadosCadastroPessoa Dados() => new()
    {
        Tipo = TipoPessoa.Fisica,
        Nome = "Maria Silva",
        Email = "maria@empresa.com",
    };
}
