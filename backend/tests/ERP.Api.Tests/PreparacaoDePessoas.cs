using ERP.Pessoas.Domain;
using ERP.SharedKernel;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Api.Tests;

/// <summary>
/// Endpoint só de teste (D8 da atividade 5.7), sob a política padrão: põe uma pessoa da empresa do token num estado sem rota
/// própria, a com o papel Cliente retirado (6.5), pela operação do domínio (passo 7a da D12), e conta as pessoas da empresa, para
/// provar que uma recusa não gravou nada (passo 7b). A exclusão usa a rota real desde a atividade 6.6 (D10).
/// </summary>
[ApiController]
[Route(Rota)]
public sealed class PreparacaoDePessoas : ControllerBase
{
    public const string Rota = "api/teste/pessoas";

    [HttpPost("{id}/retirada-do-cliente")]
    public Task<IActionResult> RetirarCliente(Guid id, CancellationToken cancellationToken) =>
        AlterarAsync(id, pessoa => pessoa.RetirarCliente(), cancellationToken);

    /// <summary>Pessoas não excluídas da empresa do token.</summary>
    [HttpGet("quantidade")]
    public Task<int> Quantidade(CancellationToken cancellationToken) => Contexto().Set<Pessoa>().CountAsync(cancellationToken);

    private async Task<IActionResult> AlterarAsync(Guid id, Func<Pessoa, Result> alteracao, CancellationToken cancellationToken)
    {
        DbContext contexto = Contexto();
        Pessoa pessoa = await contexto.Set<Pessoa>()
            .Include(p => p.Cliente)
            .SingleAsync(p => p.Id == id, cancellationToken);

        Result resultado = alteracao(pessoa);
        if (resultado.IsFailure)
        {
            throw new InvalidOperationException($"A preparação foi recusada: {resultado.Errors[0].Code}.");
        }

        await contexto.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    // A unidade de trabalho do módulo é o próprio PessoasDbContext (internal), usado como DbContext, como na ApiDeTeste (D21 da
    // atividade 5.6). A requisição traz o token: o filtro de empresa vale, e a pessoa de outra empresa não é encontrada.
    private DbContext Contexto() =>
        (DbContext)HttpContext.RequestServices.GetRequiredService<ERP.Pessoas.Application.Abstractions.IUnitOfWork>();
}
