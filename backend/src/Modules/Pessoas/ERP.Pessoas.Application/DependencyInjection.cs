using ERP.Pessoas.Application.Alteracao;
using ERP.Pessoas.Application.Cadastro;
using ERP.Pessoas.Application.Consulta;
using ERP.Pessoas.Application.Exclusao;
using ERP.Pessoas.Application.ExclusaoDefinitiva;
using ERP.Pessoas.Application.FotoDaPessoa;
using ERP.Pessoas.Application.Listagem;
using ERP.Pessoas.Application.Restauracao;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Pessoas.Application;

/// <summary>Registro dos serviços da camada Application do módulo Pessoas.</summary>
public static class DependencyInjection
{
    /// <summary>Casos de uso, um por requisição, como o PessoasDbContext que eles usam pelas portas (ADR 0002, seção 3).</summary>
    public static IServiceCollection AddPessoasApplication(this IServiceCollection services)
    {
        services.AddScoped<CadastrarPessoaHandler>();
        services.AddScoped<ListarPessoasHandler>();
        services.AddScoped<ObterPessoaPorIdHandler>();
        services.AddScoped<AlterarPessoaHandler>();
        services.AddScoped<ExcluirPessoaHandler>();
        services.AddScoped<RestaurarPessoaHandler>();
        services.AddScoped<ExcluirPessoaDefinitivamenteHandler>();
        services.AddScoped<ConsultarExclusaoDefinitivaHandler>();
        services.AddScoped<EnviarFotoHandler>();
        services.AddScoped<RemoverFotoHandler>();
        services.AddScoped<ObterFotoHandler>();

        return services;
    }
}
