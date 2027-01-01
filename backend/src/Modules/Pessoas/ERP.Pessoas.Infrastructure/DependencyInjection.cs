using ERP.Pessoas.Application.Abstractions;
using ERP.Pessoas.Infrastructure.Persistence;
using ERP.Pessoas.Infrastructure.Persistence.Consultas;
using ERP.Pessoas.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ERP.Pessoas.Infrastructure;

/// <summary>Registro dos serviços da camada Infrastructure do módulo Pessoas.</summary>
public static class DependencyInjection
{
    /// <summary>Connection string única do sistema (ADR 0003; D14 da atividade 5.6).</summary>
    private const string ConnectionString = "Erp";

    /// <summary>
    /// O PessoasDbContext, isolado pela empresa do ITenantContext registrado pela Api, com o histórico das migrations no schema
    /// pessoas (ponto da atividade 4.6; D14 da atividade 5.7). O PessoasDbContext é também a unidade de trabalho (ADR 0002, seção 4).
    /// </summary>
    public static IServiceCollection AddPessoasInfrastructure(this IServiceCollection services)
    {
        services.AddDbContext<PessoasDbContext>((provedor, opcoes) => opcoes.UseSqlServer(
            provedor.GetRequiredService<IConfiguration>().GetConnectionString(ConnectionString),
            PessoasDbContext.ConfigureSqlServer));

        services.AddScoped<IUnitOfWork>(provedor => provedor.GetRequiredService<PessoasDbContext>());
        services.AddScoped<IPessoaRepository, PessoaRepository>();
        services.AddScoped<IFotoPessoaRepository, FotoPessoaRepository>();
        services.AddScoped<IPessoaConsultas, PessoaConsultas>();

        // TryAdd: a Identidade, um teste ou outro registro anterior pode já ter registrado o relógio.
        services.TryAddSingleton(TimeProvider.System);

        return services;
    }
}
