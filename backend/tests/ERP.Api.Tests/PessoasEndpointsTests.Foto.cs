using System.Net;
using System.Net.Http.Headers;
using System.Text.Json.Nodes;

namespace ERP.Api.Tests;

/// <summary>
/// Foto da pessoa pela Api (passo 5 da atividade 6.7): as três rotas (D2 e D25), o tipo pelo conteúdo (D6 e D11), o limite de
/// leitura do corpo contado no servidor (D6 e D26), a pessoa excluída (D3), o TESTE-02 nas três rotas e os critérios da RN-08 que
/// a D1 prova também na Api (CA-34, CA-35, CA-36 e CA-465).
/// </summary>
public partial class PessoasEndpointsTests
{
    /// <summary>Recusa do GET da pessoa sem foto, com código diferente do da pessoa não encontrada (D2 e D19).</summary>
    private const string FotoAusente =
        """[{"codigo": "Pessoa.Foto.NaoEncontrada", "mensagem": "A pessoa não tem foto."}]""";

    private const string MensagemDoFormato = "A foto deve ser uma imagem PNG, JPEG ou WEBP.";

    private const string MensagemDoTamanho = "A foto deve ter no máximo 2 MB (2.097.152 bytes).";

    /// <summary>Recusa do envio e da remoção da foto da pessoa excluída (D3 e D13).</summary>
    private const string PessoaExcluida =
        """[{"codigo": "Pessoa.Excluida", "mensagem": "A pessoa está excluída e precisa ser restaurada antes."}]""";

