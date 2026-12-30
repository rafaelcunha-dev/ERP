using System.Net;
using System.Net.Http.Headers;
using System.Text;

namespace ERP.Api.Tests;

/// <summary>Coleção que roda sozinha, depois das demais: os registros capturados são só os do teste (CA-439).</summary>
[CollectionDefinition(Nome, DisableParallelization = true)]
public sealed class ColecaoDoRegistroTecnico
{
    public const string Nome = "Registro técnico";
}

/// <summary>
/// RNF-02, registros técnicos: o cadastro aceito e o recusado não gravam nos logs o nome, o CPF nem o e-mail, com os níveis
/// configurados na Api (passo 8a da D12).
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

        Assert.Equal(HttpStatusCode.Created, await CadastrarAsync(token));
        Assert.Equal(HttpStatusCode.BadRequest, await CadastrarAsync(token)); // CPF e e-mail já cadastrados na empresa.

        IReadOnlyCollection<(string Categoria, string Texto)> registros = api.RegistroTecnico.Registros;

        // Controle: a captura recebeu os registros das operações (os comandos do banco, no nível Information).
        Assert.Contains(registros, r => r.Categoria == "Microsoft.EntityFrameworkCore.Database.Command");
        Assert.All(registros, r =>
        {
            foreach (string dado in (string[])["Maria Silva", "12345678909", "123.456.789-09", "maria@exemplo.com"])
            {
                Assert.DoesNotContain(dado, r.Texto, StringComparison.OrdinalIgnoreCase);
            }
        });
    }

    private async Task<HttpStatusCode> CadastrarAsync(string token)
    {
        using HttpRequestMessage requisicao = new(HttpMethod.Post, "/api/pessoas");
        requisicao.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        requisicao.Content = new StringContent(MariaSilva, Encoding.UTF8, "application/json");

        using HttpResponseMessage resposta = await _cliente.SendAsync(requisicao, Cancelamento);
        return resposta.StatusCode;
    }
}
