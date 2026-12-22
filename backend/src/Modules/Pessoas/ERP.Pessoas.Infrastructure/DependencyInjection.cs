using Microsoft.Extensions.DependencyInjection;

namespace ERP.Pessoas.Infrastructure;

/// <summary>Registro dos serviços da camada Infrastructure do módulo Pessoas.</summary>
public static class DependencyInjection
{
    /// <summary>Ainda sem serviços: o DbContext, os repositórios e as consultas são registrados a partir da Etapa 04.</summary>
    public static IServiceCollection AddPessoasInfrastructure(this IServiceCollection services) => services;
}
