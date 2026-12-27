namespace ERP.ArchitectureTests;

/// <summary>CA-E04-13: a varredura do TESTE-08 resiste à formatação, examina os argumentos e respeita a lista permitida.</summary>
public class VarreduraDeChamadasTests
{
    private const string Arquivo = "src/Modulo/Repositorio.cs";

    [Theory]
    [InlineData("q.IgnoreQueryFilters ();", "IgnoreQueryFilters")]
    [InlineData("q\n    .IgnoreQueryFilters(\n    );", "IgnoreQueryFilters")]
    [InlineData("q.IgnoreQueryFilters();", "IgnoreQueryFilters")]
    [InlineData("q?.IgnoreQueryFilters();", "IgnoreQueryFilters")]
    [InlineData("q.IgnoreQueryFilters([TenantDbContext.TenantFilter]);", "IgnoreQueryFilters")]
    [InlineData("q.IgnoreQueryFilters([TenantDbContext.SoftDeleteFilter, TenantDbContext.TenantFilter]);", "IgnoreQueryFilters")]
    [InlineData("q.IgnoreQueryFilters(filtros);", "IgnoreQueryFilters")]
    [InlineData("q.IgnoreQueryFilters([\"SoftDelete\"]);", "IgnoreQueryFilters")]
    [InlineData("var f = EntityFrameworkQueryableExtensions.IgnoreQueryFilters;", "IgnoreQueryFilters")]
    [InlineData("q.FromSql($\"SELECT * FROM pessoas.Pessoa\");", "FromSql")]
    [InlineData("db.Database.SqlQuery<int>($\"SELECT 1\");", "SqlQuery")]
    [InlineData("db.Database.ExecuteSqlRaw(\"DELETE FROM pessoas.Pessoa\");", "ExecuteSqlRaw")]
    [InlineData("q.ExecuteUpdate(s => s.SetProperty(p => p.Nome, \"x\"));", "ExecuteUpdate")]
    [InlineData("await q.ExecuteUpdateAsync(s => s.SetProperty(p => p.Nome, \"x\"));", "ExecuteUpdateAsync")]
    [InlineData("q.ExecuteDelete();", "ExecuteDelete")]
    [InlineData("await q\n    .ExecuteDeleteAsync();", "ExecuteDeleteAsync")]
    [InlineData("Func<IQueryable<Registro>, int> f = EntityFrameworkQueryableExtensions.ExecuteDelete;", "ExecuteDelete")]
    [InlineData("q.IgnoreQueryFilters([\"Tenant\"]);", "IgnoreQueryFilters")]
    [InlineData("EntityFrameworkQueryableExtensions.IgnoreQueryFilters(q);", "IgnoreQueryFilters")]
    [InlineData("IgnoreQueryFilters(q);", "IgnoreQueryFilters")]
    [InlineData("migrationBuilder.Sql(\"UPDATE pessoas.Pessoas SET Nome = 'x'\");", "Sql")]
    public void Variacao_proibida_e_acusada(string trecho, string nome)
    {
        var proibida = Assert.Single(Varrer(trecho).Proibidas);
        Assert.Equal(nome, proibida.Nome);
    }

    [Theory]
    [InlineData("// q.IgnoreQueryFilters();")]
    [InlineData("/* q.ExecuteDelete(); */")]
    [InlineData("var sql = \"q.IgnoreQueryFilters(); DELETE\";")]
    [InlineData("q.IgnoreQueryFilters([TenantDbContext.SoftDeleteFilter]);")]
    [InlineData("q\n    .IgnoreQueryFilters(\n        [TenantDbContext.SoftDeleteFilter]);")]
    [InlineData("q.IgnoreQueryFilters([SoftDeleteFilter]);")]
    [InlineData("EntityFrameworkQueryableExtensions.IgnoreQueryFilters(q, [TenantDbContext.SoftDeleteFilter]);")]
    [InlineData("Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.IgnoreQueryFilters(q, [TenantDbContext.SoftDeleteFilter]);")]
    public void Mencao_ou_forma_permitida_nao_e_acusada(string trecho) =>
        Assert.Empty(Varrer(trecho).Proibidas);

    [Fact]
    public void Ocorrencia_informa_a_linha_da_chamada() =>
        Assert.Equal(2, Assert.Single(Varrer("q\n    .ExecuteDelete();").Proibidas).Linha);

    [Fact]
    public void Lista_permitida_compara_o_caminho_sem_diferenciar_maiusculas_de_minusculas()
    {
        var resultado = Varrer("q.ExecuteDelete();", new ExcecaoPermitida("SRC/modulo/REPOSITORIO.cs", "ExecuteDelete", "Teste."));

        Assert.Empty(resultado.Proibidas);
        Assert.Empty(resultado.SemUso);
    }

    [Fact]
    public void Lista_permitida_nao_libera_outro_nome_no_mesmo_arquivo()
    {
        var resultado = Varrer("q.ExecuteDelete();", new ExcecaoPermitida(Arquivo, "ExecuteUpdate", "Teste."));

        Assert.Equal("ExecuteDelete", Assert.Single(resultado.Proibidas).Nome);
        Assert.Single(resultado.SemUso);
    }

    [Fact]
    public void Lista_permitida_libera_IgnoreQueryFilters_com_variavel() =>
        Assert.Empty(Varrer("q.IgnoreQueryFilters(filtros);", new ExcecaoPermitida(Arquivo, "IgnoreQueryFilters", "Teste.")).Proibidas);

    [Fact]
    public void Lista_permitida_libera_Sql_com_entrada_justificada()
    {
        var resultado = Varrer("migrationBuilder.Sql(\"UPDATE pessoas.Pessoas SET Nome = 'x'\");", new ExcecaoPermitida(Arquivo, "Sql", "Teste."));

        Assert.Empty(resultado.Proibidas);
        Assert.Empty(resultado.SemUso);
    }

    [Theory]
    [InlineData("q.IgnoreQueryFilters();")]
    [InlineData("q.IgnoreQueryFilters([TenantDbContext.TenantFilter]);")]
    [InlineData("q.IgnoreQueryFilters([\"Tenant\"]);")]
    [InlineData("q.IgnoreQueryFilters([\"SoftDelete\"]);")]
    [InlineData("q.IgnoreQueryFilters([$\"{prefixo}\"]);")]
    [InlineData("EntityFrameworkQueryableExtensions.IgnoreQueryFilters(q);")]
    [InlineData("IgnoreQueryFilters(q);")]
    public void Lista_permitida_nao_libera_a_forma_sem_argumentos_o_filtro_de_empresa_nem_texto(string trecho)
    {
        var resultado = Varrer(trecho, new ExcecaoPermitida(Arquivo, "IgnoreQueryFilters", "Teste."));

        Assert.Single(resultado.Proibidas);
        Assert.Single(resultado.SemUso);
    }

    [Fact]
    public void Entrada_sem_ocorrencia_e_informada() =>
        Assert.Single(Varrer("q.ToList();", new ExcecaoPermitida(Arquivo, "ExecuteDelete", "Teste.")).SemUso);

    private static ResultadoDaVarredura Varrer(string trecho, params ExcecaoPermitida[] permitidas) =>
        VarreduraDeChamadas.Verificar([(Arquivo, "class C { async Task M() { " + trecho + " } }")], permitidas);
}
