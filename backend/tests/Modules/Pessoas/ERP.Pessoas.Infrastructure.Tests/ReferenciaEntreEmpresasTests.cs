using ERP.Pessoas.Domain;
using ERP.Pessoas.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ERP.Pessoas.Infrastructure.Tests;

/// <summary>
/// TESTE-10 — Referência a registro de outra empresa (ADR 0003, seção 4): o banco recusa, pela FK composta, uma linha da
/// empresa B que aponta para uma pessoa da empresa A.
/// </summary>
public class ReferenciaEntreEmpresasTests(BancoDeTeste banco)
{
    private const int ConflitoComRestricao = 547;

    // Um comando por tabela filha, montado uma vez a partir desta lista fixa: nenhum SQL vem de um dado.
    private static readonly Dictionary<string, string> _apontarParaOutraPessoa = new[]
    {
        "Clientes", "Fornecedores", "Vendedores", "Transportadoras", "Colaboradores", "Enderecos", "Contatos",
    }.ToDictionary(tabela => tabela, tabela =>
        "UPDATE [pessoas].[" + tabela + "] SET [PessoaId] = @pessoaDeA WHERE [TenantId] = @empresaB AND [PessoaId] = @pessoaDeB");

    private static CancellationToken Cancelamento => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Cliente_da_empresa_B_com_vendedor_responsavel_da_empresa_A_e_recusado_pelo_banco()
    {
        Guid empresaA = BancoDeTeste.NovaEmpresa();
        Guid empresaB = BancoDeTeste.NovaEmpresa();
        Pessoa pessoaDeA = await GravarAsync(empresaA, PessoasDeTeste.ComNome("Vendedor de A"));

        // O domínio aceita qualquer Id: a verificação do vendedor (RN-16) é da Application, na Etapa 06.
        Pessoa clienteDeB = PessoasDeTeste.Cadastrar(new DadosCadastroPessoa
        {
            Tipo = TipoPessoa.Fisica,
            Nome = "Cliente de B",
            Email = $"{Guid.CreateVersion7():N}@teste.com",
            Cliente = new DadosCliente { VendedorResponsavelId = pessoaDeA.Id, VendedorResponsavelApto = true },
        });

        await using (PessoasDbContext gravacao = banco.CriarContexto(empresaB))
        {
            gravacao.Pessoas.Add(clienteDeB);
            DbUpdateException erro = await Assert.ThrowsAsync<DbUpdateException>(() => gravacao.SaveChangesAsync(Cancelamento));
            AssertRecusadoPela("FK_Clientes_Pessoas_TenantId_VendedorResponsavelId", erro.InnerException);
        }

        await using PessoasDbContext leitura = banco.CriarContexto(empresaB);
        Assert.False(await leitura.Pessoas.AnyAsync(p => p.Id == clienteDeB.Id, Cancelamento));
    }

    [Theory]
    [InlineData("Clientes")]
    [InlineData("Fornecedores")]
    [InlineData("Vendedores")]
    [InlineData("Transportadoras")]
    [InlineData("Colaboradores")]
    [InlineData("Enderecos")]
    [InlineData("Contatos")]
    public async Task Parte_da_empresa_B_apontando_para_pessoa_da_empresa_A_e_recusada_pelo_banco(string tabela)
    {
        Guid empresaA = BancoDeTeste.NovaEmpresa();
        Guid empresaB = BancoDeTeste.NovaEmpresa();
        Pessoa pessoaDeA = await GravarAsync(empresaA, PessoasDeTeste.ComNome("Pessoa de A"));
        Pessoa pessoaDeB = await GravarAsync(empresaB, ComTodasAsPartes("Pessoa de B"));

        await using (PessoasDbContext alteracao = banco.CriarContexto(empresaB))
        {
            // SQL só no teste, com predicado de empresa e parâmetros (ADR 0003, seção 3.5): pelo EF, a parte só chega à
            // pessoa pela navegação do agregado, e o que se comprova aqui é a FK do banco.
            SqlException erro = await Assert.ThrowsAsync<SqlException>(() => alteracao.Database.ExecuteSqlRawAsync(
                _apontarParaOutraPessoa[tabela],
                [
                    new SqlParameter("@pessoaDeA", pessoaDeA.Id),
                    new SqlParameter("@empresaB", empresaB),
                    new SqlParameter("@pessoaDeB", pessoaDeB.Id),
                ],
                Cancelamento));
            AssertRecusadoPela($"FK_{tabela}_Pessoas_TenantId_PessoaId", erro);
        }

        // Todas as partes continuam com a pessoa de B.
        await using PessoasDbContext leitura = banco.CriarContexto(empresaB);
        Pessoa lida = await PessoasDeTeste.CarregarAsync(leitura, pessoaDeB.Id);
        Assert.NotNull(lida.Cliente);
        Assert.NotNull(lida.Fornecedor);
        Assert.NotNull(lida.Vendedor);
        Assert.NotNull(lida.Transportadora);
        Assert.NotNull(lida.Colaborador);
        Assert.Single(lida.Enderecos);
        Assert.Single(lida.Contatos);
    }

    private async Task<Pessoa> GravarAsync(Guid empresa, Pessoa pessoa)
    {
        await using PessoasDbContext contexto = banco.CriarContexto(empresa);
        contexto.Pessoas.Add(pessoa);
        await contexto.SaveChangesAsync(Cancelamento);
        return pessoa;
    }

    // Os cinco papéis, um endereço e um contato: uma linha em cada tabela filha.
    private static Pessoa ComTodasAsPartes(string nome) => PessoasDeTeste.Cadastrar(new DadosCadastroPessoa
    {
        Tipo = TipoPessoa.Fisica,
        Nome = nome,
        Email = $"{Guid.CreateVersion7():N}@teste.com",
        Cliente = new DadosCliente(),
        Fornecedor = new DadosFornecedor(),
        Vendedor = new DadosVendedor(),
        Transportadora = new DadosTransportadora(),
        Colaborador = new DadosColaborador(),
        Enderecos =
        [
            new DadosEndereco
            {
                NomeLocal = "Matriz",
                Cep = "01001-000",
                Logradouro = "Praça da Sé",
                Numero = "100",
                Bairro = "Sé",
                Cidade = "São Paulo",
                Uf = "SP",
            },
        ],
        Contatos = [new DadosContato { Nome = $"Contato de {nome}" }],
    });

    private static void AssertRecusadoPela(string fk, Exception? erro)
    {
        SqlException sql = Assert.IsType<SqlException>(erro);
        Assert.Equal(ConflitoComRestricao, sql.Number);
        Assert.Contains(fk, sql.Message);
    }
}
