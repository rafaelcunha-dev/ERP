using System.Buffers.Binary;
using ERP.Identidade.Domain;
using ERP.Identidade.Infrastructure.Seguranca;
using Microsoft.EntityFrameworkCore;

namespace ERP.Identidade.Infrastructure.Tests;

/// <summary>
/// Hash de senha (D4 e D5 da atividade 5.6; ADR 0005, seção 3): a conferência compara exatamente o texto digitado, e o
/// hash registra as iterações configuradas. Testes técnicos, apoiados no CA-E05-06, sem Trait.
/// </summary>
public class HashDeSenhaTests(BancoDeTeste banco)
{
    private const string TextoDaSenha = "cavalo bateria grampo";

    private static readonly HashDeSenha _hash = new();

    private static CancellationToken Cancelamento => TestContext.Current.CancellationToken;

    [Fact]
    public void O_hash_confere_com_a_mesma_senha() =>
        Assert.True(_hash.Conferir(TextoDaSenha, _hash.Gerar(NovaSenha())));

    [Theory]
    [InlineData("cavalo bateria grampa")]
    [InlineData("Cavalo Bateria Grampo")]
    [InlineData("cavalo bateria grampo ")]
    [InlineData("")]
    public void O_hash_nao_confere_com_outro_texto(string senhaDigitada) =>
        Assert.False(_hash.Conferir(senhaDigitada, _hash.Gerar(NovaSenha())));

    [Fact]
    public void A_mesma_senha_gera_hashes_diferentes() =>
        Assert.NotEqual(_hash.Gerar(NovaSenha()), _hash.Gerar(NovaSenha()));

    [Fact]
    public void O_hash_registra_as_iteracoes_configuradas() =>
        Assert.Equal(210_000u, IteracoesDo(_hash.Gerar(NovaSenha())));

    // D13: a conferência simulada tem o custo de uma real porque o hash fictício tem as mesmas iterações (CA-ID-53).
    [Fact]
    public void A_conferencia_simulada_usa_um_hash_com_as_iteracoes_configuradas()
    {
        _hash.SimularConferencia(TextoDaSenha);

        Assert.Equal(210_000u, IteracoesDo(_hash.HashFicticio));
        Assert.False(_hash.Conferir(TextoDaSenha, _hash.HashFicticio));
    }

    // CA-E05-06, parte da senha: lido direto da coluna, sem o EF Core montar o usuário.
    [Fact]
    public async Task No_banco_dois_usuarios_com_a_mesma_senha_tem_hashes_diferentes_sem_a_senha()
    {
        Empresa empresa = Empresa.Cadastrar(BancoDeTeste.NovoCnpj(), "Empresa de Teste").Value;
        Usuario primeiro = NovoUsuario(empresa);
        Usuario segundo = NovoUsuario(empresa);
        await using (var contexto = banco.CriarContexto())
        {
            contexto.AddRange(empresa, primeiro, segundo);
            await contexto.SaveChangesAsync(Cancelamento);
        }

        string hashDoPrimeiro = await HashGravadoAsync(primeiro.Id);
        string hashDoSegundo = await HashGravadoAsync(segundo.Id);

        Assert.NotEqual(hashDoPrimeiro, hashDoSegundo);
        Assert.All([hashDoPrimeiro, hashDoSegundo], hash =>
        {
            Assert.DoesNotContain(TextoDaSenha, hash, StringComparison.OrdinalIgnoreCase);
            Assert.Equal(210_000u, IteracoesDo(hash));
            Assert.True(_hash.Conferir(TextoDaSenha, hash));
        });
    }

    private static Senha NovaSenha() => Senha.Criar(TextoDaSenha).Value;

    private static Usuario NovoUsuario(Empresa empresa) =>
        Usuario.Cadastrar(empresa, "Usuário de Teste", BancoDeTeste.NovoEmail(), _hash.Gerar(NovaSenha())).Value;

    // Formato V3: marcador (1 byte), PRF (4 bytes) e iterações (4 bytes, big-endian), seguidos do sal e da chave derivada.
    private static uint IteracoesDo(string hash) =>
        BinaryPrimitives.ReadUInt32BigEndian(Convert.FromBase64String(hash).AsSpan(5, 4));

    private async Task<string> HashGravadoAsync(Guid usuarioId)
    {
        await using var contexto = banco.CriarContexto();
        return await contexto.Database
            .SqlQuery<string>($"SELECT HashDaSenha AS Value FROM identidade.Usuarios WHERE Id = {usuarioId}")
            .SingleAsync(Cancelamento);
    }
}
