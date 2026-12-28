using ERP.Identidade.Application;
using ERP.Identidade.Domain;

namespace ERP.Identidade.Infrastructure.Persistence.Repositories;

/// <summary>Sessão no IdentidadeDbContext; a busca pelo hash do token de renovação chega com a renovação (D1, item 5).</summary>
internal sealed class SessaoRepository(IdentidadeDbContext contexto) : ISessaoRepository
{
    public void Adicionar(Sessao sessao) => contexto.Sessoes.Add(sessao);
}
