using ERP.Identidade.Application;
using ERP.Identidade.Domain;
using Microsoft.EntityFrameworkCore;

namespace ERP.Identidade.Infrastructure.Persistence.Repositories;

/// <summary>Usuário no IdentidadeDbContext, sem filtro de empresa (ADR 0005, seção 2).</summary>
internal sealed class UsuarioRepository(IdentidadeDbContext contexto) : IUsuarioRepository
{
    // A comparação é feita no banco, pela collation da coluna, sem diferença de caixa (RN-ID-05).
    public Task<Usuario?> ObterPorEmailAsync(string email, CancellationToken cancellationToken) =>
        contexto.Usuarios.SingleOrDefaultAsync(u => u.Email == email, cancellationToken);

    public Task<Usuario?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken) =>
        contexto.Usuarios.SingleOrDefaultAsync(u => u.Id == id, cancellationToken);

    public void Adicionar(Usuario usuario) => contexto.Usuarios.Add(usuario);
}
