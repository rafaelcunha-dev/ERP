using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace ERP.Api.Tests;

/// <summary>Conversão única das recusas (ADR 0006, seções 1, 3 e 5), pelo EndpointDeRecusas.</summary>
public class RespostasDeErroTests(ApiDeTeste api)
{
    private readonly HttpClient _cliente = api.Cliente(ApiDeTeste.NovaOrigem());

    private static CancellationToken Cancelamento => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_recusa_traz_todos_os_erros_na_ordem_com_o_campo_so_quando_houver()
    {
        using HttpResponseMessage resposta = await _cliente.GetAsync(EndpointDeRecusas.Rota, Cancelamento);

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.Equal("application/problem+json", resposta.Content.Headers.ContentType?.MediaType);
        JsonElement problema = await resposta.Content.ReadFromJsonAsync<JsonElement>(Cancelamento);
        Assert.Equal(400, problema.GetProperty("status").GetInt32());
        Assert.Equal("O CEP é inválido.", problema.GetProperty("title").GetString());
        JsonElement[] erros = [.. problema.GetProperty("erros").EnumerateArray()];
        Assert.Equal(["Teste.Cep", "Teste.LimiteCredito", "Teste.SemCampo"], erros.Select(e => e.GetProperty("codigo").GetString()));
        Assert.Equal("O limite de crédito é inválido.", erros[1].GetProperty("mensagem").GetString());
        Assert.Equal("enderecos[1].cep", erros[0].GetProperty("campo").GetString());
        Assert.Equal("cliente.limiteCredito", erros[1].GetProperty("campo").GetString());
        Assert.False(erros[2].TryGetProperty("campo", out _));
    }

    [Theory]
    [InlineData("Nome", "nome")]
    [InlineData("Uf", "uf")]
    [InlineData("PrazoEntregaDias", "prazoEntregaDias")]
    [InlineData("Contatos[0]", "contatos[0]")]
    [InlineData("Enderecos[12].Cep", "enderecos[12].cep")]
    [InlineData("Cliente.VendedorResponsavelId", "cliente.vendedorResponsavelId")]
    public async Task Cada_parte_do_caminho_segue_a_politica_de_nomes_do_JSON(string field, string campo)
    {
        using HttpResponseMessage resposta = await _cliente.GetAsync(
            $"{EndpointDeRecusas.Rota}/campo?valor={Uri.EscapeDataString(field)}", Cancelamento);

        JsonElement problema = await resposta.Content.ReadFromJsonAsync<JsonElement>(Cancelamento);
        Assert.Equal(campo, Assert.Single(problema.GetProperty("erros").EnumerateArray()).GetProperty("campo").GetString());
    }
}
