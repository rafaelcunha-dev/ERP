using System.Threading.RateLimiting;
using ERP.Api.Identidade;
using ERP.Identidade.Application;
using ERP.Identidade.Infrastructure;
using ERP.Pessoas.Application;
using ERP.Pessoas.Infrastructure;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddHealthChecks();

builder.Services
    .AddIdentidadeApplication()
    .AddIdentidadeInfrastructure()
    .AddPessoasApplication()
    .AddPessoasInfrastructure();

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

app.UseRateLimiter();

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();
