using ERP.Identidade.Application;
using ERP.Identidade.Domain;
using ERP.Identidade.Infrastructure.Persistence.Configurations;
using Microsoft.EntityFrameworkCore;

namespace ERP.Identidade.Infrastructure.Persistence.Repositories;

/// <summary>Sessão no IdentidadeDbContext, sem filtro de empresa (ADR 0005, seção 2).</summary>
internal sealed class SessaoRepository(IdentidadeDbContext contexto) : ISessaoRepository
{
    // As 12 horas da RN-ID-11, as mesmas da Sessao.ExpiraEm, repetidas aqui porque a consulta roda no banco.
    private static readonly TimeSpan _duracao = TimeSpan.FromHours(12);

    public void Adicionar(Sessao sessao) => contexto.Sessoes.Add(sessao);

    // Consulta provada na atividade 5.5 (D6): só as sessões em vigor, pelo hash vigente ou por um dentro da coluna JSON dos trocados.
    public Task<Sessao?> ObterEmVigorPeloHashAsync(string hash, DateTimeOffset agora, CancellationToken cancellationToken)
    {
        DateTimeOffset abertasDepoisDe = agora - _duracao;
        return contexto.Sessoes.SingleOrDefaultAsync(
            s => !s.Encerrada
                && s.AbertaEm > abertasDepoisDe
                && (s.HashDoTokenVigente == hash
                    || EF.Property<List<string>>(s, SessaoConfiguration.HashesTrocadosField).Contains(hash)),
            cancellationToken);
    }

    // D8 da atividade 5.8: as sessões que a redefinição de senha encerra; rastreadas, para o Encerrar ser gravado.
    public async Task<IReadOnlyList<Sessao>> ListarEmVigorDoUsuarioAsync(
        Guid usuarioId, DateTimeOffset agora, CancellationToken cancellationToken)
    {
        DateTimeOffset abertasDepoisDe = agora - _duracao;
        return await contexto.Sessoes
            .Where(s => s.UsuarioId == usuarioId && !s.Encerrada && s.AbertaEm > abertasDepoisDe)
            .ToListAsync(cancellationToken);
    }
}
