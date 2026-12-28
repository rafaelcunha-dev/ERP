using ERP.Identidade.Application.Login;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Identidade.Application;

/// <summary>Registro dos serviços da camada Application do módulo Identidade.</summary>
public static class DependencyInjection
{
    /// <summary>Casos de uso, um por requisição, como o IdentidadeDbContext que eles usam pelos repositórios (ADR 0002, seção 3).</summary>
    public static IServiceCollection AddIdentidadeApplication(this IServiceCollection services)
    {
        services.AddScoped<FazerLoginHandler>();

        return services;
    }
}
