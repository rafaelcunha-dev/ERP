using System.Security.Cryptography;
using ERP.Identidade.Application;
using ERP.Identidade.Domain;
using ERP.Identidade.Infrastructure.Seguranca;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace ERP.Identidade.Infrastructure.Tests;

/// <summary>
/// Token de acesso (CA-E05-07; D7 e D8 da atividade 5.6): HS256, emissor e público configurados, 15 minutos e exatamente
/// o usuário e a empresa dele. Testes técnicos, sem Trait; a validação pela Api é da atividade 5.7.
/// </summary>
public class EmissorDeTokenDeAcessoTests
{
    private const string Emissor = "erp-teste";
    private const string Publico = "erp-teste-api";

    private static readonly DateTimeOffset _agora = new(2026, 12, 28, 8, 0, 0, TimeSpan.Zero);

    private readonly string _chave = NovaChave();
    private readonly Usuario _usuario = NovoUsuario();

    [Fact]
    public void O_token_e_assinado_com_HS256() =>
        Assert.Equal(SecurityAlgorithms.HmacSha256, Ler(Emitir().Valor).Alg);

    [Fact]
    public void O_token_traz_o_emissor_e_o_publico_configurados()
    {
        JsonWebToken token = Ler(Emitir().Valor);

        Assert.Equal(Emissor, token.Issuer);
        Assert.Equal(Publico, Assert.Single(token.Audiences));
    }

    [Fact]
    public void O_token_expira_15_minutos_depois_da_emissao()
    {
        TokenDeAcesso emitido = Emitir();
        JsonWebToken token = Ler(emitido.Valor);

        Assert.Equal(_agora.AddMinutes(15), emitido.ExpiraEm);
        Assert.Equal(_agora.UtcDateTime, token.IssuedAt);
        Assert.Equal(_agora.UtcDateTime, token.ValidFrom);
        Assert.Equal(_agora.AddMinutes(15).UtcDateTime, token.ValidTo);
    }

    [Fact]
    public void O_token_traz_o_usuario_e_a_empresa_dele()
    {
        JsonWebToken token = Ler(Emitir().Valor);

        Assert.Equal(_usuario.Id.ToString(), token.GetClaim(ClaimsDoToken.Usuario).Value);
        Assert.Equal(_usuario.EmpresaId.ToString(), token.GetClaim(ClaimsDoToken.Empresa).Value);
    }

    // Prova que o token não traz a senha, o hash da senha nem o token de renovação: nenhum claim além destes.
    [Fact]
    public void O_token_traz_exatamente_os_claims_previstos() =>
        Assert.Equal(
            ["aud", "exp", "iat", "iss", "nbf", "sub", "tenant_id"],
            Ler(Emitir().Valor).Claims.Select(c => c.Type).Order());

    [Fact]
    public async Task A_assinatura_confere_com_a_chave_configurada_e_nao_com_outra()
    {
        string valor = Emitir().Valor;

        Assert.True((await ValidarAsync(valor, _chave)).IsValid);
        Assert.False((await ValidarAsync(valor, NovaChave())).IsValid);
    }

    private TokenDeAcesso Emitir() =>
        new EmissorDeTokenDeAcesso(Options.Create(new OpcoesDoToken { Emissor = Emissor, Publico = Publico, Chave = _chave }))
            .Emitir(_usuario, _agora);

    private static JsonWebToken Ler(string valor) => new JsonWebTokenHandler().ReadJsonWebToken(valor);

    // Só a assinatura: o prazo é conferido acima, e a validação completa é da Api (atividade 5.7).
    private static Task<TokenValidationResult> ValidarAsync(string valor, string chave) =>
        new JsonWebTokenHandler().ValidateTokenAsync(valor, new TokenValidationParameters
        {
            ValidIssuer = Emissor,
            ValidAudience = Publico,
            ValidateLifetime = false,
            IssuerSigningKey = new SymmetricSecurityKey(Convert.FromBase64String(chave)),
        });

    private static string NovaChave() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));

    private static Usuario NovoUsuario()
    {
        Empresa empresa = Empresa.Cadastrar(BancoDeTeste.NovoCnpj(), "Empresa de Teste").Value;
        return Usuario.Cadastrar(empresa, "Usuário de Teste", BancoDeTeste.NovoEmail(), "hash-da-senha").Value;
    }
}
