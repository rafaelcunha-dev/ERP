using ERP.Pessoas.Application.Abstractions;
using ERP.Pessoas.Domain;

namespace ERP.Pessoas.Application.Tests.Dubles;

/// <summary>Repositório e unidade de trabalho em memória: o que é adicionado só fica gravado, e visível às consultas, no SaveChangesAsync.</summary>
internal sealed class BancoEmMemoria(ConsultasEmMemoria consultas) : IPessoaRepository, IUnitOfWork
{
    private readonly List<Pessoa> _pendentes = [];

    public List<Pessoa> Pessoas { get; } = [];

    public int Gravacoes { get; private set; }

    public void Adicionar(Pessoa pessoa) => _pendentes.Add(pessoa);

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        Gravacoes++;
        Pessoas.AddRange(_pendentes);
        consultas.Pessoas.AddRange(_pendentes.Select(pessoa => PessoaDtoDeTeste.Minima(pessoa.Id)));
        _pendentes.Clear();
        return Task.CompletedTask;
    }
}
