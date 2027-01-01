using ERP.Pessoas.Domain;
using ERP.Pessoas.Infrastructure.Persistence;
using ERP.Pessoas.Infrastructure.Persistence.Configurations;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ERP.Pessoas.Infrastructure.Tests;

/// <summary>Índices únicos filtrados do documento, do e-mail e do código de vendedor (CA-E04-09, RN-07, RN-14 e RN-18, D4 e D6 da Etapa 04).</summary>
public class UnicidadesTests(BancoDeTeste banco)
{
    private const string Cpf = "529.982.247-25";
    private const string Email = "repetido@empresa.com";
    private const string Codigo = "V-001";

    private const string IndiceDocumento = "IX_Pessoas_TenantId_Documento";
    private const string IndiceEmail = "IX_Pessoas_TenantId_Email";
    private const string IndiceCodigo = "IX_Vendedores_TenantId_Codigo";

    private static CancellationToken Cancelamento => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Documento_repetido_na_empresa_e_recusado()
    {
        Guid empresa = await GravarEmEmpresaNovaAsync(NovaPessoa(documento: Cpf));

        await AssertRecusadoAsync(empresa, NovaPessoa(documento: "52998224725"), IndiceDocumento);
    }

    [Fact]
    public async Task Email_repetido_na_empresa_e_recusado_sem_diferenca_de_caixa()
    {
        Guid empresa = await GravarEmEmpresaNovaAsync(NovaPessoa(email: Email));

        await AssertRecusadoAsync(empresa, NovaPessoa(email: "REPETIDO@Empresa.com"), IndiceEmail);
    }

    [Fact]
    public async Task Codigo_de_vendedor_repetido_na_empresa_e_recusado_sem_diferenca_de_caixa()
    {
        Guid empresa = await GravarEmEmpresaNovaAsync(NovaPessoa(codigo: Codigo));

        await AssertRecusadoAsync(empresa, NovaPessoa(codigo: "v-001"), IndiceCodigo);
    }

    // Catálogo do SQL Server, só leitura: a comparação sem caixa vem da collation da coluna, não da padrão do banco (D7 da atividade 4.7).
    [Theory]
    [InlineData("Pessoas", "Email")]
    [InlineData("Vendedores", "Codigo")]
    public async Task A_coluna_unica_tem_collation_propria_sem_diferenca_de_caixa(string tabela, string coluna)
    {
        await using PessoasDbContext contexto = banco.CriarContexto(null);

        string collation = await contexto.Database
            .SqlQuery<string>($"""
                SELECT c.collation_name AS Value
                FROM sys.columns c JOIN sys.tables t ON t.object_id = c.object_id
                WHERE SCHEMA_NAME(t.schema_id) = {PessoasDbContext.Schema} AND t.name = {tabela} AND c.name = {coluna}
                """)
            .SingleAsync(Cancelamento);

        Assert.Equal(PessoaConfiguration.CollationSemDiferencaDeCaixa, collation);
    }

    [Fact]
    public async Task Os_valores_de_uma_pessoa_excluida_podem_ser_usados_por_outra()
    {
        Pessoa excluida = NovaPessoa(Cpf, Email, Codigo);
        Guid empresa = await GravarEmEmpresaNovaAsync(excluida);
        await AlterarAsync(empresa, excluida.Id, p => Assert.True(p.Excluir(possuiClientesVinculados: false).IsSuccess));

        await GravarAsync(empresa, NovaPessoa(Cpf, Email, Codigo));
    }

    [Fact]
    public async Task O_codigo_de_um_vendedor_retirado_pode_ser_usado_por_outro()
    {
        Pessoa retirada = NovaPessoa(codigo: Codigo);
        Guid empresa = await GravarEmEmpresaNovaAsync(retirada);
        await AlterarAsync(empresa, retirada.Id, p => Assert.True(p.RetirarVendedor(possuiOutrosClientesVinculados: false).IsSuccess));

        await GravarAsync(empresa, NovaPessoa(codigo: Codigo));
    }

    [Fact]
    public async Task Os_mesmos_valores_em_outra_empresa_sao_aceitos()
    {
        await GravarEmEmpresaNovaAsync(NovaPessoa(Cpf, Email, Codigo));

        await GravarEmEmpresaNovaAsync(NovaPessoa(Cpf, Email, Codigo));
    }

    [Fact]
    public async Task Depois_da_restauracao_a_pessoa_volta_a_reservar_o_codigo()
    {
        Pessoa restaurada = NovaPessoa(codigo: Codigo);
        Guid empresa = await GravarEmEmpresaNovaAsync(restaurada);
        await AlterarAsync(empresa, restaurada.Id, p => Assert.True(p.Excluir(possuiClientesVinculados: false).IsSuccess));
        await AlterarAsync(empresa, restaurada.Id, p => Assert.True(p.Restaurar(VerificacoesDoCadastro.SemValoresEmUso, vendedorResponsavelExercePapel: false).IsSuccess));

        await AssertRecusadoAsync(empresa, NovaPessoa(codigo: Codigo), IndiceCodigo);
    }

    // Pessoa física; sem e-mail informado, um e-mail único, para não esbarrar no índice do e-mail.
    private static Pessoa NovaPessoa(string? documento = null, string? email = null, string? codigo = null) =>
        PessoasDeTeste.Cadastrar(new DadosCadastroPessoa
        {
            Tipo = TipoPessoa.Fisica,
            Nome = "Pessoa da Unicidade",
            Email = email ?? $"{Guid.CreateVersion7():N}@teste.com",
            Documento = documento,
            Vendedor = codigo is null ? null : new DadosVendedor { Codigo = codigo },
        });

    private async Task<Guid> GravarEmEmpresaNovaAsync(Pessoa pessoa)
    {
        Guid empresa = BancoDeTeste.NovaEmpresa();
        await GravarAsync(empresa, pessoa);
        return empresa;
    }

    private async Task GravarAsync(Guid empresa, Pessoa pessoa)
    {
        await using PessoasDbContext contexto = banco.CriarContexto(empresa);
        contexto.Pessoas.Add(pessoa);
        await contexto.SaveChangesAsync(Cancelamento);
    }

    // Como na operação real: a pessoa é carregada com as partes, alterada pelo domínio e gravada.
    private async Task AlterarAsync(Guid empresa, Guid pessoaId, Action<Pessoa> operacao)
    {
        await using PessoasDbContext contexto = banco.CriarContexto(empresa);
        operacao(await PessoasDeTeste.CarregarAsync(contexto, pessoaId));
        await contexto.SaveChangesAsync(Cancelamento);
    }

    // A recusa vem do índice esperado, e não de outra regra do banco.
    private async Task AssertRecusadoAsync(Guid empresa, Pessoa pessoa, string indice)
    {
        await using PessoasDbContext contexto = banco.CriarContexto(empresa);
        contexto.Pessoas.Add(pessoa);

        DbUpdateException erro = await Assert.ThrowsAsync<DbUpdateException>(() => contexto.SaveChangesAsync(Cancelamento));
        SqlException sql = Assert.IsType<SqlException>(erro.InnerException);
        Assert.Equal(2601, sql.Number); // Linha duplicada num índice único.
        Assert.Contains(indice, sql.Message);
    }
}
