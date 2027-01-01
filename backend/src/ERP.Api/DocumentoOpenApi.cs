using System.Text.Json;
using System.Text.Json.Nodes;
using ERP.Api.Pessoas;
using ERP.Pessoas.Application.Listagem;
using ERP.Pessoas.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace ERP.Api;

/// <summary>
/// Complementos do documento OpenAPI, publicado só em desenvolvimento (decisão OpenAPI da Etapa 06 no roteiro): o que o gerador
/// não deduz do código, como o token, a extensão erros da recusa, os parâmetros da listagem e o conteúdo da foto.
/// </summary>
internal static class DocumentoOpenApi
{
    /// <summary>Nome do esquema do token nos componentes do documento.</summary>
    internal const string EsquemaDoToken = "Bearer";

    /// <summary>Tipo de conteúdo das recusas em ProblemDetails (ADR 0006), usado nos atributos de resposta dos controllers.</summary>
    internal const string TipoDaRecusa = "application/problem+json";

    /// <summary>Tipo de conteúdo das respostas de sucesso com corpo (D7 da atividade 6.9), o único que a Api devolve nelas.</summary>
    internal const string TipoDoJson = "application/json";

    public static void Configurar(OpenApiOptions opcoes)
    {
        ArgumentNullException.ThrowIfNull(opcoes);

        opcoes.AddDocumentTransformer(DescreverTokenAsync);
        opcoes.AddOperationTransformer(ExigirTokenAsync);
        opcoes.AddOperationTransformer(DescreverParametrosDaListagemAsync);
        opcoes.AddOperationTransformer(DescreverConteudoDaFotoAsync);
        opcoes.AddSchemaTransformer(DescreverErrosDaRecusaAsync);
    }

