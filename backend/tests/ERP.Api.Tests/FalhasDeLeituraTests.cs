using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace ERP.Api.Tests;

/// <summary>
/// Falhas de leitura da requisição no formato único (ADR 0006, seção 4), pelo EndpointDeRecusas: o que não pôde ser lido não
/// chega ao endpoint. Testes técnicos, sem Trait; os critérios do cadastro são provados pelo endpoint de cadastro.
/// </summary>
public class FalhasDeLeituraTests(ApiDeTeste api)
{
    private const string RotaDaLeitura = $"{EndpointDeRecusas.Rota}/leitura";

    private readonly HttpClient _cliente = api.Cliente(ApiDeTeste.NovaOrigem());

    private static CancellationToken Cancelamento => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("""{"nome": "Ana",""")]
    [InlineData("""{"nome": "Ana""")] // Malformado dentro de um valor: o caminho $.nome não vira campo.
    [InlineData("[1]")]
    public async Task O_corpo_ausente_ou_que_nao_e_um_objeto_JSON_responde_400_sem_campo(string corpo)
    {
        using HttpResponseMessage resposta = await PostarAsync(corpo);

        JsonElement erro = await ErroUnicoAsync(resposta);
        Assert.Equal("Requisicao.CorpoInvalido", erro.GetProperty("codigo").GetString());
        Assert.Equal("O corpo da requisição está ausente ou não é um JSON válido.", erro.GetProperty("mensagem").GetString());
        Assert.False(erro.TryGetProperty("campo", out _));
    }

    [Theory]
    [InlineData("text/plain", """{"nome": "Ana"}""")]
    [InlineData("application/xml", "<pessoa />")]
    [InlineData(null, """{"nome": "Ana"}""")]
    [InlineData(null, "")]
    public async Task O_corpo_sem_o_tipo_JSON_responde_400_sem_campo(string? tipo, string corpo)
    {
        using ByteArrayContent conteudo = new(Encoding.UTF8.GetBytes(corpo));
        if (tipo is not null)
        {
            conteudo.Headers.ContentType = new MediaTypeHeaderValue(tipo);
        }

        using HttpResponseMessage resposta = await _cliente.PostAsync(RotaDaLeitura, conteudo, Cancelamento);

        JsonElement erro = await ErroUnicoAsync(resposta);
        Assert.Equal("Requisicao.CorpoInvalido", erro.GetProperty("codigo").GetString());
        Assert.False(erro.TryGetProperty("campo", out _));
    }

    [Theory]
    [InlineData("""{"prazoEntregaDias": 2.5}""", "prazoEntregaDias")]
    [InlineData("""{"prazoEntregaDias": 2147483648}""", "prazoEntregaDias")]
    [InlineData("""{"dataAdmissao": "2026-02-30"}""", "dataAdmissao")]
    [InlineData("""{"dataAdmissao": "30/02/2026"}""", "dataAdmissao")]
    [InlineData("""{"enderecos": [{"cep": "01001000"}, {"numero": "x"}]}""", "enderecos[1].numero")]
    [InlineData("""{"PrazoEntregaDias": 2.5}""", "prazoEntregaDias")] // O campo segue o contrato, e não a caixa enviada.
    public async Task O_valor_que_o_tipo_nao_representa_responde_400_com_o_campo(string corpo, string campo)
    {
        using HttpResponseMessage resposta = await PostarAsync(corpo);

        JsonElement erro = await ErroUnicoAsync(resposta);
        Assert.Equal("Requisicao.ValorInvalido", erro.GetProperty("codigo").GetString());
        Assert.Equal("O valor informado não é válido para este campo.", erro.GetProperty("mensagem").GetString());
        Assert.Equal(campo, erro.GetProperty("campo").GetString());
    }

    [Fact]
    public async Task O_corpo_lido_chega_ao_endpoint()
    {
        using HttpResponseMessage resposta = await PostarAsync("""{"prazoEntregaDias": 2147483647}""");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
    }

    [Fact]
    public async Task O_valor_invalido_fora_do_corpo_responde_400_com_o_nome_do_parametro()
    {
        using HttpResponseMessage resposta = await _cliente.GetAsync($"{EndpointDeRecusas.Rota}/pagina?pagina=abc", Cancelamento);

        JsonElement erro = await ErroUnicoAsync(resposta);
        Assert.Equal("Requisicao.ValorInvalido", erro.GetProperty("codigo").GetString());
        Assert.Equal("pagina", erro.GetProperty("campo").GetString());
    }

    private async Task<HttpResponseMessage> PostarAsync(string corpo)
    {
        using StringContent conteudo = new(corpo, Encoding.UTF8, "application/json");
        return await _cliente.PostAsync(RotaDaLeitura, conteudo, Cancelamento);
    }

    // Formato da seção 1 do ADR 0006, com um erro só, e não o ValidationProblemDetails (sem a extensão errors).
    private static async Task<JsonElement> ErroUnicoAsync(HttpResponseMessage resposta)
    {
        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.Equal("application/problem+json", resposta.Content.Headers.ContentType?.MediaType);
        JsonElement problema = await resposta.Content.ReadFromJsonAsync<JsonElement>(Cancelamento);
        Assert.Equal(400, problema.GetProperty("status").GetInt32());
        Assert.False(problema.TryGetProperty("errors", out _));
        JsonElement erro = Assert.Single(problema.GetProperty("erros").EnumerateArray());
        Assert.Equal(erro.GetProperty("mensagem").GetString(), problema.GetProperty("title").GetString());
        return erro;
    }
}
