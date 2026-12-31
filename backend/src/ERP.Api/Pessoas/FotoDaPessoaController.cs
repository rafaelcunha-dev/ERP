using ERP.Pessoas.Application.FotoDaPessoa;
using ERP.Pessoas.Domain;
using ERP.SharedKernel;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Pessoas;

/// <summary>
/// Foto da pessoa, recurso à parte do cadastro (ADR 0007, seção 2), sob a política padrão: token com empresa válida (ADR 0005,
/// seção 4). O formato e o tamanho são verificados no domínio (RN-08); a Api só limita a leitura do corpo (D6 da atividade 6.7)
/// e traduz o tipo da imagem para o tipo MIME (D11).
/// </summary>
[ApiController]
[Route("api/pessoas/{id}/foto")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, DocumentoOpenApi.TipoDaRecusa)] // Todas: regra, leitura e HTTPS.
[ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, DocumentoOpenApi.TipoDaRecusa)] // Todas: pessoa; no Obter, também a foto.
public sealed class FotoDaPessoaController(
    EnviarFotoHandler enviarFotoHandler,
    ObterFotoHandler obterFotoHandler,
    RemoverFotoHandler removerFotoHandler) : ControllerBase
{
    /// <summary>204; o tipo guardado é o do conteúdo, e o Content-Type não é lido (D6); recusada para a pessoa excluída (D3).</summary>
    [HttpPut]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, DocumentoOpenApi.TipoDaRecusa)]
    public async Task<IActionResult> Enviar(Guid id, CancellationToken cancellationToken)
    {
        byte[] conteudo = await LerCorpoAsync(cancellationToken);

        Result resultado = await enviarFotoHandler.ExecutarAsync(new EnviarFotoCommand(id, conteudo), cancellationToken);

        return resultado.IsSuccess ? NoContent() : RespostasDeErro.Recusa(resultado.Errors);
    }

    /// <summary>200 com os bytes e o tipo guardado, também da pessoa excluída (D3); sem foto, 404 com código próprio (D2 e D19).</summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)] // Os tipos da imagem vêm do DocumentoOpenApi, pelo TipoMime.
    public async Task<IActionResult> Obter(Guid id, CancellationToken cancellationToken)
    {
        Result<FotoDto> resultado = await obterFotoHandler.ExecutarAsync(new ObterFotoQuery(id), cancellationToken);

        return resultado.IsSuccess
            ? File(resultado.Value.Conteudo.ToArray(), TipoMime(resultado.Value.Tipo))
            : RespostasDeErro.Recusa(resultado.Errors);
    }

    /// <summary>204, também sem foto (D2); recusada para a pessoa excluída (D3).</summary>
    [HttpDelete]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, DocumentoOpenApi.TipoDaRecusa)]
    public async Task<IActionResult> Remover(Guid id, CancellationToken cancellationToken)
    {
        Result resultado = await removerFotoHandler.ExecutarAsync(new RemoverFotoCommand(id), cancellationToken);

        return resultado.IsSuccess ? NoContent() : RespostasDeErro.Recusa(resultado.Errors);
    }

    // D6: um byte além do limite basta para o domínio recusar pelo tamanho; o resto do corpo não é lido. O corpo vazio vai ao
    // domínio, que o recusa pelo formato.
    private async Task<byte[]> LerCorpoAsync(CancellationToken cancellationToken)
    {
        byte[] lidos = new byte[Foto.TamanhoMaximo + 1];
        int total = 0;
        while (total < lidos.Length)
        {
            int parte = await Request.Body.ReadAsync(lidos.AsMemory(total), cancellationToken);
            if (parte == 0)
            {
                break;
            }

            total += parte;
        }

        return lidos[..total];
    }

    /// <summary>Tipo MIME de cada formato da RN-08; o documento OpenAPI lista os mesmos no envio e na leitura (D6 da atividade 6.9).</summary>
    internal static string TipoMime(TipoFoto tipo) => tipo switch
    {
        TipoFoto.Png => "image/png",
        TipoFoto.Jpeg => "image/jpeg",
        TipoFoto.Webp => "image/webp",
        _ => throw new InvalidOperationException($"O tipo {tipo} da foto ainda não tem tipo MIME definido."),
    };
}
