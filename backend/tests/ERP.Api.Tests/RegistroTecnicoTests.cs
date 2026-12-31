using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json.Nodes;

namespace ERP.Api.Tests;

/// <summary>Coleção que roda sozinha, depois das demais: os registros capturados são só os do teste (CA-439).</summary>
[CollectionDefinition(Nome, DisableParallelization = true)]
public sealed class ColecaoDoRegistroTecnico
{
    public const string Nome = "Registro técnico";
}

/// <summary>
/// RNF-02, registros técnicos: o cadastro aceito e o recusado não gravam nos logs o nome, o CPF nem o e-mail, com os níveis
/// configurados na Api (passo 8a da D12 da atividade 6.4); a alteração do salário não grava o salário nem os dados pessoais
/// (passo 5b da atividade 6.5).
/// </summary>
[Collection(ColecaoDoRegistroTecnico.Nome)]
public class RegistroTecnicoTests(ApiDeTeste api)
{
    private const string MariaSilva =
        """{"tipo": "Fisica", "nome": "Maria Silva", "documento": "123.456.789-09", "email": "maria@exemplo.com"}""";

    private readonly HttpClient _cliente = api.Cliente(ApiDeTeste.NovaOrigem());

    private static CancellationToken Cancelamento => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("CA", "CA-439")]
    public async Task O_cadastro_aceito_e_o_recusado_nao_gravam_o_nome_o_CPF_nem_o_email_no_registro_tecnico()
    {
        string token = api.MontarToken();
        api.RegistroTecnico.Limpar();

        Assert.Equal(HttpStatusCode.Created, await CadastrarAsync(token, MariaSilva));
        Assert.Equal(HttpStatusCode.BadRequest, await CadastrarAsync(token, MariaSilva)); // CPF e e-mail já cadastrados na empresa.

        AssertSemOsDados("Maria Silva", "12345678909", "123.456.789-09", "maria@exemplo.com");
    }

    [Fact]
    [Trait("CA", "CA-440")]
    public async Task A_alteracao_do_salario_nao_grava_o_salario_nem_os_dados_pessoais_no_registro_tecnico()
    {
        string token = api.MontarToken();
        using HttpResponseMessage cadastro = await EnviarAsync(HttpMethod.Post, "/api/pessoas", token, """
            {
              "tipo": "Fisica", "nome": "Maria Silva", "documento": "123.456.789-09", "email": "maria@exemplo.com",
              "colaborador": {"cargo": "Analista", "salario": 1800.00}
            }
            """);
        Assert.Equal(HttpStatusCode.Created, cadastro.StatusCode);
        JsonNode pessoa = JsonNode.Parse(await cadastro.Content.ReadAsStringAsync(Cancelamento))!;
        api.RegistroTecnico.Limpar();

        pessoa["colaborador"]!["salario"] = 2500.00m;
        using HttpResponseMessage alteracao =
            await EnviarAsync(HttpMethod.Put, $"/api/pessoas/{pessoa["id"]!.GetValue<Guid>()}", token, pessoa.ToJsonString());

        Assert.Equal(HttpStatusCode.OK, alteracao.StatusCode);
        AssertSemOsDados("2500", "2.500,00", "Maria Silva", "12345678909", "123.456.789-09", "maria@exemplo.com");
    }

    // Controle: a captura recebeu os registros das operações (os comandos do banco, no nível Information).
    private void AssertSemOsDados(params string[] dados)
    {
        IReadOnlyCollection<(string Categoria, string Texto)> registros = api.RegistroTecnico.Registros;

        Assert.Contains(registros, r => r.Categoria == "Microsoft.EntityFrameworkCore.Database.Command");
        Assert.All(registros, r =>
        {
            foreach (string dado in dados)
            {
                Assert.DoesNotContain(dado, r.Texto, StringComparison.OrdinalIgnoreCase);
            }
        });
    }

    private async Task<HttpStatusCode> CadastrarAsync(string token, string json)
    {
        using HttpResponseMessage resposta = await EnviarAsync(HttpMethod.Post, "/api/pessoas", token, json);
        return resposta.StatusCode;
    }

    private async Task<HttpResponseMessage> EnviarAsync(HttpMethod metodo, string rota, string token, string json)
    {
        using HttpRequestMessage requisicao = new(metodo, rota);
        requisicao.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        requisicao.Content = new StringContent(json, Encoding.UTF8, "application/json");

        return await _cliente.SendAsync(requisicao, Cancelamento);
    }
}
