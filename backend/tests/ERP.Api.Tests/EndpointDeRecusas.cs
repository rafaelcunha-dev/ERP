using ERP.SharedKernel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Tests;

/// <summary>
/// Endpoint só de teste, incluído na Api pela ApiDeTeste (D8 da atividade 5.7): devolve recusas montadas pela conversão única
/// (ADR 0006) e recebe requisições que a Api não consegue ler, pelo pipeline real, antes de existir um endpoint de módulo. Anônimo,
/// para não depender do token.
/// </summary>
[ApiController]
[AllowAnonymous]
[Route(Rota)]
public sealed class EndpointDeRecusas : ControllerBase
{
    public const string Rota = "api/teste/recusas";

    /// <summary>Três erros, na ordem: dois com campo e um sem.</summary>
    [HttpGet]
    public IActionResult Get() => RespostasDeErro.Recusa(
    [
        new Error("Teste.Cep", "O CEP é inválido.", ErrorType.Validation, "Enderecos[1].Cep"),
        new Error("Teste.LimiteCredito", "O limite de crédito é inválido.", ErrorType.Validation, "Cliente.LimiteCredito"),
        new Error("Teste.SemCampo", "A pessoa está excluída."),
    ]);

    /// <summary>Um erro com o campo recebido, para conferir a conversão de cada forma de caminho.</summary>
    [HttpGet("campo")]
    public IActionResult GetCampo([FromQuery] string valor) =>
        RespostasDeErro.Recusa([new Error("Teste.Campo", "Valor recusado.", ErrorType.Validation, valor)]);

    /// <summary>Contrato com tipos que o JSON pode não representar; devolve o que leu, quando a leitura dá certo.</summary>
    [HttpPost("leitura")]
    public IActionResult PostLeitura(ContratoDeLeitura contrato) => Ok(contrato);

    /// <summary>Parâmetro fora do corpo, para a falha de leitura de um valor da consulta.</summary>
    [HttpGet("pagina")]
    public IActionResult GetPagina([FromQuery] int pagina) => Ok(pagina);

    public sealed record ContratoDeLeitura(
        string? Nome,
        int? PrazoEntregaDias,
        DateOnly? DataAdmissao,
        IReadOnlyList<EnderecoDeLeitura>? Enderecos);

    public sealed record EnderecoDeLeitura(string? Cep, int? Numero);
}
