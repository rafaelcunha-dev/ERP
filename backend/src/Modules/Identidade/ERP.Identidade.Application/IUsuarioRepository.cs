using ERP.Identidade.Domain;

namespace ERP.Identidade.Application;

/// <summary>Escrita e busca do usuário (ADR 0002, seção 4), fora do isolamento por empresa (ADR 0005, seção 2).</summary>
public interface IUsuarioRepository
{
    /// <summary>Usuário com o e-mail já normalizado, sem diferença de maiúsculas e minúsculas (RN-ID-05); null se não existe.</summary>
    Task<Usuario?> ObterPorEmailAsync(string email, CancellationToken cancellationToken);

    /// <summary>Usuário pelo Id; null se não existe.</summary>
    Task<Usuario?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Inclui o usuário; ele só é gravado no SaveChangesAsync da unidade de trabalho (D7 da atividade 5.8).</summary>
    void Adicionar(Usuario usuario);
}
