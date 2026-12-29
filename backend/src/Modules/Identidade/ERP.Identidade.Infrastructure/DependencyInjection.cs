using ERP.Identidade.Application;
using ERP.Identidade.Infrastructure.Persistence;
using ERP.Identidade.Infrastructure.Persistence.Repositories;
using ERP.Identidade.Infrastructure.Seguranca;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace ERP.Identidade.Infrastructure;

/// <summary>Registro dos serviços da camada Infrastructure do módulo Identidade.</summary>
public static class DependencyInjection
{
    /// <summary>Connection string única do sistema (ADR 0003; D14 da atividade 5.6).</summary>
    private const string ConnectionString = "Erp";

    /// <summary>Persistência, relógio, hash de senha, tokens e parâmetros de validação do token; a connection string e as opções do token vêm da configuração.</summary>
    public static IServiceCollection AddIdentidadeInfrastructure(this IServiceCollection services)
    {
        services.AddDbContext<IdentidadeDbContext>((provedor, opcoes) => opcoes.UseSqlServer(
            provedor.GetRequiredService<IConfiguration>().GetConnectionString(ConnectionString),
            IdentidadeDbContext.ConfigureSqlServer));
        services.AddScoped<IUnitOfWork>(provedor => provedor.GetRequiredService<IdentidadeDbContext>());
        services.AddScoped<IUsuarioRepository, UsuarioRepository>();
        services.AddScoped<IEmpresaRepository, EmpresaRepository>();
        services.AddScoped<ISessaoRepository, SessaoRepository>();

        // TryAdd: um teste ou outro registro anterior pode trocar o relógio (D12).
        services.TryAddSingleton(TimeProvider.System);

        services.AddSingleton<IHashDeSenha, HashDeSenha>();

        // D5 da atividade 5.7: a Api não inicia com a configuração do token ausente ou inválida.
        services.AddOptions<OpcoesDoToken>().BindConfiguration(OpcoesDoToken.Secao).ValidateOnStart();
        services.AddSingleton<IValidateOptions<OpcoesDoToken>, ValidacaoDasOpcoesDoToken>();
        services.AddSingleton<IEmissorDeTokenDeAcesso, EmissorDeTokenDeAcesso>();

        // D4 da atividade 5.7: a Api entrega estes parâmetros ao JwtBearer; emissão e validação usam as mesmas opções.
        services.AddSingleton(provedor =>
            ParametrosDeValidacaoDoToken.Criar(provedor.GetRequiredService<IOptions<OpcoesDoToken>>().Value));
        services.AddSingleton<IGeradorDeTokenDeRenovacao, GeradorDeTokenDeRenovacao>();

        return services;
    }
}
