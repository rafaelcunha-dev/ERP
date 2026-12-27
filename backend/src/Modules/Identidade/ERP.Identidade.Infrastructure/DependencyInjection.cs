using Microsoft.Extensions.DependencyInjection;

namespace ERP.Identidade.Infrastructure;

/// <summary>Registro dos serviços da camada Infrastructure do módulo Identidade.</summary>
public static class DependencyInjection
{
    /// <summary>Ainda sem serviços: o IdentidadeDbContext chega na atividade 5.5, e o hash de senha e a emissão do token, na 5.6.</summary>
    public static IServiceCollection AddIdentidadeInfrastructure(this IServiceCollection services) => services;
}
