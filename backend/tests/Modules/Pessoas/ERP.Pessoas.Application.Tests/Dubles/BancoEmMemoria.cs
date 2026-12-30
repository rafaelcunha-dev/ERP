using ERP.Pessoas.Application.Abstractions;
using ERP.Pessoas.Domain;

namespace ERP.Pessoas.Application.Tests.Dubles;

/// <summary>Repositório e unidade de trabalho em memória: o que é adicionado só fica gravado, e visível às consultas, no SaveChangesAsync.</summary>
internal sealed class BancoEmMemoria(ConsultasEmMemoria consultas) : IPessoaRepository, IUnitOfWork
{
    private readonly List<Pessoa> _pendentes = [];

    public List<Pessoa> Pessoas { get; } = [];

    public int Gravacoes { get; private set; }

    /// <summary>Valor que outra operação gravou depois da consulta: a gravação é recusada, como pelo índice único do banco (CA-449).</summary>
    public ValorUnico? ValorGravadoPorOutraOperacao { get; set; }

    /// <summary>Pessoas cuja versão não confere, como se outra operação as tivesse gravado depois da consulta (RNF-03).</summary>
    public HashSet<Guid> ComVersaoDiferente { get; } = [];

    public void Adicionar(Pessoa pessoa) => _pendentes.Add(pessoa);

    public Task<Pessoa?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(Pessoas.SingleOrDefault(p => p.Id == id));

    public bool VersaoConfere(Pessoa pessoa, byte[] versao) => !ComVersaoDiferente.Contains(pessoa.Id);

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        Gravacoes++;
        if (ValorGravadoPorOutraOperacao is { } valor)
        {
            _pendentes.Clear();
            throw new ValorUnicoEmUsoException(valor, new InvalidOperationException("Índice único do banco em memória."));
        }

        Pessoas.AddRange(_pendentes);
        consultas.Pessoas.AddRange(_pendentes.Select(pessoa => PessoaDtoDeTeste.Minima(pessoa.Id)));
        _pendentes.Clear();
        return Task.CompletedTask;
    }
}
