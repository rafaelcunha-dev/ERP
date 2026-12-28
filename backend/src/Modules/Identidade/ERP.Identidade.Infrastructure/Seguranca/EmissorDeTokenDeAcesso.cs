using ERP.Identidade.Application;
using ERP.Identidade.Domain;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace ERP.Identidade.Infrastructure.Seguranca;

/// <summary>JWT assinado com HS256, com exatamente o usuário e a empresa dele (ADR 0005, seção 4; D7 e D8 da atividade 5.6).</summary>
/// <remarks>Sem estado além das opções: uma instância atende várias requisições ao mesmo tempo.</remarks>
internal sealed class EmissorDeTokenDeAcesso : IEmissorDeTokenDeAcesso
{
    /// <summary>Fixo no código: regra de negócio da RN-ID-11, e não configuração de ambiente.</summary>
    internal static readonly TimeSpan Prazo = TimeSpan.FromMinutes(15);

    private readonly JsonWebTokenHandler _handler = new();
    private readonly string _emissor;
    private readonly string _publico;
    private readonly SigningCredentials _credenciais;

    public EmissorDeTokenDeAcesso(IOptions<OpcoesDoToken> opcoes)
    {
        ArgumentNullException.ThrowIfNull(opcoes);

        _emissor = opcoes.Value.Emissor;
        _publico = opcoes.Value.Publico;
        _credenciais = new SigningCredentials(
            new SymmetricSecurityKey(Convert.FromBase64String(opcoes.Value.Chave)),
            SecurityAlgorithms.HmacSha256);
    }

    public TokenDeAcesso Emitir(Usuario usuario, DateTimeOffset agora)
    {
        ArgumentNullException.ThrowIfNull(usuario);

        DateTimeOffset expiraEm = agora + Prazo;
        string valor = _handler.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = _emissor,
            Audience = _publico,
            IssuedAt = agora.UtcDateTime,
            NotBefore = agora.UtcDateTime,
            Expires = expiraEm.UtcDateTime,
            Claims = new Dictionary<string, object>
            {
                [ClaimsDoToken.Usuario] = usuario.Id.ToString(),
                [ClaimsDoToken.Empresa] = usuario.EmpresaId.ToString(),
            },
            SigningCredentials = _credenciais,
        });

        return new TokenDeAcesso(valor, expiraEm);
    }
}
