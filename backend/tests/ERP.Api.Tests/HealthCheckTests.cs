using System.Net;

namespace ERP.Api.Tests;

/// <summary>CA-E02-07: a API iniciada em memória responde ao health check.</summary>
public class HealthCheckTests(ApiDeTeste api)
{
    [Fact]
    public async Task Get_health_retorna_200_com_corpo_Healthy()
    {
        using var client = api.CreateClient();

        using var resposta = await client.GetAsync("/health", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.Equal("Healthy", await resposta.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }
}
