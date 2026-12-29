using ERP.Identidade.Application.Empresas;
using ERP.Identidade.Application.Login;
using ERP.Identidade.Application.Renovacao;
using ERP.Identidade.Application.Saida;
using ERP.Identidade.Application.Usuarios;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Identidade.Application;

/// <summary>Registro dos serviços da camada Application do módulo Identidade.</summary>
public static class DependencyInjection
{
    /// <summary>Casos de uso, um por requisição, como o IdentidadeDbContext que eles usam pelos repositórios (ADR 0002, seção 3).</summary>
    public static IServiceCollection AddIdentidadeApplication(this IServiceCollection services)
    {
        services.AddScoped<FazerLoginHandler>();
        services.AddScoped<RenovarSessaoHandler>();
        services.AddScoped<SairHandler>();

        // D5 da atividade 5.8: casos de uso dos comandos de administração da empresa.
        services.AddScoped<CadastrarEmpresaHandler>();
        services.AddScoped<SuspenderEmpresaHandler>();
        services.AddScoped<ReativarEmpresaHandler>();
        services.AddScoped<CancelarEmpresaHandler>();

        // D7 da atividade 5.8: casos de uso dos comandos de administração do usuário.
        services.AddScoped<CadastrarUsuarioHandler>();
        services.AddScoped<BloquearUsuarioHandler>();
        services.AddScoped<DesbloquearUsuarioHandler>();
        services.AddScoped<RedefinirSenhaHandler>();

        return services;
    }
}
