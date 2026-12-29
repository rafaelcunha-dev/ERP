using ERP.Pessoas.Application.Abstractions;

namespace ERP.Pessoas.Application.Tests.Dubles;

/// <summary>Consultas em memória: devolvem o que o teste guardou, como a projeção da Infrastructure, e registram o que foi procurado.</summary>
/// <remarks>A comparação é exata: maiúsculas, pessoas excluídas e outra empresa são regras da consulta real, provadas no LocalDB (passo 6 da D12).</remarks>
internal sealed class ConsultasEmMemoria : IPessoaConsultas
{
    public List<PessoaDto> Pessoas { get; } = [];

    public List<Guid> IdsProcurados { get; } = [];

    public HashSet<string> EmailsEmUso { get; } = [];

    public HashSet<string> DocumentosEmUso { get; } = [];

    public HashSet<string> CodigosVendedorEmUso { get; } = [];

    public HashSet<Guid> VendedoresAptos { get; } = [];

    /// <summary>Verificações do cadastro, na ordem em que foram pedidas, como "Email ana@empresa.com".</summary>
    public List<string> Verificacoes { get; } = [];

    public Task<PessoaDto?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken)
    {
        IdsProcurados.Add(id);
        return Task.FromResult(Pessoas.SingleOrDefault(p => p.Id == id));
    }

    public Task<bool> EmailEmUsoAsync(string email, CancellationToken cancellationToken) =>
        VerificarAsync($"Email {email}", EmailsEmUso.Contains(email));

    public Task<bool> DocumentoEmUsoAsync(string documento, CancellationToken cancellationToken) =>
        VerificarAsync($"Documento {documento}", DocumentosEmUso.Contains(documento));

    public Task<bool> CodigoVendedorEmUsoAsync(string codigo, CancellationToken cancellationToken) =>
        VerificarAsync($"CodigoVendedor {codigo}", CodigosVendedorEmUso.Contains(codigo));

    public Task<bool> VendedorAptoAsync(Guid pessoaId, CancellationToken cancellationToken) =>
        VerificarAsync($"Vendedor {pessoaId}", VendedoresAptos.Contains(pessoaId));

    private Task<bool> VerificarAsync(string verificacao, bool resposta)
    {
        Verificacoes.Add(verificacao);
        return Task.FromResult(resposta);
    }
}
