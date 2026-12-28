using System.Security.Cryptography;
using ERP.Identidade.Application;
using ERP.Identidade.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace ERP.Identidade.Infrastructure.Seguranca;

/// <summary>PBKDF2 com HMAC-SHA512 (formato V3 do PasswordHasher), com as iterações recomendadas pela OWASP (ADR 0005, seção 3).</summary>
/// <remarks>Sem estado: uma instância atende várias requisições ao mesmo tempo.</remarks>
internal sealed class HashDeSenha : IHashDeSenha
{
    /// <summary>Fixas no código: decisão de segurança do ADR 0005, e não configuração de ambiente (D4 da atividade 5.6).</summary>
    internal const int Iteracoes = 210_000;

    private readonly PasswordHasher<Usuario> _hasher = new(Options.Create(new PasswordHasherOptions
    {
        IterationCount = Iteracoes,
    }));

    /// <summary>Hash de uma senha aleatória, gerado uma vez com as mesmas iterações, só para a conferência simulada (D13 da atividade 5.6).</summary>
    internal string HashFicticio { get; }

    public HashDeSenha() =>
        HashFicticio = _hasher.HashPassword(null!, Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)));

    // O PasswordHasher<T> não usa o usuário; null! evita criar um só para a chamada.
    public string Gerar(Senha senha)
    {
        ArgumentNullException.ThrowIfNull(senha);
        return _hasher.HashPassword(null!, senha.Texto);
    }

    /// <remarks>Um hash a refazer (SuccessRehashNeeded) é aceito sem ser refeito (D5 da atividade 5.6).</remarks>
    public bool Conferir(string senhaDigitada, string hash)
    {
        ArgumentNullException.ThrowIfNull(senhaDigitada);
        ArgumentNullException.ThrowIfNull(hash);
        return _hasher.VerifyHashedPassword(null!, hash, senhaDigitada) != PasswordVerificationResult.Failed;
    }

    /// <remarks>O resultado é descartado: o que importa é o custo, igual ao de uma conferência real.</remarks>
    public void SimularConferencia(string senhaDigitada)
    {
        ArgumentNullException.ThrowIfNull(senhaDigitada);
        _ = _hasher.VerifyHashedPassword(null!, HashFicticio, senhaDigitada);
    }
}
