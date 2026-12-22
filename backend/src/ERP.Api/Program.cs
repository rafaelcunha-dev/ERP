using ERP.Pessoas.Application;
using ERP.Pessoas.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddHealthChecks();

builder.Services
    .AddPessoasApplication()
    .AddPessoasInfrastructure();

var app = builder.Build();

app.UseHttpsRedirection();

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();
