using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ERP.BuildingBlocks.Infrastructure.Tests;

/// <summary>
/// Comportamentos do EF Core que o isolamento pressupõe e que a documentação não afirma (ADR 0003, seção 3.6; CA-E04-02).
/// Cada teste afirma o comportamento observado; um teste vermelho exige rever a regra antes da migration.
/// O preenchimento do TenantId pelo interceptor numa inclusão é comprovado em ProtecaoNaGravacaoTests (teste único com o TESTE-07).
/// </summary>
public class ValidacoesDoEfCoreTests(BancoDeTeste banco)
{
    private static CancellationToken Cancelamento => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Filtro_de_empresa_sobre_a_shadow_property_restringe_a_consulta_a_empresa_do_contexto()
    {
        var (empresaA, empresaB) = NovasEmpresas();
        var registroA = await GravarAsync(empresaA, new RegistroDeTeste());
        await GravarAsync(empresaB, new RegistroDeTeste());

        await using var contexto = banco.CriarContexto(empresaA);

        Assert.Contains("[TenantId] = @", contexto.Registros.ToQueryString(), StringComparison.Ordinal);
        Assert.Equal([registroA.Id], await contexto.Registros.Select(r => r.Id).ToListAsync(Cancelamento));
    }

    [Fact]
    public async Task Chave_estrangeira_composta_com_a_shadow_property_aceita_filho_da_mesma_empresa()
    {
        var empresa = Guid.CreateVersion7();
        var registro = await GravarAsync(empresa, new RegistroDeTeste());

        await using var contexto = banco.CriarContexto(empresa);
        var chave = Assert.Single(contexto.Model.FindEntityType(typeof(RegistroFilhoDeTeste))!.GetForeignKeys());
        Assert.Equal([TenantDbContext.TenantIdProperty, nameof(RegistroFilhoDeTeste.RegistroId)], chave.Properties.Select(p => p.Name));
        Assert.Equal([TenantDbContext.TenantIdProperty, nameof(RegistroDeTeste.Id)], chave.PrincipalKey.Properties.Select(p => p.Name));

        contexto.Filhos.Add(new RegistroFilhoDeTeste { RegistroId = registro.Id });
        await contexto.SaveChangesAsync(Cancelamento);
    }

    [Fact]
    public async Task Chave_estrangeira_composta_com_a_shadow_property_recusa_filho_de_outra_empresa()
    {
        var (empresaA, empresaB) = NovasEmpresas();
        var registroA = await GravarAsync(empresaA, new RegistroDeTeste());

        await using var contexto = banco.CriarContexto(empresaB);
        contexto.Filhos.Add(new RegistroFilhoDeTeste { RegistroId = registroA.Id });

        var erro = await Assert.ThrowsAsync<DbUpdateException>(() => contexto.SaveChangesAsync(Cancelamento));
        Assert.Equal(547, Assert.IsType<SqlException>(erro.InnerException).Number); // Violação de chave estrangeira.
    }

    [Fact]
    public async Task ExecuteUpdate_aplica_os_filtros_de_empresa_e_de_exclusao()
    {
        var (empresaA, empresaB) = NovasEmpresas();
        var ativoA = await GravarAsync(empresaA, new RegistroDeTeste { Nome = "antes" });
        var excluidoA = await GravarAsync(empresaA, new RegistroDeTeste { Nome = "antes", Excluida = true });
        var ativoB = await GravarAsync(empresaB, new RegistroDeTeste { Nome = "antes" });

        await using (var contexto = banco.CriarContexto(empresaA))
        {
            Assert.Equal(1, await contexto.Registros.ExecuteUpdateAsync(s => s.SetProperty(r => r.Nome, "depois"), Cancelamento));
        }

        Assert.Equal("depois", await LerNomeAsync(empresaA, ativoA.Id));
        Assert.Equal("antes", await LerNomeAsync(empresaA, excluidoA.Id));
        Assert.Equal("antes", await LerNomeAsync(empresaB, ativoB.Id));
    }

    [Fact]
    public async Task ExecuteDelete_aplica_os_filtros_de_empresa_e_de_exclusao()
    {
        var (empresaA, empresaB) = NovasEmpresas();
        var ativoA = await GravarAsync(empresaA, new RegistroDeTeste());
        var excluidoA = await GravarAsync(empresaA, new RegistroDeTeste { Excluida = true });
        var ativoB = await GravarAsync(empresaB, new RegistroDeTeste());

        await using (var contexto = banco.CriarContexto(empresaA))
        {
            Assert.Equal(1, await contexto.Registros.ExecuteDeleteAsync(Cancelamento));
        }

        Assert.Null(await LerNomeAsync(empresaA, ativoA.Id));
        Assert.NotNull(await LerNomeAsync(empresaA, excluidoA.Id));
        Assert.NotNull(await LerNomeAsync(empresaB, ativoB.Id));
    }

