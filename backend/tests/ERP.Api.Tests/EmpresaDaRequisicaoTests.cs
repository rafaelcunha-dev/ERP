using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using ERP.Api.Identidade;
using ERP.Identidade.Application;
using ERP.Identidade.Domain;
using Microsoft.AspNetCore.Http;

namespace ERP.Api.Tests;

/// <summary>
/// Empresa do token na requisição (CA-E05-13; D13 e D14 da atividade 5.7): o ITenantContext traz a empresa do token, e o
/// PessoasDbContext da mesma requisição filtra por ela, com o histórico das migrations no schema pessoas. Teste técnico, sem
/// Trait. Também o TenantContextDoToken sem servidor.
/// </summary>
public class EmpresaDaRequisicaoTests(ApiDeTeste api)
{
    private const string RotaDaEmpresa = $"/{EndpointDeTeste.Rota}/empresa";

    private static CancellationToken Cancelamento => TestContext.Current.CancellationToken;

    private readonly HttpClient _cliente = api.Cliente(ApiDeTeste.NovaOrigem());

    [Fact]
    public async Task Cada_requisicao_entrega_ao_PessoasDbContext_a_empresa_do_proprio_token()
    {
        (Empresa empresaA, string tokenA) = await EntrarComUsuarioNovoAsync();
        (Empresa empresaB, string tokenB) = await EntrarComUsuarioNovoAsync();

        EndpointDeTeste.EmpresaDaRequisicao requisicaoA = await LerEmpresaAsync(tokenA);
        EndpointDeTeste.EmpresaDaRequisicao requisicaoB = await LerEmpresaAsync(tokenB);

        AssertEmpresa(requisicaoA, empresa: empresaA.Id, outra: empresaB.Id);
        AssertEmpresa(requisicaoB, empresa: empresaB.Id, outra: empresaA.Id);
    }

    [Fact]
    public void Sem_requisicao_nao_ha_empresa() =>
        Assert.Null(new TenantContextDoToken(new HttpContextAccessor()).TenantId);

    [Theory]
    [InlineData("formato inválido")]
    [InlineData("Guid.Empty")]
    [InlineData("duas empresas")]
    public void Sem_uma_empresa_valida_nao_ha_empresa(string caso)
    {
        string[] valores = caso switch
        {
            "formato inválido" => ["empresa-a"],
            "Guid.Empty" => [Guid.Empty.ToString()],
            "duas empresas" => [Guid.CreateVersion7().ToString(), Guid.CreateVersion7().ToString()],
            _ => throw new ArgumentOutOfRangeException(nameof(caso), caso, null),
        };

        Assert.Null(TenantContextCom(valores).TenantId);
    }

    [Fact]
    public void Com_uma_empresa_valida_a_empresa_e_a_do_token()
    {
        Guid empresa = Guid.CreateVersion7();

        Assert.Equal(empresa, TenantContextCom([empresa.ToString()]).TenantId);
    }

    private static void AssertEmpresa(EndpointDeTeste.EmpresaDaRequisicao requisicao, Guid empresa, Guid outra)
    {
        Assert.Equal(empresa, requisicao.Empresa);
        Assert.Contains(empresa.ToString(), requisicao.ConsultaDePessoas, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(outra.ToString(), requisicao.ConsultaDePessoas, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("[pessoas].[__EFMigrationsHistory]", requisicao.HistoricoDasMigrations, StringComparison.Ordinal);
    }

    private static TenantContextDoToken TenantContextCom(string[] empresas)
    {
        ClaimsIdentity identidade = new([.. empresas.Select(e => new Claim(ClaimsDoToken.Empresa, e))], "teste");
        return new TenantContextDoToken(new HttpContextAccessor { HttpContext = new DefaultHttpContext { User = new(identidade) } });
    }

    private async Task<EndpointDeTeste.EmpresaDaRequisicao> LerEmpresaAsync(string token)
    {
        using HttpResponseMessage resposta = await ApiDeTeste.GetComTokenAsync(_cliente, RotaDaEmpresa, token, Cancelamento);
        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        return (await resposta.Content.ReadFromJsonAsync<EndpointDeTeste.EmpresaDaRequisicao>(JsonSerializerOptions.Web, Cancelamento))!;
    }

    private async Task<(Empresa Empresa, string TokenDeAcesso)> EntrarComUsuarioNovoAsync()
    {
        (Empresa empresa, Usuario usuario) = await api.CadastrarAsync(cancellationToken: Cancelamento);
        using HttpResponseMessage resposta = await _cliente.PostAsJsonAsync(
            "/api/identidade/login", new { email = usuario.Email, senha = ApiDeTeste.Senha }, Cancelamento);
        resposta.EnsureSuccessStatusCode();
        AcessoConcedidoResponse acesso =
            (await resposta.Content.ReadFromJsonAsync<AcessoConcedidoResponse>(JsonSerializerOptions.Web, Cancelamento))!;
        return (empresa, acesso.TokenDeAcesso);
    }
}