    // Só a assinatura de cada formato (ADR 0007, seção 3) e alguns bytes: o domínio não abre a imagem.
    private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x01, 0x02, 0x03];
    private static readonly byte[] _jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 0x04, 0x05];
    private static readonly byte[] _webp = [.. "RIFF"u8, 0x10, 0x00, 0x00, 0x00, .. "WEBPVP8 "u8];
    private static readonly byte[] _pdf = [.. "%PDF-1.7"u8];

    [Fact]
    [Trait("CA", "CA-34")]
    public async Task A_pessoa_cadastrada_sem_foto_tem_temFoto_falso_e_a_foto_responde_404_da_foto_ausente()
    {
        string token = api.MontarToken();
        Guid id = await CadastrarAsync(token, PessoaJuridicaCliente);

        Assert.False((await ConsultarAsync(token, id))["temFoto"]!.GetValue<bool>());
        await AssertSemFotoAsync(token, id);
    }

    [Fact]
    [Trait("CA", "CA-E06-20")]
    [Trait("CA", "CA-35")]
    public async Task O_envio_a_troca_e_duas_remocoes_respondem_204_e_a_foto_e_o_temFoto_acompanham()
    {
        string token = api.MontarToken();
        Guid id = await CadastrarAsync(token, PessoaJuridicaCliente);

        await EnviarFotoAceitaAsync(token, id, _png);
        await AssertFotoAsync(token, id, _png, "image/png");
        Assert.True((await ConsultarAsync(token, id))["temFoto"]!.GetValue<bool>());

        await EnviarFotoAceitaAsync(token, id, _jpeg, "image/jpeg");
        await AssertFotoAsync(token, id, _jpeg, "image/jpeg");

        await RemoverFotoAceitaAsync(token, id);
        await RemoverFotoAceitaAsync(token, id);
        Assert.False((await ConsultarAsync(token, id))["temFoto"]!.GetValue<bool>());
        await AssertSemFotoAsync(token, id);
    }

    [Fact]
    [Trait("CA", "CA-35")]
    public async Task A_imagem_WEBP_e_aceita_e_lida_com_o_tipo_image_webp()
    {
        string token = api.MontarToken();
        Guid id = await CadastrarAsync(token, PessoaJuridicaCliente);

        await EnviarFotoAceitaAsync(token, id, _webp, "image/webp");

        await AssertFotoAsync(token, id, _webp, "image/webp");
    }

    [Fact]
    [Trait("CA", "CA-E06-21")]
    public async Task O_tipo_guardado_e_o_do_conteudo_com_outro_Content_Type_ou_sem_ele()
    {
        string token = api.MontarToken();
        Guid id = await CadastrarAsync(token, PessoaJuridicaCliente);

        await EnviarFotoAceitaAsync(token, id, _png, "image/jpeg");
        await AssertFotoAsync(token, id, _png, "image/png");

        await EnviarFotoAceitaAsync(token, id, _png, tipo: null);
        await AssertFotoAsync(token, id, _png, "image/png");
    }

    [Fact]
    [Trait("CA", "CA-36")]
    public async Task O_PDF_e_recusado_com_a_recusa_de_formato_e_nada_e_gravado()
    {
        string token = api.MontarToken();
        Guid id = await CadastrarAsync(token, PessoaJuridicaCliente);

        using HttpResponseMessage resposta = await EnviarFotoAsync(token, id, _pdf, "application/pdf");

        await AssertRecusaDaFotoAsync(resposta, ("Foto.Formato", MensagemDoFormato));
        await AssertSemFotoAsync(token, id);
    }

    [Fact]
    [Trait("CA", "CA-465")]
    public async Task O_PNG_com_2_097_153_bytes_e_recusado_com_a_recusa_de_tamanho_e_nada_e_gravado()
    {
        string token = api.MontarToken();
        Guid id = await CadastrarAsync(token, PessoaJuridicaCliente);

        using HttpResponseMessage resposta = await EnviarFotoAsync(token, id, Png(2_097_153));

        await AssertRecusaDaFotoAsync(resposta, ("Foto.Tamanho", MensagemDoTamanho));
        await AssertSemFotoAsync(token, id);
    }

    [Fact]
    [Trait("CA", "CA-E06-22")]
    public async Task O_corpo_de_10_MB_e_lido_so_ate_um_byte_alem_do_limite_e_recusado_pelo_tamanho()
    {
        string token = api.MontarToken();
        Guid id = await CadastrarAsync(token, PessoaJuridicaCliente);
        string contagem = Guid.CreateVersion7().ToString();

        using HttpResponseMessage resposta = await EnviarFotoAsync(token, id, Png(10 * 1024 * 1024), contagem: contagem);

        await AssertRecusaDaFotoAsync(resposta, ("Foto.Tamanho", MensagemDoTamanho));
        Assert.Equal(2_097_153, api.LeituraDoCorpo.BytesLidos(contagem));
        await AssertSemFotoAsync(token, id);
    }

    [Fact]
    [Trait("CA", "CA-E06-22")]
    public async Task O_corpo_vazio_e_recusado_com_a_recusa_de_formato()
    {
        string token = api.MontarToken();
        Guid id = await CadastrarAsync(token, PessoaJuridicaCliente);

        using HttpResponseMessage resposta = await EnviarFotoAsync(token, id, [], tipo: null);

        await AssertRecusaDaFotoAsync(resposta, ("Foto.Formato", MensagemDoFormato));
        await AssertSemFotoAsync(token, id);
    }

    [Fact]
    [Trait("CA", "CA-E06-23")]
    public async Task A_foto_da_pessoa_excluida_e_lida_mas_nao_e_trocada_nem_removida()
    {
        string token = api.MontarToken();
        Guid id = await CadastrarAsync(token, PessoaJuridicaCliente);
        await EnviarFotoAceitaAsync(token, id, _png);
        await ExcluirAsync(token, id);

        await AssertFotoAsync(token, id, _png, "image/png");

        using (HttpResponseMessage envio = await EnviarFotoAsync(token, id, _jpeg, "image/jpeg"))
        {
            AssertErros(envio.StatusCode, await CorpoAsync(envio), HttpStatusCode.BadRequest, PessoaExcluida);
        }

        using (HttpResponseMessage remocao = await EnviarAsync(HttpMethod.Delete, RotaDaFoto(id), token))
        {
            AssertErros(remocao.StatusCode, await CorpoAsync(remocao), HttpStatusCode.BadRequest, PessoaExcluida);
        }

        await AssertFotoAsync(token, id, _png, "image/png");
    }

    // TESTE-02: a foto pedida com o token de outra empresa recebe o 404 da inexistente, e a foto continua a mesma na sua empresa.
    [Theory]
    [InlineData("PUT", false)]
    [InlineData("PUT", true)]
    [InlineData("GET", false)]
    [InlineData("GET", true)]
    [InlineData("DELETE", false)]
    [InlineData("DELETE", true)]
    public async Task A_foto_da_pessoa_de_outra_empresa_e_recusada_como_a_inexistente_e_continua_a_mesma(
        string metodo, bool excluida)
    {
        string tokenDaOutraEmpresa = api.MontarToken();
        Guid id = await CadastrarAsync(tokenDaOutraEmpresa, PessoaJuridicaCliente);
        await EnviarFotoAceitaAsync(tokenDaOutraEmpresa, id, _png);
        if (excluida)
        {
            await ExcluirAsync(tokenDaOutraEmpresa, id);
        }

        using HttpResponseMessage resposta = await PedirFotoAsync(new HttpMethod(metodo), api.MontarToken(), id);

        await AssertNaoEncontradaAsync(resposta);
        await AssertFotoAsync(tokenDaOutraEmpresa, id, _png, "image/png");
    }

    [Theory]
    [InlineData("PUT")]
    [InlineData("GET")]
    [InlineData("DELETE")]
    public async Task A_foto_da_pessoa_que_nao_existe_e_recusada_como_nao_encontrada(string metodo)
    {
        using HttpResponseMessage resposta = await PedirFotoAsync(new HttpMethod(metodo), api.MontarToken(), Guid.CreateVersion7());

        await AssertNaoEncontradaAsync(resposta);
    }

    private static string RotaDaFoto(Guid id) => $"{Rota}/{id}/foto";

    // PNG do tamanho dado: a assinatura e zeros.
    private static byte[] Png(int tamanho)
    {
        byte[] bytes = new byte[tamanho];
        _png.CopyTo(bytes, 0);
        return bytes;
    }

    // Bytes no corpo, com o Content-Type dado (null: sem Content-Type) e, se pedido, a contagem da leitura no servidor (D26).
    private async Task<HttpResponseMessage> EnviarFotoAsync(
        string token, Guid id, byte[] conteudo, string? tipo = "image/png", string? contagem = null)
    {
        using HttpRequestMessage requisicao = new(HttpMethod.Put, RotaDaFoto(id));
        requisicao.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (contagem is not null)
        {
            requisicao.Headers.Add(LeituraDoCorpoDeTeste.Cabecalho, contagem);
        }

        requisicao.Content = new ByteArrayContent(conteudo);
        if (tipo is not null)
        {
            requisicao.Content.Headers.ContentType = new MediaTypeHeaderValue(tipo);
        }

        return await _cliente.SendAsync(requisicao, Cancelamento);
    }

    private async Task EnviarFotoAceitaAsync(string token, Guid id, byte[] conteudo, string? tipo = "image/png")
    {
        using HttpResponseMessage resposta = await EnviarFotoAsync(token, id, conteudo, tipo);

        Assert.Equal(HttpStatusCode.NoContent, resposta.StatusCode);
    }

    private async Task RemoverFotoAceitaAsync(string token, Guid id)
    {
        using HttpResponseMessage resposta = await EnviarAsync(HttpMethod.Delete, RotaDaFoto(id), token);

        Assert.Equal(HttpStatusCode.NoContent, resposta.StatusCode);
    }

    // O PUT leva uma imagem válida: a recusa vem da pessoa, e não do conteúdo.
    private async Task<HttpResponseMessage> PedirFotoAsync(HttpMethod metodo, string token, Guid id) =>
        metodo == HttpMethod.Put
            ? await EnviarFotoAsync(token, id, _jpeg, "image/jpeg")
            : await EnviarAsync(metodo, RotaDaFoto(id), token);

    private async Task AssertFotoAsync(string token, Guid id, byte[] esperada, string tipo)
    {
        using HttpResponseMessage resposta = await EnviarAsync(HttpMethod.Get, RotaDaFoto(id), token);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.Equal(tipo, resposta.Content.Headers.ContentType?.MediaType);
        Assert.Equal(esperada, await resposta.Content.ReadAsByteArrayAsync(Cancelamento));
    }

    private async Task AssertSemFotoAsync(string token, Guid id)
    {
        using HttpResponseMessage resposta = await EnviarAsync(HttpMethod.Get, RotaDaFoto(id), token);

        AssertErros(resposta.StatusCode, await CorpoAsync(resposta), HttpStatusCode.NotFound, FotoAusente);
    }

    // Recusa da RN-08 no formato do ADR 0006: 400, application/problem+json, o title com a primeira mensagem e sem campo (D10).
    private static async Task AssertRecusaDaFotoAsync(HttpResponseMessage resposta, (string Codigo, string Mensagem) erro)
    {
        JsonNode corpo = await CorpoAsync(resposta);

        AssertErros(resposta.StatusCode, corpo, HttpStatusCode.BadRequest,
            new JsonArray(new JsonObject { ["codigo"] = erro.Codigo, ["mensagem"] = erro.Mensagem }).ToJsonString());
        Assert.Equal("application/problem+json", resposta.Content.Headers.ContentType?.MediaType);
        Assert.Equal(erro.Mensagem, corpo["title"]!.GetValue<string>());
    }
}
