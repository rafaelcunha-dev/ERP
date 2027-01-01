using System.Security.Cryptography;
using ERP.Identidade.Application;
using ERP.Identidade.Application.Login;
using ERP.Identidade.Domain;
using ERP.SharedKernel;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;

namespace ERP.Identidade.Infrastructure.Tests;

/// <summary>
/// Login pelo DI real, no banco de teste e sem empresa no contexto (CA-E05-04): prova também o registro do
/// IdentidadeDbContext, dos repositórios, da unidade de trabalho e do relógio (D12 e D14 da atividade 5.6). Teste técnico, sem Trait.
/// </summary>
public class LoginTests(BancoDeTeste banco)
{
    internal const string Senha = "cavalo bateria grampo";

    private static CancellationToken Cancelamento => TestContext.Current.CancellationToken;

    [Fact]
    public async Task O_login_sem_empresa_no_contexto_acha_o_usuario_e_emite_o_token_com_a_empresa_dele()
    {
        await using ServiceProvider provedor = Servicos(banco);
        (Empresa empresa, Usuario usuario) = await GravarAsync(provedor);

        await using AsyncServiceScope escopo = provedor.CreateAsyncScope();
        Result<AcessoConcedidoDto> resultado = await escopo.ServiceProvider.GetRequiredService<FazerLoginHandler>()
            .ExecutarAsync(new FazerLoginCommand(usuario.Email, Senha), Cancelamento);

        Assert.True(resultado.IsSuccess);
        Assert.Equal(empresa.Id.ToString(), new JsonWebToken(resultado.Value.TokenDeAcesso).GetClaim(ClaimsDoToken.Empresa).Value);
        await using var contexto = banco.CriarContexto();
        Assert.True(await contexto.Sessoes.AnyAsync(s => s.UsuarioId == usuario.Id, Cancelamento));
    }

    // Sem ITenantContext registrado: a Identidade fica fora do isolamento (ADR 0005, seção 2). Usado também pelo RenovacaoESaidaTests.
    /// <param name="ajustar">Registro extra depois do da Identidade, como um interceptor de teste (D6 da atividade 5.9).</param>
    internal static ServiceProvider Servicos(BancoDeTeste banco, Action<IServiceCollection>? ajustar = null)
    {
        string connectionString;
        using (var contexto = banco.CriarContexto())
        {
            connectionString = contexto.Database.GetConnectionString()!;
        }

        IConfiguration configuracao = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Erp"] = connectionString,
                ["Identidade:Token:Emissor"] = "erp-teste",
                ["Identidade:Token:Publico"] = "erp-teste-api",
                ["Identidade:Token:Chave"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)),
            })
            .Build();

        IServiceCollection servicos = new ServiceCollection()
            .AddSingleton(configuracao)
            .AddIdentidadeApplication()
            .AddIdentidadeInfrastructure();
        ajustar?.Invoke(servicos);

        return servicos.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
    }

    internal static async Task<(Empresa, Usuario)> GravarAsync(IServiceProvider provedor)
    {
        Empresa empresa = Empresa.Cadastrar(BancoDeTeste.NovoCnpj(), "Empresa de Teste").Value;
        Usuario usuario = Usuario.Cadastrar(
            empresa,
            "Usuário de Teste",
            BancoDeTeste.NovoEmail(),
            provedor.GetRequiredService<IHashDeSenha>().Gerar(Domain.Senha.Criar(Senha).Value)).Value;

        await using AsyncServiceScope escopo = provedor.CreateAsyncScope();
        IServiceProvider servicos = escopo.ServiceProvider;
        servicos.GetRequiredService<Persistence.IdentidadeDbContext>().AddRange(empresa, usuario);
        await servicos.GetRequiredService<IUnitOfWork>().SaveChangesAsync(Cancelamento);
        return (empresa, usuario);
    }
}
