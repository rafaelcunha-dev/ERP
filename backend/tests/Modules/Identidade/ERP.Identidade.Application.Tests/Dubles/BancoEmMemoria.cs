using ERP.Identidade.Domain;

namespace ERP.Identidade.Application.Tests.Dubles;

/// <summary>Repositórios e unidade de trabalho em memória: o que é adicionado só fica gravado no SaveChangesAsync, como no EF Core.</summary>
internal sealed class BancoEmMemoria : IUsuarioRepository, IEmpresaRepository, ISessaoRepository, IUnitOfWork
{
    private readonly List<Sessao> _pendentes = [];

    public List<Usuario> Usuarios { get; } = [];

    public List<Empresa> Empresas { get; } = [];

    public List<Sessao> Sessoes { get; } = [];

    public List<string> EmailsProcurados { get; } = [];

    public int Gravacoes { get; private set; }

    // Sem diferença de caixa, como a collation da coluna (D3 da atividade 5.5).
    public Task<Usuario?> ObterPorEmailAsync(string email, CancellationToken cancellationToken)
    {
        EmailsProcurados.Add(email);
        return Task.FromResult(Usuarios.SingleOrDefault(u => string.Equals(u.Email, email, StringComparison.OrdinalIgnoreCase)));
    }

    public Task<Empresa?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(Empresas.SingleOrDefault(e => e.Id == id));

    public void Adicionar(Sessao sessao) => _pendentes.Add(sessao);

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        Sessoes.AddRange(_pendentes);
        _pendentes.Clear();
        Gravacoes++;
        return Task.CompletedTask;
    }
}
