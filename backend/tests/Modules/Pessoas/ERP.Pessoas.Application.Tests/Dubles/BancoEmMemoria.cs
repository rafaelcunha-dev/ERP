using ERP.Pessoas.Application.Abstractions;
using ERP.Pessoas.Domain;

namespace ERP.Pessoas.Application.Tests.Dubles;

/// <summary>Repositório e unidade de trabalho em memória: o que é adicionado só fica gravado, e visível às consultas, no SaveChangesAsync.</summary>
internal sealed class BancoEmMemoria(ConsultasEmMemoria consultas) : IPessoaRepository, IUnitOfWork
{
    private readonly List<Pessoa> _pendentes = [];

    public List<Pessoa> Pessoas { get; } = [];

    public int Gravacoes { get; private set; }

    public int Leituras { get; private set; }

    /// <summary>Valor que outra operação gravou depois da consulta: a gravação é recusada, como pelo índice único do banco (CA-449).</summary>
    public ValorUnico? ValorGravadoPorOutraOperacao { get; set; }

    /// <summary>Pessoas cuja versão não confere, como se outra operação as tivesse gravado depois da consulta (RNF-03).</summary>
    public HashSet<Guid> ComVersaoDiferente { get; } = [];

    /// <summary>
    /// Outra operação gravou a pessoa entre a leitura e a gravação: cada gravação tira um id da fila e é recusada com ele, como pela
    /// rowversion do banco (RNF-03); a fila vazia grava. O id é o da pessoa alterada ou o da pessoa vendedora protegida (D23).
    /// </summary>
    public Queue<Guid> ConflitosNaGravacao { get; } = [];

    /// <summary>O que outra operação fez antes do conflito, como retirar o papel Vendedor: roda antes de a gravação ser recusada.</summary>
    public Action? AoConflitar { get; set; }

    /// <summary>Pessoas vendedoras protegidas, na ordem das chamadas.</summary>
    public List<Guid> Protegidos { get; } = [];

    public void Adicionar(Pessoa pessoa) => _pendentes.Add(pessoa);

    // Registrada também nas verificações das consultas, para provar a ordem "proteção antes da consulta da aptidão" (D23).
    public Task ProtegerVendedorAsync(Guid vendedorId, CancellationToken cancellationToken)
    {
        Protegidos.Add(vendedorId);
        consultas.Verificacoes.Add($"Proteção {vendedorId}");
        return Task.CompletedTask;
    }

    // A releitura devolve a mesma instância, já alterada em memória; o banco real devolve o estado gravado, com o rastreamento limpo (passo 3 da atividade 6.5).
    public Task<Pessoa?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken)
    {
        Leituras++;
        return Task.FromResult(Pessoas.SingleOrDefault(p => p.Id == id));
    }

    public bool VersaoConfere(Pessoa pessoa, byte[] versao) => !ComVersaoDiferente.Contains(pessoa.Id);

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        Gravacoes++;
        if (ConflitosNaGravacao.TryDequeue(out Guid pessoaId))
        {
            AoConflitar?.Invoke();
            _pendentes.Clear();
            throw new ConflitoDeEdicaoException([pessoaId], new InvalidOperationException("Versão do banco em memória."));
        }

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
