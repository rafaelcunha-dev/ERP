using ERP.Identidade.Application;
using ERP.Identidade.Infrastructure.Seguranca;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Identidade.Infrastructure;

/// <summary>Registro dos serviços da camada Infrastructure do módulo Identidade.</summary>
public static class DependencyInjection
{
    /// <summary>Hash de senha e tokens; o registro do IdentidadeDbContext chega no caso de uso do login (atividade 5.6).</summary>
    public static IServiceCollection AddIdentidadeInfrastructure(this IServiceCollection services)
    {
        services.AddSingleton<IHashDeSenha, HashDeSenha>();

        services.AddOptions<OpcoesDoToken>().BindConfiguration(OpcoesDoToken.Secao);
        services.AddSingleton<IEmissorDeTokenDeAcesso, EmissorDeTokenDeAcesso>();
        services.AddSingleton<IGeradorDeTokenDeRenovacao, GeradorDeTokenDeRenovacao>();

        return services;
    }
}
