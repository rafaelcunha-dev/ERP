using Microsoft.Extensions.DependencyInjection;

namespace ERP.Identidade.Infrastructure;

/// <summary>Registro dos serviços da camada Infrastructure do módulo Identidade.</summary>
public static class DependencyInjection
{
    /// <summary>Ainda sem serviços: o registro do IdentidadeDbContext, o hash de senha e a emissão do token chegam na atividade 5.6 (D5 da atividade 5.5).</summary>
    public static IServiceCollection AddIdentidadeInfrastructure(this IServiceCollection services) => services;
}
