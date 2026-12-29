using ERP.Pessoas.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Pessoas.Infrastructure;

/// <summary>Registro dos serviços da camada Infrastructure do módulo Pessoas.</summary>
public static class DependencyInjection
{
    /// <summary>Connection string única do sistema (ADR 0003; D14 da atividade 5.6).</summary>
    private const string ConnectionString = "Erp";

    /// <summary>
    /// O PessoasDbContext, isolado pela empresa do ITenantContext registrado pela Api, com o histórico das migrations no schema
    /// pessoas (ponto da atividade 4.6; D14 da atividade 5.7). Os repositórios e as consultas chegam na Etapa 06.
    /// </summary>
    public static IServiceCollection AddPessoasInfrastructure(this IServiceCollection services)
    {
        services.AddDbContext<PessoasDbContext>((provedor, opcoes) => opcoes.UseSqlServer(
            provedor.GetRequiredService<IConfiguration>().GetConnectionString(ConnectionString),
            PessoasDbContext.ConfigureSqlServer));

        return services;
    }
}
