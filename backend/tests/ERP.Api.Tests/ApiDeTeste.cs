using System.Net;
using System.Security.Cryptography;
using ERP.Api.Identidade;
using ERP.Api.Tests;
using ERP.Identidade.Application;
using ERP.Identidade.Domain;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

[assembly: AssemblyFixture(typeof(ApiDeTeste))]

namespace ERP.Api.Tests;

/// <summary>
/// API em memória sobre o banco ERP_Api_Tests do LocalDB (D21 da atividade 5.6), criado pela migration no início da execução
/// e removido no fim. A janela do limite de login cai para 2 segundos (CA-ID-60), e um cabeçalho de teste define a origem.
/// </summary>
public sealed class ApiDeTeste : WebApplicationFactory<Program>, IAsyncLifetime
{
    /// <summary>Endereço de origem da requisição, só nos testes (RNF-ID-01).</summary>
    public const string CabecalhoDaOrigem = "X-Origem-De-Teste";

    public const string Senha = "cavalo bateria grampo";

    public static readonly TimeSpan JanelaDoLimite = TimeSpan.FromSeconds(2);

    private const string ConnectionString =
        @"Server=(localdb)\MSSQLLocalDB;Database=ERP_Api_Tests;Integrated Security=true;TrustServerCertificate=true";

    /// <summary>Chave de teste, nova a cada execução: os testes não dependem dos user-secrets.</summary>
    public string Chave { get; } = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));

    /// <summary>Origem nova: cada teste tem a sua contagem no limite de login.</summary>
    public static string NovaOrigem() => new IPAddress(RandomNumberGenerator.GetBytes(16)).ToString();

    /// <summary>Cliente HTTP com a origem dada.</summary>
    public HttpClient Cliente(string origem)
    {
        HttpClient cliente = CreateClient();
        cliente.DefaultRequestHeaders.Add(CabecalhoDaOrigem, origem);
        return cliente;
    }

    /// <summary>Empresa e usuário novos no banco de teste, com o hash real da senha.</summary>
    public async Task<(Empresa Empresa, Usuario Usuario)> CadastrarAsync(
        bool empresaSuspensa = false, CancellationToken cancellationToken = default)
    {
        Empresa empresa = Empresa.Cadastrar(RandomNumberGenerator.GetString("0123456789", 14), "Empresa de Teste").Value;
        if (empresaSuspensa)
        {
            empresa.Suspender();
        }

        await using AsyncServiceScope escopo = Services.CreateAsyncScope();
        string hash = escopo.ServiceProvider.GetRequiredService<IHashDeSenha>().Gerar(ERP.Identidade.Domain.Senha.Criar(Senha).Value);
        Usuario usuario = Usuario.Cadastrar(empresa, "Usuário de Teste", $"{Guid.CreateVersion7():N}@teste.com", hash).Value;

        DbContext contexto = Contexto(escopo);
        contexto.AddRange(empresa, usuario);
        await contexto.SaveChangesAsync(cancellationToken);
        return (empresa, usuario);
    }

    public async ValueTask InitializeAsync()
    {
        await using AsyncServiceScope escopo = Services.CreateAsyncScope();
        DbContext contexto = Contexto(escopo);
        await contexto.Database.EnsureDeletedAsync(); // Resto de uma execução interrompida.
        await contexto.Database.MigrateAsync();
    }

    public override async ValueTask DisposeAsync()
    {
        await using (AsyncServiceScope escopo = Services.CreateAsyncScope())
        {
            await Contexto(escopo).Database.EnsureDeletedAsync();
        }

        await base.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Erp", ConnectionString);
        builder.UseSetting("Identidade:Token:Emissor", "erp-api");
        builder.UseSetting("Identidade:Token:Publico", "erp-api");
        builder.UseSetting("Identidade:Token:Chave", Chave);

        builder.ConfigureTestServices(services =>
        {
            services.Configure<LimiteDeLogin>(limite => limite.Janela = JanelaDoLimite);
            services.AddSingleton<IStartupFilter, OrigemDeTeste>();
        });
    }

    // D21: a unidade de trabalho da Identidade é o próprio IdentidadeDbContext (internal); o teste chega a ele como DbContext,
    // tipo público do EF Core, sem InternalsVisibleTo da Infrastructure. Se a unidade de trabalho mudar, a conversão falha aqui.
    private static DbContext Contexto(AsyncServiceScope escopo) =>
        (DbContext)escopo.ServiceProvider.GetRequiredService<IUnitOfWork>();

    /// <summary>Middleware só de teste, antes de todos: a origem vem do cabeçalho, como se fosse o endereço de rede.</summary>
    private sealed class OrigemDeTeste : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use((HttpContext contexto, RequestDelegate proximo) =>
            {
                if (contexto.Request.Headers.TryGetValue(CabecalhoDaOrigem, out var origem))
                {
                    contexto.Connection.RemoteIpAddress = IPAddress.Parse(origem.ToString());
                }

                return proximo(contexto);
            });
            next(app);
        };
    }
}
