using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using ERP.Api;
using ERP.Api.Identidade;
using ERP.BuildingBlocks.Application;
using ERP.Identidade.Application;
using ERP.Identidade.Infrastructure;
using ERP.Pessoas.Application;
using ERP.Pessoas.Infrastructure;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

// D9 da atividade 5.1 e D12 da atividade 5.8: com um comando nos argumentos, a Api executa o caso de uso e encerra, sem o
// servidor HTTP (RF-ID-04). Os argumentos do comando não entram na configuração, e os logs ficam a partir de Warning, para a
// saída mostrar só o resultado.
bool modoComando = ComandosDeAdministracao.Reconhece(args);
var builder = WebApplication.CreateBuilder(modoComando ? [] : args);
if (modoComando)
{
    builder.Logging.AddFilter(category: null, LogLevel.Warning);
}

// ADR 0006, seção 4: as falhas de leitura saem no formato único. Sem as mensagens do System.Text.Json no ModelState, a exceção
// fica guardada e separa o JSON malformado do valor de tipo errado; a mensagem não chega ao cliente, que recebe a da Api.
builder.Services.AddControllers(opcoes =>
    {
        // O corpo sem o tipo JSON fica no ModelState e sai como CorpoInvalido, em vez do 415 do ASP.NET Core. O Single para a Api
        // na partida se uma versão nova deixar de registrar o filtro.
        opcoes.Filters.Remove(opcoes.Filters.OfType<UnsupportedContentTypeFilter>().Single());
    })
    .AddJsonOptions(opcoes =>
    {
        opcoes.AllowInputFormatterExceptionMessages = false;

        // Enums pelo nome da opção, como os parâmetros da listagem (Todas, Ativas); o número é recusado como ValorInvalido, para
        // o contrato ter uma forma só (passo 7a da D12).
        opcoes.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(namingPolicy: null, allowIntegerValues: false));
    })
    .ConfigureApiBehaviorOptions(opcoes => opcoes.InvalidModelStateResponseFactory = RespostasDeErro.LeituraRecusada);
builder.Services.AddHealthChecks();

// Decisão OpenAPI da Etapa 06: o documento descreve as rotas, o token e as recusas; os complementos ficam em DocumentoOpenApi.
builder.Services.AddOpenApi(DocumentoOpenApi.Configurar);

// D13 da atividade 5.7: a empresa dos módulos vem só do token da requisição (ADR 0003, seção 2.2).
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ITenantContext, TenantContextDoToken>();

builder.Services
    .AddIdentidadeApplication()
    .AddIdentidadeInfrastructure()
    .AddPessoasApplication()
    .AddPessoasInfrastructure();

// D4 da atividade 5.7: o JwtBearer recebe os parâmetros registrados pela Identidade, sem ler a configuração do token.
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<TokenValidationParameters>((opcoes, parametros) =>
    {
        opcoes.TokenValidationParameters = parametros;
        opcoes.MapInboundClaims = false; // Os claims ficam com os nomes de ClaimsDoToken (sub e tenant_id).
        opcoes.IncludeErrorDetails = false; // D12: a recusa não revela o motivo no WWW-Authenticate.
    });

// D10 da atividade 5.7: todo endpoint exige token e empresa válida, salvo os declarados anônimos (ADR 0005, seção 4).
AuthorizationPolicy tokenComEmpresa = new AuthorizationPolicyBuilder(JwtBearerDefaults.AuthenticationScheme)
    .RequireAuthenticatedUser()
    .RequireAssertion(contexto => EmpresaDoToken.Ler(contexto.User) is not null)
    .Build();
builder.Services.AddAuthorizationBuilder()
    .SetDefaultPolicy(tokenComEmpresa)
    .SetFallbackPolicy(tokenComEmpresa);

// RNF-ID-01: janela fixa por endereço de origem, sem fila; a recusa sai antes do controller, sem conferir e-mail nem senha.
builder.Services.AddOptions<LimiteDeLogin>();
builder.Services.AddRateLimiter(limitador =>
{
    limitador.AddPolicy(LimiteDeLogin.Politica, contexto => RateLimitPartition.GetFixedWindowLimiter(
        contexto.Connection.RemoteIpAddress?.ToString() ?? "desconhecida",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = LimiteDeLogin.Tentativas,
            Window = contexto.RequestServices.GetRequiredService<IOptions<LimiteDeLogin>>().Value.Janela,
            QueueLimit = 0,
        }));
    limitador.OnRejected = async (rejeicao, cancellationToken) =>
    {
        HttpResponse resposta = rejeicao.HttpContext.Response;
        resposta.StatusCode = StatusCodes.Status429TooManyRequests;
        await resposta.WriteAsJsonAsync(
            RespostasDeErro.Problema(StatusCodes.Status429TooManyRequests, [LimiteDeLogin.ErroExcedido]),
            options: null,
            contentType: "application/problem+json",
            cancellationToken);
    };
});

var app = builder.Build();

if (modoComando)
{
    return await ComandosDeAdministracao.ExecutarAsync(app.Services, args, new TerminalDoConsole(), CancellationToken.None);
}

// ADR 0008: a requisição sem HTTPS é recusada antes da autenticação, do limite de tentativas e dos controllers, sem
// redirecionamento: nenhuma operação é executada e nenhum dado é devolvido (CA-442).
app.Use(async (HttpContext contexto, RequestDelegate proximo) =>
{
    if (contexto.Request.IsHttps)
    {
        await proximo(contexto);
        return;
    }

    contexto.Response.StatusCode = StatusCodes.Status400BadRequest;
    await contexto.Response.WriteAsJsonAsync(
        RespostasDeErro.Problema(StatusCodes.Status400BadRequest, [RespostasDeErro.ConexaoSemHttps]),
        options: null,
        contentType: "application/problem+json",
        contexto.RequestAborted);
});

// Explícitos: sem eles, o ASP.NET Core os acrescentaria numa posição que não aparece no código.
app.UseAuthentication();
app.UseAuthorization();

app.UseRateLimiter();

app.MapControllers();
app.MapHealthChecks("/health").AllowAnonymous(); // Sem token: monitoramento (ponto da 5.6).

// CA-E06-14: o documento (/openapi/v1.json) só existe em desenvolvimento, sem token; fora dele, a rota não é mapeada.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
}

app.Run();
return 0;
