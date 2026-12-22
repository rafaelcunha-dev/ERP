using Microsoft.Extensions.DependencyInjection;

namespace ERP.Pessoas.Application;

/// <summary>Registro dos serviços da camada Application do módulo Pessoas.</summary>
public static class DependencyInjection
{
    /// <summary>Ainda sem serviços: os handlers são registrados a partir da Etapa 06.</summary>
    public static IServiceCollection AddPessoasApplication(this IServiceCollection services) => services;
}
