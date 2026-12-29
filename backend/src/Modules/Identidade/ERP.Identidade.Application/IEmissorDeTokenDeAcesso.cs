using ERP.Identidade.Domain;

namespace ERP.Identidade.Application;

/// <summary>Emissão do token de acesso (ADR 0005, seção 4).</summary>
public interface IEmissorDeTokenDeAcesso
{
    /// <summary>Emite o token com o usuário e a empresa dele, válido por 15 minutos a partir de agora (RN-ID-11).</summary>
    TokenDeAcesso Emitir(Usuario usuario, DateTimeOffset agora);
}
