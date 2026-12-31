using ERP.Pessoas.Application.Abstractions;
using ERP.Pessoas.Domain;

namespace ERP.Pessoas.Application.Tests.Dubles;

/// <summary>Repositórios da pessoa e da foto e unidade de trabalho em memória: o que é adicionado ou removido só vale, e fica visível às consultas, no SaveChangesAsync.</summary>
internal sealed class BancoEmMemoria(ConsultasEmMemoria consultas) : IPessoaRepository, IFotoPessoaRepository, IUnitOfWork
{
    private readonly List<Pessoa> _pendentes = [];

    private readonly List<Pessoa> _remocoesPendentes = [];

    private readonly List<FotoPessoa> _fotosPendentes = [];

    private readonly List<FotoPessoa> _remocoesDeFotoPendentes = [];

    public List<Pessoa> Pessoas { get; } = [];

    /// <summary>Fotos gravadas, pelo id da pessoa (D14 da atividade 6.7); a troca muda a instância guardada, como a pessoa alterada em memória.</summary>
    public Dictionary<Guid, FotoPessoa> Fotos { get; } = [];

    /// <summary>Pessoas removidas pelas gravações aceitas, na ordem das remoções.</summary>
    public List<Pessoa> Removidas { get; } = [];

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

    /// <summary>O que outra operação fez antes do conflito ou do valor único em uso, como retirar o papel Vendedor: roda antes de a gravação ser recusada.</summary>
    public Action? AoConflitar { get; set; }

    /// <summary>Uma falha qualquer da próxima gravação, que não é conflito nem valor único (CA-371): lançada sem gravar nada.</summary>
    public Exception? FalhaNaGravacao { get; set; }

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

    // A mesma condição da Infrastructure: outra pessoa, excluída ou com o papel Cliente retirado, que guarda o vendedor (RN-28).
    public Task<IReadOnlyList<Pessoa>> ObterClientesComVinculoGuardadoAsync(Guid vendedorId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Pessoa>>(
        [
            .. Pessoas.Where(p => p.Id != vendedorId
                && p.Cliente?.VendedorResponsavelId == vendedorId
                && (p.Excluida || p.Cliente.Retirado)),
        ]);

    // A remoção só vale na gravação aceita, como no banco; a recusada a descarta.
    public void Remover(Pessoa pessoa) => _remocoesPendentes.Add(pessoa);

    public Task<FotoPessoa?> ObterAsync(Guid pessoaId, CancellationToken cancellationToken) =>
        Task.FromResult(Fotos.GetValueOrDefault(pessoaId));

    // A inclusão e a remoção da foto também só valem na gravação aceita.
    public void Adicionar(FotoPessoa foto) => _fotosPendentes.Add(foto);

    public void Remover(FotoPessoa foto) => _remocoesDeFotoPendentes.Add(foto);

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        Gravacoes++;
        if (ConflitosNaGravacao.TryDequeue(out Guid pessoaId))
        {
            AoConflitar?.Invoke();
            DescartarPendentes();
            throw new ConflitoDeEdicaoException([pessoaId], new InvalidOperationException("Versão do banco em memória."));
        }

        if (ValorGravadoPorOutraOperacao is { } valor)
        {
            AoConflitar?.Invoke();
            DescartarPendentes();
            throw new ValorUnicoEmUsoException(valor, new InvalidOperationException("Índice único do banco em memória."));
        }

        if (FalhaNaGravacao is { } falha)
        {
            FalhaNaGravacao = null;
            DescartarPendentes();
            throw falha;
        }

        Pessoas.AddRange(_pendentes);
        consultas.Pessoas.AddRange(_pendentes.Select(pessoa => PessoaDtoDeTeste.Minima(pessoa.Id)));
        foreach (Pessoa removida in _remocoesPendentes)
        {
            Pessoas.Remove(removida);
            consultas.Pessoas.RemoveAll(p => p.Id == removida.Id);
            Removidas.Add(removida);

            // A cascata do banco (D5 da atividade 6.7).
            Fotos.Remove(removida.Id);
        }

        // Add lança na foto repetida, como a chave primária do banco.
        foreach (FotoPessoa foto in _fotosPendentes)
        {
            Fotos.Add(foto.Id, foto);
        }

        foreach (FotoPessoa removida in _remocoesDeFotoPendentes)
        {
            Fotos.Remove(removida.Id);
        }

        DescartarPendentes();
        return Task.CompletedTask;
    }

    private void DescartarPendentes()
    {
        _pendentes.Clear();
        _remocoesPendentes.Clear();
        _fotosPendentes.Clear();
        _remocoesDeFotoPendentes.Clear();
    }
}
