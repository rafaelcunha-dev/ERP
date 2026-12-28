using System.Security.Cryptography;
using ERP.Identidade.Application;
using ERP.Identidade.Domain;
using ERP.Identidade.Infrastructure.Seguranca;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace ERP.Identidade.Infrastructure.Tests;

/// <summary>
/// Parâmetros de validação do token (D4 e D7 da atividade 5.7; ADR 0005, seção 4): o token do emissor é aceito, com o usuário e
/// a empresa, e os parâmetros conferem emissor, público, chave, só HS256 e prazo sem tolerância. Testes técnicos, sem Trait; as
/// recusas pela Api (CA-E05-11) ficam no ERP.Api.Tests.
/// </summary>
public class ParametrosDeValidacaoDoTokenTests
{
    private const string Emissor = "erp-teste";
    private const string Publico = "erp-teste-api";

    private readonly OpcoesDoToken _opcoes = new()
    {
        Emissor = Emissor,
        Publico = Publico,
        Chave = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)),
    };

    // Emitido agora: a validação confere o prazo com o relógio do sistema (D7).
    [Fact]
    public async Task O_token_do_emissor_e_aceito_com_o_usuario_e_a_empresa()
    {
        Usuario usuario = NovoUsuario();
        string valor = new EmissorDeTokenDeAcesso(Options.Create(_opcoes)).Emitir(usuario, DateTimeOffset.UtcNow).Valor;

        TokenValidationResult resultado = await new JsonWebTokenHandler().ValidateTokenAsync(valor, Criar());

        Assert.True(resultado.IsValid, resultado.Exception?.Message);
        Assert.Equal(usuario.Id.ToString(), resultado.Claims[ClaimsDoToken.Usuario]);
        Assert.Equal(usuario.EmpresaId.ToString(), resultado.Claims[ClaimsDoToken.Empresa]);
    }

    [Fact]
    public void Conferem_o_emissor_o_publico_e_a_chave_das_opcoes()
    {
        TokenValidationParameters parametros = Criar();

        Assert.Equal(Emissor, parametros.ValidIssuer);
        Assert.Equal(Publico, parametros.ValidAudience);
        Assert.Equal(Convert.FromBase64String(_opcoes.Chave), Assert.IsType<SymmetricSecurityKey>(parametros.IssuerSigningKey).Key);
    }

    [Fact]
    public void Aceitam_so_o_HS256() =>
        Assert.Equal([SecurityAlgorithms.HmacSha256], Criar().ValidAlgorithms);

    [Fact]
    public void Nao_tem_tolerancia_de_relogio() =>
        Assert.Equal(TimeSpan.Zero, Criar().ClockSkew);

    [Fact]
    public void Exigem_assinatura_prazo_emissor_publico_e_chave()
    {
        TokenValidationParameters parametros = Criar();

        Assert.True(parametros.ValidateIssuer);
        Assert.True(parametros.ValidateAudience);
        Assert.True(parametros.ValidateIssuerSigningKey);
        Assert.True(parametros.ValidateLifetime);
        Assert.True(parametros.RequireExpirationTime);
        Assert.True(parametros.RequireSignedTokens);
    }

    private TokenValidationParameters Criar() => ParametrosDeValidacaoDoToken.Criar(_opcoes);

    private static Usuario NovoUsuario()
    {
        Empresa empresa = Empresa.Cadastrar(BancoDeTeste.NovoCnpj(), "Empresa de Teste").Value;
        return Usuario.Cadastrar(empresa, "Usuário de Teste", BancoDeTeste.NovoEmail(), "hash-da-senha").Value;
    }
}
