using System.Text.Json;
using System.Text.RegularExpressions;
using System.Text.Json.Serialization;
using ERP.SharedKernel;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace ERP.Api;

/// <summary>
/// Conversão única das recusas em ProblemDetails, para todos os módulos (ADR 0006, seções 1 a 5): o código HTTP vem do tipo do
/// primeiro erro, o title é a primeira mensagem, e a extensão erros traz todos, com o campo quando houver.
/// </summary>
internal static partial class RespostasDeErro
{
    /// <summary>Corpo ausente, sem o tipo JSON, JSON malformado ou que não é um objeto (ADR 0006, seção 4).</summary>
    internal static Error CorpoInvalido { get; } =
        new("Requisicao.CorpoInvalido", "O corpo da requisição está ausente ou não é um JSON válido.");

    /// <summary>Requisição por conexão sem criptografia, recusada antes da autenticação (ADR 0008).</summary>
    internal static Error ConexaoSemHttps { get; } =
        new("Requisicao.ConexaoSemHttps", "A requisição precisa usar uma conexão criptografada (HTTPS).");

    /// <summary>Renovação ou saída sem o cabeçalho contra CSRF, recusada antes de o cookie ser lido (ADR 0009, seção 3).</summary>
    internal static Error CabecalhoDeSessaoAusente { get; } =
        new("Requisicao.CabecalhoDeSessaoAusente", "A requisição precisa do cabeçalho X-ERP-Sessao.");

    public static ObjectResult Recusa(IReadOnlyList<Error> erros)
    {
        ArgumentNullException.ThrowIfNull(erros);

        ProblemDetails problema = Problema(Status(erros[0]), erros);
        return new ObjectResult(problema) { StatusCode = problema.Status, ContentTypes = { "application/problem+json" } };
    }

    /// <summary>
    /// Falhas de leitura da requisição, no lugar do ValidationProblemDetails, sem chamar o caso de uso (ADR 0006, seção 4). O
    /// System.Text.Json para no primeiro valor que não consegue ler: a recusa do corpo traz um erro só.
    /// </summary>
    public static ObjectResult LeituraRecusada(ActionContext contexto)
    {
        ArgumentNullException.ThrowIfNull(contexto);

        KeyValuePair<string, ModelStateEntry?>[] falhas = [.. contexto.ModelState.Where(e => e.Value?.Errors.Count > 0)];

        // O corpo que não pôde ser lido também deixa "The x field is required." no nome do parâmetro: só a falha do corpo conta.
        Error? doCorpo = falhas
            .SelectMany(e => e.Value!.Errors.Select(erro => (Chave: e.Key, erro.Exception)))
            .Where(f => f.Chave.Length == 0 || f.Exception is JsonException)
            .Select(f => ErroDoCorpo(f.Exception as JsonException))
            .FirstOrDefault();

        return Recusa(doCorpo is not null ? [doCorpo] : [.. falhas.Select(e => ValorInvalido(e.Key))]);
    }

    /// <summary>Valor que o tipo do campo não representa, como 2,5 num inteiro ou 30/02/2026 (ADR 0006, seção 4).</summary>
    internal static Error ValorInvalido(string campo) =>
        new("Requisicao.ValorInvalido", "O valor informado não é válido para este campo.", ErrorType.Validation, campo);

    /// <summary>Campo obrigatório ausente no contrato, com o caminho do que faltou (ADR 0006, seção 4; D19 da atividade 6.5).</summary>
    internal static Error CampoObrigatorio(string campo) =>
        new("Requisicao.CampoObrigatorio", "O campo é obrigatório.", ErrorType.Validation, campo);

    public static ProblemDetails Problema(int status, IReadOnlyList<Error> erros) => new()
    {
        Status = status,
        Title = erros[0].Message,
        Extensions = { ["erros"] = erros.Select(e => new ErroDaResposta(e.Code, e.Message, Campo(e.Field))).ToArray() },
    };

    // Sem JsonException: corpo ausente ou sem o tipo JSON (chave vazia). Campo required ausente: o caminho do que faltou. Exceção
    // do leitor (JsonReaderException, interna) ou caminho na raiz: JSON malformado ou que não é um objeto. Nos demais, o caminho
    // do valor recusado: $.enderecos[1].numero → enderecos[1].numero.
    private static Error ErroDoCorpo(JsonException? excecao) =>
        CampoAusente(excecao) is { } campo ? CampoObrigatorio(campo)
        : excecao is null || excecao.InnerException is JsonException || excecao.Path is null or "$" ? CorpoInvalido
        : ValorInvalido(excecao.Path[2..]);

    // A ausência de um campo required só traz o nome na mensagem, em inglês e sem tradução no .NET (D19 da atividade 6.5); o
    // teste do CA-E06-03 avisa se uma versão nova mudar o texto. $ e versao → versao; $.cliente e limiteCredito →
    // cliente.limiteCredito; $.enderecos[0] e id → enderecos[0].id.
    private static string? CampoAusente(JsonException? excecao) =>
        excecao is { Path: { } caminho } && CampoAusenteNaMensagem().Match(excecao.Message) is { Success: true } achado
            ? caminho == "$" ? achado.Groups[1].Value : $"{caminho[2..]}.{achado.Groups[1].Value}"
            : null;

    [GeneratedRegex("missing required properties including: '([^']+)'", RegexOptions.CultureInvariant)]
    private static partial Regex CampoAusenteNaMensagem();

    private static int Status(Error erro) => erro.Type switch
    {
        ErrorType.Validation => StatusCodes.Status400BadRequest,
        ErrorType.NotFound => StatusCodes.Status404NotFound,
        ErrorType.Conflict => StatusCodes.Status409Conflict,
        ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
        ErrorType.Forbidden => StatusCodes.Status403Forbidden,
        _ => throw new InvalidOperationException($"O tipo {erro.Type} do erro {erro.Code} ainda não tem código HTTP definido."),
    };

    // Enderecos[1].Cep → enderecos[1].cep: cada parte com a política de nomes da Api; a posição não muda (ADR 0006, seção 3).
    private static string? Campo(string? field) =>
        field is null ? null : string.Join('.', field.Split('.').Select(JsonNamingPolicy.CamelCase.ConvertName));

    /// <summary>Item da extensão erros; o campo sai do JSON quando o motivo não se refere a um campo.</summary>
    private sealed record ErroDaResposta(
        string Codigo,
        string Mensagem,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Campo);
}
