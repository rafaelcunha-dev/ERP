using System.Buffers.Text;
using ERP.Identidade.Application;
using ERP.Identidade.Domain;
using ERP.Identidade.Infrastructure.Seguranca;
using Microsoft.EntityFrameworkCore;

namespace ERP.Identidade.Infrastructure.Tests;

/// <summary>
/// Token de renovação (D8 e D9 da atividade 5.6): valor imprevisível de 256 bits e hash sempre igual para o mesmo valor;
/// no banco, só os hashes (CA-E05-06, parte do token). Testes técnicos, sem Trait.
/// </summary>
public class GeradorDeTokenDeRenovacaoTests(BancoDeTeste banco)
{
    private static readonly GeradorDeTokenDeRenovacao _gerador = new();

    private static CancellationToken Cancelamento => TestContext.Current.CancellationToken;

    [Fact]
    public void Dois_tokens_gerados_sao_diferentes_e_tem_256_bits()
    {
        TokenDeRenovacao primeiro = _gerador.Gerar();
        TokenDeRenovacao segundo = _gerador.Gerar();

        Assert.NotEqual(primeiro.Valor, segundo.Valor);
        Assert.Equal(32, Base64Url.DecodeFromChars(primeiro.Valor).Length);
    }

    [Fact]
    public void O_hash_do_mesmo_valor_e_sempre_igual_e_diferente_do_valor()
    {
        TokenDeRenovacao token = _gerador.Gerar();

        Assert.Equal(token.Hash, _gerador.CalcularHash(token.Valor));
        Assert.NotEqual(token.Valor, token.Hash);
    }

    [Fact]
    public void Valores_diferentes_tem_hashes_diferentes() =>
        Assert.NotEqual(_gerador.Gerar().Hash, _gerador.Gerar().Hash);

    // CA-E05-06, parte do token: a linha inteira, lida direto do banco, inclusive a coluna JSON dos hashes trocados.
    [Fact]
    public async Task No_banco_a_sessao_guarda_so_os_hashes_dos_tokens()
    {
        Empresa empresa = Empresa.Cadastrar(BancoDeTeste.NovoCnpj(), "Empresa de Teste").Value;
        Usuario usuario = Usuario.Cadastrar(empresa, "Usuário de Teste", BancoDeTeste.NovoEmail(), "hash-da-senha").Value;
        TokenDeRenovacao r1 = _gerador.Gerar();
        TokenDeRenovacao r2 = _gerador.Gerar();
        Sessao sessao = Sessao.Abrir(usuario, r1.Hash, DateTimeOffset.UtcNow);
        Assert.True(sessao.Renovar(r1.Hash, r2.Hash, DateTimeOffset.UtcNow).IsSuccess);
        await using (var contexto = banco.CriarContexto())
        {
            contexto.AddRange(empresa, usuario, sessao);
            await contexto.SaveChangesAsync(Cancelamento);
        }

        string linha = await LinhaGravadaAsync(sessao.Id);

        Assert.DoesNotContain(r1.Valor, linha, StringComparison.Ordinal);
        Assert.DoesNotContain(r2.Valor, linha, StringComparison.Ordinal);
        Assert.Contains(r1.Hash, linha, StringComparison.Ordinal);
        Assert.Contains(r2.Hash, linha, StringComparison.Ordinal);
    }

    private async Task<string> LinhaGravadaAsync(Guid sessaoId)
    {
        await using var contexto = banco.CriarContexto();
        return await contexto.Database
            .SqlQuery<string>($"""
                SELECT (SELECT * FROM identidade.Sessoes WHERE Id = {sessaoId} FOR JSON PATH, WITHOUT_ARRAY_WRAPPER) AS Value
                """)
            .SingleAsync(Cancelamento);
    }
}