    [Fact]
    public async Task FromSql_aplica_os_filtros_de_empresa_e_de_exclusao()
    {
        var (empresaA, empresaB) = NovasEmpresas();
        var ativoA = await GravarAsync(empresaA, new RegistroDeTeste());
        await GravarAsync(empresaA, new RegistroDeTeste { Excluida = true });
        await GravarAsync(empresaB, new RegistroDeTeste());

        await using var contexto = banco.CriarContexto(empresaA);
        var ids = await contexto.Registros.FromSql($"SELECT * FROM [Registros]").Select(r => r.Id).ToListAsync(Cancelamento);

        Assert.Equal([ativoA.Id], ids);
    }

    [Fact]
    public async Task ExecuteSql_nao_aplica_filtros()
    {
        var (empresaA, empresaB) = NovasEmpresas();
        var registroA = await GravarAsync(empresaA, new RegistroDeTeste { Nome = "antes" });
        var registroB = await GravarAsync(empresaB, new RegistroDeTeste { Nome = "antes" });

        await using (var contexto = banco.CriarContexto(empresaA))
        {
            var afetados = await contexto.Database.ExecuteSqlAsync(
                $"UPDATE [Registros] SET [Nome] = {"depois"} WHERE [Id] = {registroA.Id} OR [Id] = {registroB.Id}", Cancelamento);
            Assert.Equal(2, afetados);
        }

        Assert.Equal("depois", await LerNomeAsync(empresaB, registroB.Id)); // O registro da outra empresa também mudou.
    }

    [Fact]
    public async Task ExecuteUpdate_nao_passa_pelo_interceptor_de_gravacao()
    {
        var (empresaA, empresaB) = NovasEmpresas();
        await GravarAsync(empresaA, new RegistroDeTeste());

        await using var contexto = banco.CriarContexto(empresaA);
        ArmarInterceptor(contexto, empresaB);

        Assert.Equal(1, await contexto.Registros.ExecuteUpdateAsync(s => s.SetProperty(r => r.Nome, "depois"), Cancelamento));
        await Assert.ThrowsAsync<InvalidOperationException>(() => contexto.SaveChangesAsync(Cancelamento)); // A armadilha estava armada.
    }

    [Fact]
    public async Task ExecuteDelete_nao_passa_pelo_interceptor_de_gravacao()
    {
        var (empresaA, empresaB) = NovasEmpresas();
        await GravarAsync(empresaA, new RegistroDeTeste());

        await using var contexto = banco.CriarContexto(empresaA);
        ArmarInterceptor(contexto, empresaB);

        Assert.Equal(1, await contexto.Registros.ExecuteDeleteAsync(Cancelamento));
        await Assert.ThrowsAsync<InvalidOperationException>(() => contexto.SaveChangesAsync(Cancelamento)); // A armadilha estava armada.
    }

    private static (Guid EmpresaA, Guid EmpresaB) NovasEmpresas() => (Guid.CreateVersion7(), Guid.CreateVersion7());

    /// <summary>Grava pelo SaveChanges, com o interceptor preenchendo a empresa.</summary>
    private async Task<RegistroDeTeste> GravarAsync(Guid empresa, RegistroDeTeste registro)
    {
        await using var contexto = banco.CriarContexto(empresa);
        contexto.Registros.Add(registro);
        await contexto.SaveChangesAsync(Cancelamento);
        return registro;
    }

    /// <summary>Nome do registro na empresa informada, inclusive excluído; null se não existir.</summary>
    private async Task<string?> LerNomeAsync(Guid empresa, Guid id)
    {
        await using var contexto = banco.CriarContexto(empresa);
        return await contexto.Registros
            .IgnoreQueryFilters([TenantDbContext.SoftDeleteFilter])
            .Where(r => r.Id == id)
            .Select(r => r.Nome)
            .SingleOrDefaultAsync(Cancelamento);
    }

    /// <summary>Rastreia um registro alterado de outra empresa: se o interceptor rodar, ele lança exceção (ADR 0003, seção 3.3).</summary>
    private static void ArmarInterceptor(ContextoDeTeste contexto, Guid outraEmpresa)
    {
        // A empresa é definida antes do rastreamento: o TenantId faz parte da chave alternativa e não muda numa entidade rastreada.
        var entrada = contexto.Entry(new RegistroDeTeste());
        entrada.Property<Guid>(TenantDbContext.TenantIdProperty).CurrentValue = outraEmpresa;
        entrada.State = EntityState.Modified;
    }
}
