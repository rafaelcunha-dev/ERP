using ERP.Pessoas.Application.Cadastro;
using ERP.Pessoas.Application.Tests.Dubles;
using ERP.Pessoas.Domain;
using ERP.SharedKernel;

namespace ERP.Pessoas.Application.Tests;

/// <summary>Cadastro com dublês, sem banco: data de Brasília, gravação única e resposta lida depois da gravação (passo 3 da D12).</summary>
public class CadastrarPessoaHandlerTests
{
    // 23h30 de 29/12/2026 em Brasília (CA-E06-04).
    private static readonly DateTimeOffset _agora = new(2026, 12, 30, 2, 30, 0, TimeSpan.Zero);

    private static readonly DateOnly _hojeEmBrasilia = new(2026, 12, 29);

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
    public async Task A_recusa_do_dominio_vem_com_os_campos_e_nada_e_gravado_nem_lido()
    {
        Result<PessoaDto> resultado = await CadastrarAsync(Dados() with { Nome = "", Email = "maria" });

        Assert.Equal(
            [
                new Error("Pessoa.Nome.Obrigatorio", "O nome ou razão social é obrigatório.", field: "Nome"),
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

    // Até o passo 4, que verifica o vendedor no banco, toda indicação é recusada.
    [Fact]
    public async Task A_aptidao_do_vendedor_informada_no_pedido_e_ignorada()
    {
        DadosCadastroPessoa dados = Dados() with
        {
            Cliente = new DadosCliente { VendedorResponsavelId = Guid.CreateVersion7(), VendedorResponsavelApto = true },
        };

        Result<PessoaDto> resultado = await CadastrarAsync(dados);

        Assert.Equal(
            [
                new Error(
                    "Cliente.VendedorResponsavel.Inapto",
                    "O vendedor responsável deve ser uma pessoa ativa da mesma empresa, com o papel Vendedor ativo.",
                    field: "Cliente.VendedorResponsavelId"),
            ],
            resultado.Errors);
        Assert.Equal(0, _banco.Gravacoes);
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
