using ERP.Pessoas.Application;
using ERP.Pessoas.Application.Alteracao;
using ERP.Pessoas.Application.Cadastro;
using ERP.Pessoas.Application.Consulta;
using ERP.Pessoas.Domain;
using ERP.SharedKernel;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Pessoas;

/// <summary>
/// Cadastro, consulta por id (RF-01 e RF-10) e alteração do estado completo da pessoa do Cadastro de Pessoas, sob a política
/// padrão: token com empresa válida (ADR 0005, seção 4). A empresa vem só do token (ADR 0003, seção 2.2), e as recusas saem no
/// formato único (ADR 0006).
/// </summary>
[ApiController]
[Route("api/pessoas")]
public sealed class PessoasController(
    CadastrarPessoaHandler cadastrarPessoaHandler,
    ObterPessoaPorIdHandler obterPessoaPorIdHandler,
    AlterarPessoaHandler alterarPessoaHandler) : ControllerBase
{
    /// <summary>201 com o Location da consulta e a pessoa gravada (D16 da atividade 6.1); o campo ausente vale "não informado".</summary>
    [HttpPost]
    public async Task<IActionResult> Cadastrar(DadosCadastroPessoa dados, CancellationToken cancellationToken)
    {
        Result<PessoaDto> resultado =
            await cadastrarPessoaHandler.ExecutarAsync(new CadastrarPessoaCommand(dados), cancellationToken);

        return resultado.IsSuccess
            ? CreatedAtAction(nameof(ObterPorId), new { id = resultado.Value.Id }, resultado.Value)
            : RespostasDeErro.Recusa(resultado.Errors);
    }

    /// <summary>A pessoa excluída vem só para leitura; a inexistente e a de outra empresa recebem o mesmo 404 (RF-10 e TESTE-02).</summary>
    [HttpGet("{id}")]
    public async Task<IActionResult> ObterPorId(Guid id, CancellationToken cancellationToken)
    {
        Result<PessoaDto> resultado = await obterPessoaPorIdHandler.ExecutarAsync(new ObterPessoaPorIdQuery(id), cancellationToken);

        return resultado.IsSuccess ? Ok(resultado.Value) : RespostasDeErro.Recusa(resultado.Errors);
    }

    /// <summary>200 com a pessoa lida depois da gravação, com a versão nova (D16 da atividade 6.1); o campo ausente é recusado (D7).</summary>
    [HttpPut("{id}")]
    public async Task<IActionResult> Alterar(Guid id, AlterarPessoaRequest dados, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(dados);

        Result<PessoaDto> resultado = await alterarPessoaHandler.ExecutarAsync(dados.ParaComando(id), cancellationToken);

        return resultado.IsSuccess ? Ok(resultado.Value) : RespostasDeErro.Recusa(resultado.Errors);
    }
}