    // D3 da atividade 6.9: o token devolvido pelo login (ADR 0005), no cabeçalho Authorization.
    private static Task DescreverTokenAsync(
        OpenApiDocument documento, OpenApiDocumentTransformerContext contexto, CancellationToken cancellationToken)
    {
        documento.Components ??= new OpenApiComponents();
        documento.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        documento.Components.SecuritySchemes[EsquemaDoToken] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            Description = "Token de acesso devolvido por POST /api/identidade/login.",
        };
        return Task.CompletedTask;
    }

    // D3 da atividade 6.9: o token só nas rotas que o exigem, com as recusas 401 e 403 sem corpo (ADR 0006); as anônimas, como o
    // login, ficam sem ele.
    private static Task ExigirTokenAsync(
        OpenApiOperation operacao, OpenApiOperationTransformerContext contexto, CancellationToken cancellationToken)
    {
        if (contexto.Description.ActionDescriptor.EndpointMetadata.OfType<IAllowAnonymous>().Any())
        {
            return Task.CompletedTask;
        }

        operacao.Security ??= [];
        operacao.Security.Add(new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference(EsquemaDoToken, contexto.Document)] = [],
        });
        operacao.Responses ??= new OpenApiResponses();
        operacao.Responses.TryAdd("401", new OpenApiResponse { Description = "Sem token, ou com um token inválido ou expirado." });
        operacao.Responses.TryAdd("403", new OpenApiResponse { Description = "Token sem uma empresa válida." });
        return Task.CompletedTask;
    }

    // D2 e D5 da atividade 6.9 e ponto da atividade 6.8: os nomes como no contrato (pagina, situacao), que a Api aceita sem
    // diferença de maiúsculas; os filtros chegam como texto, e as opções vêm dos mesmos enums que o handler usa para aceitá-las.
    private static Task DescreverParametrosDaListagemAsync(
        OpenApiOperation operacao, OpenApiOperationTransformerContext contexto, CancellationToken cancellationToken)
    {
        if (!contexto.Description.ActionDescriptor.Parameters.Any(p => p.ParameterType == typeof(ListarPessoasQuery)))
        {
            return Task.CompletedTask;
        }

        foreach (OpenApiParameter parametro in (operacao.Parameters ?? []).OfType<OpenApiParameter>())
        {
            parametro.Name = parametro.Name is null ? null : JsonNamingPolicy.CamelCase.ConvertName(parametro.Name);

            if (parametro.Schema is not OpenApiSchema esquema)
            {
                continue;
            }

            if (string.Equals(parametro.Name, nameof(ListarPessoasQuery.Situacao), StringComparison.OrdinalIgnoreCase))
            {
                esquema.Enum = Opcoes<SituacaoDaListagem>();
                parametro.Description = "Uma opção, sem diferença de maiúsculas; ausente vale Todas (RF-05).";
            }
            else if (string.Equals(parametro.Name, nameof(ListarPessoasQuery.Papel), StringComparison.OrdinalIgnoreCase))
            {
                esquema.Enum = Opcoes<PapelDaListagem>();
                parametro.Description =
                    "Uma opção, sem diferença de maiúsculas; ausente vale todos os papéis, sem uma opção Todos (RF-07).";
            }
        }

        return Task.CompletedTask;
    }

    // D6 da atividade 6.9: o envio lê os bytes direto da requisição (D6 da atividade 6.7), e a leitura devolve um arquivo; o
    // gerador não vê nenhum dos dois. Os tipos vêm do TipoMime do controller, um por formato da RN-08; sem [Consumes], que
    // recusaria com 415 o envio sem Content-Type (CA-E06-21).
    private static Task DescreverConteudoDaFotoAsync(
        OpenApiOperation operacao, OpenApiOperationTransformerContext contexto, CancellationToken cancellationToken)
    {
        if (contexto.Description.ActionDescriptor is not ControllerActionDescriptor
            {
                ControllerTypeInfo: var controller, ActionName: var acao,
            }
            || controller.AsType() != typeof(FotoDaPessoaController))
        {
            return Task.CompletedTask;
        }

        if (acao == nameof(FotoDaPessoaController.Enviar))
        {
            operacao.RequestBody = new OpenApiRequestBody
            {
                Required = true,
                Description = "A imagem, de até 2 MB (RN-08); o formato é lido do conteúdo, e não do Content-Type.",
                Content = ConteudoDaFoto(),
            };
        }
        else if (acao == nameof(FotoDaPessoaController.Obter)
            && operacao.Responses?.GetValueOrDefault("200") is OpenApiResponse resposta)
        {
            resposta.Description = "A imagem, com o tipo do formato guardado.";
            resposta.Content = ConteudoDaFoto();
        }

        return Task.CompletedTask;
    }

    // ADR 0006: a extensão erros de toda recusa em ProblemDetails; o campo sai do JSON quando o motivo não se refere a um campo.
    private static Task DescreverErrosDaRecusaAsync(
        OpenApiSchema esquema, OpenApiSchemaTransformerContext contexto, CancellationToken cancellationToken)
    {
        if (contexto.JsonTypeInfo.Type != typeof(ProblemDetails))
        {
            return Task.CompletedTask;
        }

        esquema.Properties ??= new Dictionary<string, IOpenApiSchema>();
        esquema.Properties["erros"] = new OpenApiSchema
        {
            Type = JsonSchemaType.Array,
            Items = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Required = new HashSet<string> { "codigo", "mensagem" },
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["codigo"] = new OpenApiSchema { Type = JsonSchemaType.String },
                    ["mensagem"] = new OpenApiSchema { Type = JsonSchemaType.String },
                    ["campo"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.String,
                        Description = "Caminho no contrato, como enderecos[1].cep.",
                    },
                },
            },
        };
        return Task.CompletedTask;
    }

    private static List<JsonNode> Opcoes<TOpcao>()
        where TOpcao : struct, Enum =>
        [.. Enum.GetNames<TOpcao>().Select(nome => (JsonNode)JsonValue.Create(nome))];

    private static Dictionary<string, OpenApiMediaType> ConteudoDaFoto() => Enum.GetValues<TipoFoto>().ToDictionary(
        FotoDaPessoaController.TipoMime,
        _ => new OpenApiMediaType { Schema = new OpenApiSchema { Type = JsonSchemaType.String, Format = "binary" } });
}
