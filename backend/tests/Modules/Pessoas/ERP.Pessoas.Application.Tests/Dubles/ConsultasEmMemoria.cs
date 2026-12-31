using ERP.Pessoas.Application.Abstractions;
using ERP.Pessoas.Application.FotoDaPessoa;
using ERP.Pessoas.Application.Listagem;

namespace ERP.Pessoas.Application.Tests.Dubles;

/// <summary>Consultas em memória: devolvem o que o teste guardou, como a projeção da Infrastructure, e registram o que foi procurado.</summary>
/// <remarks>A comparação é exata: maiúsculas, pessoas excluídas e outra empresa são regras da consulta real, provadas no LocalDB (passo 6 da D12).</remarks>
internal sealed class ConsultasEmMemoria : IPessoaConsultas
{
    public List<PessoaDto> Pessoas { get; } = [];

    public List<Guid> IdsProcurados { get; } = [];

    /// <summary>Fotos guardadas pelo id da pessoa, como a projeção da Infrastructure as entrega (D19 da atividade 6.7).</summary>
    public Dictionary<Guid, FotoDto> Fotos { get; } = [];

    /// <summary>O resultado da listagem, já filtrado e na ordem da consulta real: o dublê só corta a fatia (filtro, busca e ordem são provados no LocalDB).</summary>
    public List<PessoaDaListagemDto> PessoasDaListagem { get; } = [];

    /// <summary>Os filtros recebidos pela contagem e pela leitura, na ordem das chamadas, para o teste conferir a conversão do handler.</summary>
    public List<FiltroDaListagem> FiltrosRecebidos { get; } = [];

    /// <summary>As fatias pedidas pela leitura, na ordem das chamadas.</summary>
    public List<(int Pular, int Quantidade)> FatiasPedidas { get; } = [];

    public HashSet<string> EmailsEmUso { get; } = [];

    public HashSet<string> DocumentosEmUso { get; } = [];

    public HashSet<string> CodigosVendedorEmUso { get; } = [];

    public HashSet<Guid> VendedoresAptos { get; } = [];

    public HashSet<Guid> VendedoresComOutrosClientes { get; } = [];

    public HashSet<Guid> VendedoresQueExercemOPapel { get; } = [];

    public HashSet<Guid> VendedoresComVinculosGuardados { get; } = [];

    /// <summary>Verificações do cadastro, na ordem em que foram pedidas, como "Email ana@empresa.com".</summary>
    public List<string> Verificacoes { get; } = [];

    public Task<int> ContarAsync(FiltroDaListagem filtro, CancellationToken cancellationToken)
    {
        FiltrosRecebidos.Add(filtro);
        return Task.FromResult(PessoasDaListagem.Count);
    }

    public Task<IReadOnlyList<PessoaDaListagemDto>> ListarAsync(
        FiltroDaListagem filtro, int pular, int quantidade, CancellationToken cancellationToken)
    {
        FiltrosRecebidos.Add(filtro);
        FatiasPedidas.Add((pular, quantidade));
        return Task.FromResult<IReadOnlyList<PessoaDaListagemDto>>([.. PessoasDaListagem.Skip(pular).Take(quantidade)]);
    }

    public Task<PessoaDto?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken)
    {
        IdsProcurados.Add(id);
        return Task.FromResult(Pessoas.SingleOrDefault(p => p.Id == id));
    }

    public Task<FotoDto?> ObterFotoAsync(Guid pessoaId, CancellationToken cancellationToken) =>
        Task.FromResult(Fotos.GetValueOrDefault(pessoaId));

    public Task<bool> PessoaExisteAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(Pessoas.Exists(p => p.Id == id));

    public Task<bool> EmailEmUsoAsync(string email, Guid? pessoaIgnoradaId, CancellationToken cancellationToken) =>
        VerificarAsync(Verificacao($"Email {email}", pessoaIgnoradaId), EmailsEmUso.Contains(email));

    public Task<bool> DocumentoEmUsoAsync(string documento, Guid? pessoaIgnoradaId, CancellationToken cancellationToken) =>
        VerificarAsync(Verificacao($"Documento {documento}", pessoaIgnoradaId), DocumentosEmUso.Contains(documento));

    public Task<bool> CodigoVendedorEmUsoAsync(string codigo, Guid? pessoaIgnoradaId, CancellationToken cancellationToken) =>
        VerificarAsync(Verificacao($"CodigoVendedor {codigo}", pessoaIgnoradaId), CodigosVendedorEmUso.Contains(codigo));

    public Task<bool> VendedorAptoAsync(Guid pessoaId, CancellationToken cancellationToken) =>
        VerificarAsync($"Vendedor {pessoaId}", VendedoresAptos.Contains(pessoaId));

    public Task<bool> PossuiOutrosClientesVinculadosAsync(Guid vendedorId, CancellationToken cancellationToken) =>
        VerificarAsync($"ClientesVinculados {vendedorId}", VendedoresComOutrosClientes.Contains(vendedorId));

    public Task<bool> VendedorExercePapelAsync(Guid pessoaId, CancellationToken cancellationToken) =>
        VerificarAsync($"ExercePapel {pessoaId}", VendedoresQueExercemOPapel.Contains(pessoaId));

    public Task<bool> PossuiClientesComVinculoGuardadoAsync(Guid vendedorId, CancellationToken cancellationToken) =>
        VerificarAsync($"VinculosGuardados {vendedorId}", VendedoresComVinculosGuardados.Contains(vendedorId));

    // Com a pessoa ignorada, a verificação ganha o sufixo, como "Email ana@empresa.com sem <id>"; no cadastro, o texto atual.
    private static string Verificacao(string procurado, Guid? pessoaIgnoradaId) =>
        pessoaIgnoradaId is { } id ? $"{procurado} sem {id}" : procurado;

    private Task<bool> VerificarAsync(string verificacao, bool resposta)
    {
        Verificacoes.Add(verificacao);
        return Task.FromResult(resposta);
    }
}
