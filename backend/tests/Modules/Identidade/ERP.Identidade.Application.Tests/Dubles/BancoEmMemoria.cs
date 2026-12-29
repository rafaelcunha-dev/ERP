using ERP.Identidade.Domain;

namespace ERP.Identidade.Application.Tests.Dubles;

/// <summary>Repositórios e unidade de trabalho em memória: o que é adicionado só fica gravado no SaveChangesAsync, como no EF Core.</summary>
internal sealed class BancoEmMemoria : IUsuarioRepository, IEmpresaRepository, ISessaoRepository, IUnitOfWork
{
    private static readonly TimeSpan _duracaoDaSessao = TimeSpan.FromHours(12);

    private readonly List<Sessao> _pendentes = [];

    private readonly List<Empresa> _empresasPendentes = [];

    private readonly List<Usuario> _usuariosPendentes = [];

    // Hashes que já foram vigentes em alguma gravação: os trocados de cada sessão, que o domínio guarda num campo interno.
    private readonly Dictionary<Guid, HashSet<string>> _hashesGravados = [];

    public List<Usuario> Usuarios { get; } = [];

    public List<Empresa> Empresas { get; } = [];

    public List<Sessao> Sessoes { get; } = [];

    public List<string> EmailsProcurados { get; } = [];

    public List<string> CnpjsProcurados { get; } = [];

    public int Gravacoes { get; private set; }

    /// <summary>Quantas das próximas gravações lançam o conflito, sem gravar (D16 e D17).</summary>
    public int ConflitosAntesDeGravar { get; set; }

    // Sem diferença de caixa, como a collation da coluna (D3 da atividade 5.5).
    public Task<Usuario?> ObterPorEmailAsync(string email, CancellationToken cancellationToken)
    {
        EmailsProcurados.Add(email);
        return Task.FromResult(Usuarios.SingleOrDefault(u => string.Equals(u.Email, email, StringComparison.OrdinalIgnoreCase)));
    }

    Task<Usuario?> IUsuarioRepository.ObterPorIdAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(Usuarios.SingleOrDefault(u => u.Id == id));

    public void Adicionar(Usuario usuario) => _usuariosPendentes.Add(usuario);

    Task<Empresa?> IEmpresaRepository.ObterPorIdAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(Empresas.SingleOrDefault(e => e.Id == id));

    // Qualquer situação, como o EmpresaRepository (CA-ID-10).
    public Task<Empresa?> ObterPorCnpjAsync(Cnpj cnpj, CancellationToken cancellationToken)
    {
        CnpjsProcurados.Add(cnpj.Numero);
        return Task.FromResult(Empresas.SingleOrDefault(e => e.Cnpj == cnpj));
    }

    public void Adicionar(Empresa empresa) => _empresasPendentes.Add(empresa);

    public void Adicionar(Sessao sessao) => _pendentes.Add(sessao);

    // As mesmas regras do SessaoRepository: não encerrada, menos de 12 horas e hash vigente ou trocado.
    public Task<Sessao?> ObterEmVigorPeloHashAsync(string hash, DateTimeOffset agora, CancellationToken cancellationToken) =>
        Task.FromResult(Sessoes.SingleOrDefault(s =>
            !s.Encerrada
            && s.AbertaEm > agora - _duracaoDaSessao
            && (s.HashDoTokenVigente == hash || _hashesGravados[s.Id].Contains(hash))));

    // As mesmas regras do SessaoRepository: do usuário, não encerrada e com menos de 12 horas.
    public Task<IReadOnlyList<Sessao>> ListarEmVigorDoUsuarioAsync(Guid usuarioId, DateTimeOffset agora, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Sessao>>(
            [.. Sessoes.Where(s => s.UsuarioId == usuarioId && !s.Encerrada && s.AbertaEm > agora - _duracaoDaSessao)]);

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        if (ConflitosAntesDeGravar > 0)
        {
            ConflitosAntesDeGravar--;
            throw new ConflitoDeGravacaoException(new InvalidOperationException("Conflito simulado."));
        }

        Empresas.AddRange(_empresasPendentes);
        _empresasPendentes.Clear();
        Usuarios.AddRange(_usuariosPendentes);
        _usuariosPendentes.Clear();
        Sessoes.AddRange(_pendentes);
        _pendentes.Clear();
        foreach (Sessao sessao in Sessoes)
        {
            _hashesGravados.TryAdd(sessao.Id, []);
            _hashesGravados[sessao.Id].Add(sessao.HashDoTokenVigente);
        }

        Gravacoes++;
        return Task.CompletedTask;
    }
}
