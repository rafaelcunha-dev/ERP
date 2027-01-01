using System.Net.Http.Headers;
using System.Security.Cryptography;
using ERP.Api.Pessoas;
using ERP.Identidade.Application;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace ERP.Desempenho;

/// <summary>
/// Api em memória sobre o banco dedicado ERP_Desempenho do .\SQLEXPRESS (D19 da atividade 6.1; D16 a D18 da atividade 6.10), sem a
/// rede (RNF-04). O tipo da fábrica é o PessoasController, público, porque o Program é internal e o InternalsVisibleTo é só dos
/// projetos de teste (ADR 0002, seção 2; D6): a fábrica usa o tipo apenas para achar o assembly da Api.
/// </summary>
internal sealed class ApiEmMemoria : WebApplicationFactory<PessoasController>
{
    private const string ConnectionString =
        @"Server=.\SQLEXPRESS;Database=ERP_Desempenho;Integrated Security=true;TrustServerCertificate=true";

    private const string Emissor = "erp-api";
    private const string Publico = "erp-api";

    // Chave nova a cada execução, de 256 bits: o executor assina os próprios tokens, sem os user-secrets.
    private readonly string _chave = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));

    /// <summary>Os clientes usam HTTPS (ADR 0008).</summary>
    public ApiEmMemoria()
    {
        // Raiz de conteúdo na saída do executor, que tem o appsettings.json da Api: sem ela, a fábrica monta a pasta pela solução
        // (backend\ERP.Api, que não existe) quando o dotnet run parte de outra pasta que não a de saída.
        Environment.SetEnvironmentVariable("ASPNETCORE_TEST_CONTENTROOT_ERP_API", AppContext.BaseDirectory);
        ClientOptions.BaseAddress = new Uri("https://localhost");
    }

    /// <summary>O PessoasDbContext (internal), alcançado pela unidade de trabalho, como nos testes da Api.</summary>
    public static DbContext ContextoDePessoas(AsyncServiceScope escopo) =>
        (DbContext)escopo.ServiceProvider.GetRequiredService<ERP.Pessoas.Application.Abstractions.IUnitOfWork>();

    /// <summary>Apaga e recria o banco dedicado pelas migrations dos dois schemas, como os testes da Api.</summary>
    public async Task RecriarBancoAsync(CancellationToken cancellationToken)
    {
        await using AsyncServiceScope escopo = Services.CreateAsyncScope();
        DbContext identidade = (DbContext)escopo.ServiceProvider.GetRequiredService<IUnitOfWork>();
        _ = await identidade.Database.EnsureDeletedAsync(cancellationToken);
        await identidade.Database.MigrateAsync(cancellationToken);
        await ContextoDePessoas(escopo).Database.MigrateAsync(cancellationToken);
    }

    /// <summary>Requisição com um token novo da empresa, com o prazo do login, como o de um usuário dela.</summary>
    public HttpRequestMessage Requisicao(HttpMethod metodo, string rota, Guid empresa)
    {
        DateTime agora = DateTime.UtcNow;
        string token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = Emissor,
            Audience = Publico,
            IssuedAt = agora,
            NotBefore = agora,
            Expires = agora.AddMinutes(15),
            Claims = new Dictionary<string, object>
            {
                [ClaimsDoToken.Usuario] = Guid.CreateVersion7().ToString(),
                [ClaimsDoToken.Empresa] = empresa.ToString(),
            },
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Convert.FromBase64String(_chave)), SecurityAlgorithms.HmacSha256),
        });

        HttpRequestMessage requisicao = new(metodo, rota);
        requisicao.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return requisicao;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        _ = builder.UseEnvironment("Production");
        _ = builder.UseSetting("ConnectionStrings:Erp", ConnectionString);
        _ = builder.UseSetting("Identidade:Token:Chave", _chave);

        // Registros técnicos só a partir de aviso: a escrita de cada comando SQL no console ficaria dentro do tempo medido (D18).
        _ = builder.UseSetting("Logging:LogLevel:Default", "Warning");
    }
}
