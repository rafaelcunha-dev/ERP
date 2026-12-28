using ERP.Identidade.Application;
using ERP.Identidade.Infrastructure.Seguranca;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Identidade.Infrastructure;

/// <summary>Registro dos serviços da camada Infrastructure do módulo Identidade.</summary>
public static class DependencyInjection
{
    /// <summary>Hash de senha; o registro do IdentidadeDbContext e a emissão do token chegam nos próximos itens da atividade 5.6.</summary>
    public static IServiceCollection AddIdentidadeInfrastructure(this IServiceCollection services)
    {
        services.AddSingleton<IHashDeSenha, HashDeSenha>();
        return services;
    }
}
