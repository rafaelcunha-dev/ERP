using System.Threading.RateLimiting;
using ERP.Api.Identidade;
using ERP.Identidade.Application;
using ERP.Identidade.Infrastructure;
using ERP.Pessoas.Application;
using ERP.Pessoas.Infrastructure;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddHealthChecks();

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
    });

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
            RespostasDeErro.Problema(StatusCodes.Status429TooManyRequests, [RespostasDeErro.LimiteDeTentativas]),
            options: null,
            contentType: "application/problem+json",
            cancellationToken);
    };
});

var app = builder.Build();

app.UseHttpsRedirection();

// Explícitos: sem eles, o ASP.NET Core os acrescentaria numa posição que não aparece no código. Políticas no item 4.
app.UseAuthentication();
app.UseAuthorization();

app.UseRateLimiter();

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();
