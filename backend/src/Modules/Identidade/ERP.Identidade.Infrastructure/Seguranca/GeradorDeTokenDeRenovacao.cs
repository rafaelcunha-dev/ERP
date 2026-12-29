using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using ERP.Identidade.Application;

namespace ERP.Identidade.Infrastructure.Seguranca;

/// <summary>Token opaco de 256 bits aleatórios, com o hash SHA-256 sem sal (D8 e D9 da atividade 5.6).</summary>
/// <remarks>
/// Hash rápido e sempre igual para o mesmo valor, para a busca da sessão pelo hash; os 256 bits aleatórios dispensam o
/// hash lento e o sal, necessários só para senhas, que as pessoas escolhem.
/// </remarks>
internal sealed class GeradorDeTokenDeRenovacao : IGeradorDeTokenDeRenovacao
{
    internal const int Bytes = 32;

    public TokenDeRenovacao Gerar()
    {
        string valor = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(Bytes));
        return new TokenDeRenovacao(valor, CalcularHash(valor));
    }

    public string CalcularHash(string valor)
    {
        ArgumentNullException.ThrowIfNull(valor);
        return Base64Url.EncodeToString(SHA256.HashData(Encoding.UTF8.GetBytes(valor)));
    }
}
