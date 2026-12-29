using Microsoft.IdentityModel.Tokens;

namespace ERP.Identidade.Infrastructure.Seguranca;

/// <summary>Opções do token de acesso, na seção <see cref="Secao"/> da configuração (D8 da atividade 5.6).</summary>
/// <remarks>A chave fica fora do repositório (ADR 0005, seção 5); a <see cref="ValidacaoDasOpcoesDoToken"/> recusa na inicialização a configuração ausente ou inválida.</remarks>
internal sealed class OpcoesDoToken
{
    public const string Secao = "Identidade:Token";

    public string Emissor { get; set; } = string.Empty;

    public string Publico { get; set; } = string.Empty;

    /// <summary>Chave de assinatura em Base64, com pelo menos 256 bits.</summary>
    public string Chave { get; set; } = string.Empty;

    /// <summary>A chave decodificada, a mesma na emissão e na validação do token (D4 da atividade 5.7).</summary>
    /// <remarks>Só depois da <see cref="ValidacaoDasOpcoesDoToken"/>: com a chave inválida, lança a exceção de Base64.</remarks>
    public SymmetricSecurityKey ChaveDeAssinatura() => new(Convert.FromBase64String(Chave));
}
