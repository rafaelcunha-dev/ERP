using Microsoft.Extensions.DependencyInjection;

namespace ERP.Identidade.Application;

/// <summary>Registro dos serviços da camada Application do módulo Identidade.</summary>
public static class DependencyInjection
{
    /// <summary>Ainda sem serviços: os casos de uso e as portas do hash de senha e da emissão do token chegam na atividade 5.6.</summary>
    public static IServiceCollection AddIdentidadeApplication(this IServiceCollection services) => services;
}
