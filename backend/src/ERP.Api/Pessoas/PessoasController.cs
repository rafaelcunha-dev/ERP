using ERP.BuildingBlocks.Application;
using ERP.Pessoas.Application;
using ERP.Pessoas.Application.Alteracao;
using ERP.Pessoas.Application.Cadastro;
using ERP.Pessoas.Application.Consulta;
using ERP.Pessoas.Application.Exclusao;
using ERP.Pessoas.Application.ExclusaoDefinitiva;
using ERP.Pessoas.Application.Listagem;
using ERP.Pessoas.Application.Restauracao;
using ERP.Pessoas.Domain;
using ERP.SharedKernel;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Pessoas;

/// <summary>
/// Cadastro, listagem (RF-04 a RF-09), consulta por id (RF-01 e RF-10), alteração do estado completo e ciclo de vida (exclusão, restauração e exclusão
/// definitiva, RN-26 a RN-28) da pessoa do Cadastro de Pessoas, sob a política padrão: token com empresa válida (ADR 0005,
/// seção 4). A empresa vem só do token (ADR 0003, seção 2.2), e as recusas saem no formato único (ADR 0006).
/// </summary>
[ApiController]
[Route("api/pessoas")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, DocumentoOpenApi.TipoDaRecusa)] // Todas: regra, leitura e HTTPS.
public sealed class PessoasController(
    CadastrarPessoaHandler cadastrarPessoaHandler,
    ListarPessoasHandler listarPessoasHandler,
    ObterPessoaPorIdHandler obterPessoaPorIdHandler,
    AlterarPessoaHandler alterarPessoaHandler,
    ExcluirPessoaHandler excluirPessoaHandler,
    RestaurarPessoaHandler restaurarPessoaHandler,
    ExcluirPessoaDefinitivamenteHandler excluirPessoaDefinitivamenteHandler,
    ConsultarExclusaoDefinitivaHandler consultarExclusaoDefinitivaHandler) : ControllerBase
{
    /// <summary>201 com o Location da consulta e a pessoa gravada (D16 da atividade 6.1); o campo ausente vale "não informado".</summary>
    [HttpPost]
    [ProducesResponseType<PessoaDto>(StatusCodes.Status201Created, DocumentoOpenApi.TipoDoJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, DocumentoOpenApi.TipoDaRecusa)]
    public async Task<IActionResult> Cadastrar(DadosCadastroPessoa dados, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(dados);

        IReadOnlyList<Error> itensNulos = ItensNulosDoCorpo.Recusas(
            (nameof(dados.Enderecos), dados.Enderecos), (nameof(dados.Contatos), dados.Contatos));
        if (itensNulos.Count > 0)
        {
            return RespostasDeErro.Recusa(itensNulos);
        }

        Result<PessoaDto> resultado =
            await cadastrarPessoaHandler.ExecutarAsync(new CadastrarPessoaCommand(dados), cancellationToken);

        return resultado.IsSuccess
            ? CreatedAtAction(nameof(ObterPorId), new { id = resultado.Value.Id }, resultado.Value)
            : RespostasDeErro.Recusa(resultado.Errors);
    }

    /// <summary>Uma página da listagem (D13 da atividade 6.1), com os parâmetros da query; um parâmetro desconhecido, como tamanho, é ignorado (D14).</summary>
    [HttpGet]
    [ProducesResponseType<PagedResult<PessoaDaListagemDto>>(StatusCodes.Status200OK, DocumentoOpenApi.TipoDoJson)]
    public async Task<IActionResult> Listar([FromQuery] ListarPessoasQuery query, CancellationToken cancellationToken)
    {
        Result<PagedResult<PessoaDaListagemDto>> resultado = await listarPessoasHandler.ExecutarAsync(query, cancellationToken);

        return resultado.IsSuccess ? Ok(resultado.Value) : RespostasDeErro.Recusa(resultado.Errors);
    }

    /// <summary>A pessoa excluída vem só para leitura; a inexistente e a de outra empresa recebem o mesmo 404 (RF-10 e TESTE-02).</summary>
    [HttpGet("{id}")]
    [ProducesResponseType<PessoaDto>(StatusCodes.Status200OK, DocumentoOpenApi.TipoDoJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, DocumentoOpenApi.TipoDaRecusa)]
    public async Task<IActionResult> ObterPorId(Guid id, CancellationToken cancellationToken)
    {
        Result<PessoaDto> resultado = await obterPessoaPorIdHandler.ExecutarAsync(new ObterPessoaPorIdQuery(id), cancellationToken);

        return resultado.IsSuccess ? Ok(resultado.Value) : RespostasDeErro.Recusa(resultado.Errors);
    }

    /// <summary>200 com a pessoa lida depois da gravação, com a versão nova (D16 da atividade 6.1); o campo ausente é recusado (D7).</summary>
    [HttpPut("{id}")]
    [ProducesResponseType<PessoaDto>(StatusCodes.Status200OK, DocumentoOpenApi.TipoDoJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, DocumentoOpenApi.TipoDaRecusa)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, DocumentoOpenApi.TipoDaRecusa)]
    public async Task<IActionResult> Alterar(Guid id, AlterarPessoaRequest dados, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(dados);

        // Antes do ParaComando, que lê o id de cada item (D4 da atividade 6.11).
        IReadOnlyList<Error> itensNulos = ItensNulosDoCorpo.Recusas(
            (nameof(dados.Enderecos), dados.Enderecos), (nameof(dados.Contatos), dados.Contatos));
        if (itensNulos.Count > 0)
        {
            return RespostasDeErro.Recusa(itensNulos);
        }

        Result<PessoaDto> resultado = await alterarPessoaHandler.ExecutarAsync(dados.ParaComando(id), cancellationToken);

        return resultado.IsSuccess ? Ok(resultado.Value) : RespostasDeErro.Recusa(resultado.Errors);
    }

    /// <summary>204; recusada para a pessoa já excluída e para o vendedor com clientes vinculados (RN-26 e RN-16).</summary>
    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, DocumentoOpenApi.TipoDaRecusa)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, DocumentoOpenApi.TipoDaRecusa)]
    public async Task<IActionResult> Excluir(Guid id, CancellationToken cancellationToken)
    {
        Result resultado = await excluirPessoaHandler.ExecutarAsync(new ExcluirPessoaCommand(id), cancellationToken);

        return resultado.IsSuccess ? NoContent() : RespostasDeErro.Recusa(resultado.Errors);
    }

    /// <summary>200 com a lista avisos, vazia quando não há aviso (D10 da atividade 6.1 e RN-27).</summary>
    [HttpPost("{id}/restauracao")]
    [ProducesResponseType<RestauracaoDto>(StatusCodes.Status200OK, DocumentoOpenApi.TipoDoJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, DocumentoOpenApi.TipoDaRecusa)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, DocumentoOpenApi.TipoDaRecusa)]
    public async Task<IActionResult> Restaurar(Guid id, CancellationToken cancellationToken)
    {
        Result<RestauracaoDto> resultado = await restaurarPessoaHandler.ExecutarAsync(new RestaurarPessoaCommand(id), cancellationToken);

        return resultado.IsSuccess ? Ok(resultado.Value) : RespostasDeErro.Recusa(resultado.Errors);
    }

    /// <summary>204; só a pessoa excluída, com os vínculos guardados removidos na mesma gravação (RN-28).</summary>
    [HttpPost("{id}/exclusao-definitiva")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, DocumentoOpenApi.TipoDaRecusa)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, DocumentoOpenApi.TipoDaRecusa)]
    public async Task<IActionResult> ExcluirDefinitivamente(Guid id, CancellationToken cancellationToken)
    {
        Result resultado = await excluirPessoaDefinitivamenteHandler.ExecutarAsync(
            new ExcluirPessoaDefinitivamenteCommand(id), cancellationToken);

        return resultado.IsSuccess ? NoContent() : RespostasDeErro.Recusa(resultado.Errors);
    }

    /// <summary>Consulta prévia (D11 da atividade 6.1): se há clientes com vínculo guardado; recusa como a exclusão definitiva.</summary>
    [HttpGet("{id}/exclusao-definitiva")]
    [ProducesResponseType<ExclusaoDefinitivaDto>(StatusCodes.Status200OK, DocumentoOpenApi.TipoDoJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, DocumentoOpenApi.TipoDaRecusa)]
    public async Task<IActionResult> ConsultarExclusaoDefinitiva(Guid id, CancellationToken cancellationToken)
    {
        Result<ExclusaoDefinitivaDto> resultado = await consultarExclusaoDefinitivaHandler.ExecutarAsync(
            new ConsultarExclusaoDefinitivaQuery(id), cancellationToken);

        return resultado.IsSuccess ? Ok(resultado.Value) : RespostasDeErro.Recusa(resultado.Errors);
    }
}
