using Microsoft.IdentityModel.Tokens;

namespace ERP.Identidade.Infrastructure.Seguranca;

/// <summary>
/// Parâmetros com que a Api confere o token de acesso, montados das mesmas opções da emissão (ADR 0005, seção 4; D4 e D7 da
/// atividade 5.7): emissor, público, assinatura com a mesma chave, só HS256 e prazo sem tolerância de relógio.
/// </summary>
/// <remarks>
/// Os valores true já são o padrão; ficam escritos para a revisão ver o que é conferido. O prazo é conferido com o relógio do
/// sistema, porque o IdentityModel 8.26.0 não expõe o TimeProvider; a emissão usa o TimeProvider do DI (D12 da atividade 5.6).
/// </remarks>
internal static class ParametrosDeValidacaoDoToken
{
    public static TokenValidationParameters Criar(OpcoesDoToken opcoes)
    {
        ArgumentNullException.ThrowIfNull(opcoes);

        return new TokenValidationParameters
        {
            ValidIssuer = opcoes.Emissor,
            ValidAudience = opcoes.Publico,
            IssuerSigningKey = opcoes.ChaveDeAssinatura(),
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateIssuerSigningKey = true,
            ValidateLifetime = true,
            RequireExpirationTime = true,
            RequireSignedTokens = true,
            ClockSkew = TimeSpan.Zero, // RN-ID-11: prazo exato de 15 minutos (CA-ID-63 e CA-ID-64).
        };
    }
}
