using Microsoft.Extensions.DependencyInjection;

namespace ERP.Pessoas.Infrastructure;

/// <summary>Registro dos serviços da camada Infrastructure do módulo Pessoas.</summary>
public static class DependencyInjection
{
    /// <summary>Ainda sem serviços: o registro do DbContext depende do ITenantContext da Etapa 05, e os repositórios e as consultas chegam na Etapa 06.</summary>
    public static IServiceCollection AddPessoasInfrastructure(this IServiceCollection services) => services;
}
