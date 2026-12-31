using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using ERP.Api.Identidade;
using ERP.Api.Tests;
using ERP.Identidade.Application;
using ERP.Identidade.Domain;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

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

    public const string Emissor = "erp-api";
    public const string Publico = "erp-api";

    /// <summary>
    /// Chave de teste, nova a cada execução: os testes não dependem dos user-secrets. Tem 512 bits, acima do mínimo de 256, para
    /// que o teste do HS512 (CA-E05-11) use o mesmo segredo e seja recusado pelo algoritmo, e não pela assinatura.
    /// </summary>
    public string Chave { get; } = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));

    /// <summary>Registros técnicos (logs) da Api, capturados com os níveis da configuração (CA-439).</summary>
    public RegistroTecnicoDeTeste RegistroTecnico { get; } = new();

    /// <summary>Bytes lidos do corpo pela Api, nas requisições com o cabeçalho de contagem (D26 da atividade 6.7).</summary>
    public LeituraDoCorpoDeTeste LeituraDoCorpo { get; } = new();

    /// <summary>Os clientes usam HTTPS (ADR 0008); o teste do CA-442 monta o seu cliente HTTP.</summary>
    public ApiDeTeste() => ClientOptions.BaseAddress = new Uri("https://localhost");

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

    /// <summary>
    /// Token assinado no teste, com horários relativos ao relógio real (D7 da atividade 5.7). Sem argumentos, tem o emissor, o
    /// público, a chave, o algoritmo e o prazo do login, com um usuário e uma empresa novos; algoritmo null monta um token sem
    /// assinatura (alg none), e claims substitui o usuário e a empresa (D11: sem empresa, formato inválido, Guid.Empty ou duas).
    /// </summary>
    public string MontarToken(
        DateTimeOffset? emitidoEm = null,
        TimeSpan? prazo = null,
        string emissor = Emissor,
        string publico = Publico,
        string? algoritmo = SecurityAlgorithms.HmacSha256,
        string? chave = null,
        IDictionary<string, object>? claims = null)
    {
        DateTimeOffset emissao = emitidoEm ?? DateTimeOffset.UtcNow;
        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = emissor,
            Audience = publico,
            IssuedAt = emissao.UtcDateTime,
            NotBefore = emissao.UtcDateTime,
            Expires = (emissao + (prazo ?? TimeSpan.FromMinutes(15))).UtcDateTime,
            Claims = claims ?? new Dictionary<string, object>
            {
                [ClaimsDoToken.Usuario] = Guid.CreateVersion7().ToString(),
                [ClaimsDoToken.Empresa] = Guid.CreateVersion7().ToString(),
            },
            SigningCredentials = algoritmo is null
                ? null
                : new SigningCredentials(new SymmetricSecurityKey(Convert.FromBase64String(chave ?? Chave)), algoritmo),
        });
    }

    /// <summary>Altera uma entidade da Identidade direto no banco, por exemplo para bloquear o usuário depois do login.</summary>
    public async Task AlterarAsync<T>(Guid id, Action<T> alteracao, CancellationToken cancellationToken = default)
        where T : class
    {
        await using AsyncServiceScope escopo = Services.CreateAsyncScope();
        DbContext contexto = Contexto(escopo);
        T entidade = (await contexto.Set<T>().FindAsync([id], cancellationToken))!;
        alteracao(entidade);
        await contexto.SaveChangesAsync(cancellationToken);
    }

    /// <summary>GET com o token no cabeçalho Authorization (D15 da atividade 5.7).</summary>
    public static async Task<HttpResponseMessage> GetComTokenAsync(
        HttpClient cliente, string rota, string token, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(cliente);

        using HttpRequestMessage requisicao = new(HttpMethod.Get, rota);
        requisicao.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await cliente.SendAsync(requisicao, cancellationToken);
    }

    /// <summary>
    /// Rotas de api/pessoas lidas da tabela de rotas da Api (D21 da atividade 6.1), com cada parâmetro trocado pelo id dado; a
    /// rota só de teste (api/teste/pessoas) fica de fora. Um endpoint sem método declarado aceita qualquer um, e o GET o representa.
    /// </summary>
    public IReadOnlyList<(HttpMethod Metodo, string Caminho)> RotasDePessoas(Guid id)
    {
        List<(HttpMethod Metodo, string Caminho)> rotas = [];
        foreach (RouteEndpoint endpoint in Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>())
        {
            string modelo = endpoint.RoutePattern.RawText?.TrimStart('/') ?? "";
            if (modelo != "api/pessoas" && !modelo.StartsWith("api/pessoas/", StringComparison.Ordinal))
            {
                continue;
            }

            string caminho = "/" + string.Join('/', modelo.Split('/').Select(parte => parte.StartsWith('{') ? id.ToString() : parte));
            foreach (string metodo in endpoint.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods ?? ["GET"])
            {
                rotas.Add((new HttpMethod(metodo), caminho));
            }
        }

        return rotas;
    }

    public async ValueTask InitializeAsync()
    {
        await using AsyncServiceScope escopo = Services.CreateAsyncScope();
        DbContext contexto = Contexto(escopo);
        await contexto.Database.EnsureDeletedAsync(); // Resto de uma execução interrompida.
        await contexto.Database.MigrateAsync();

        // O schema pessoas, com o histórico próprio (passo 7a da D12): o banco é o mesmo, e a remoção no fim apaga os dois.
        await ContextoDePessoas(escopo).Database.MigrateAsync();
    }

    public override async ValueTask DisposeAsync()
    {
        await using (AsyncServiceScope escopo = Services.CreateAsyncScope())
        {
            await Contexto(escopo).Database.EnsureDeletedAsync();
        }

        await base.DisposeAsync();
        RegistroTecnico.Dispose();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Erp", ConnectionString);
        builder.UseSetting("Identidade:Token:Emissor", Emissor);
        builder.UseSetting("Identidade:Token:Publico", Publico);
        builder.UseSetting("Identidade:Token:Chave", Chave);

        builder.ConfigureTestServices(services =>
        {
            services.Configure<LimiteDeLogin>(limite => limite.Janela = JanelaDoLimite);
            services.AddSingleton<IStartupFilter, OrigemDeTeste>();
            services.AddSingleton<IStartupFilter>(LeituraDoCorpo);
            services.AddControllers().AddApplicationPart(typeof(EndpointDeTeste).Assembly); // D8 da atividade 5.7.
            services.AddSingleton<ILoggerProvider>(RegistroTecnico);
        });
    }

    // D21: a unidade de trabalho da Identidade é o próprio IdentidadeDbContext (internal); o teste chega a ele como DbContext,
    // tipo público do EF Core, sem InternalsVisibleTo da Infrastructure. Se a unidade de trabalho mudar, a conversão falha aqui.
    private static DbContext Contexto(AsyncServiceScope escopo) =>
        (DbContext)escopo.ServiceProvider.GetRequiredService<IUnitOfWork>();

    // O PessoasDbContext (internal) é a unidade de trabalho de Pessoas, alcançado do mesmo modo que o da Identidade.
    private static DbContext ContextoDePessoas(AsyncServiceScope escopo) =>
        (DbContext)escopo.ServiceProvider.GetRequiredService<ERP.Pessoas.Application.Abstractions.IUnitOfWork>();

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
