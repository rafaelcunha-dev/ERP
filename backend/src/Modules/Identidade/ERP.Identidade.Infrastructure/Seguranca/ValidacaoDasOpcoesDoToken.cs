using System.Security.Cryptography;
using Microsoft.Extensions.Options;

namespace ERP.Identidade.Infrastructure.Seguranca;

/// <summary>Recusa, na inicialização da Api, a configuração do token ausente ou inválida (ADR 0005, seção 5; D5 e D6 da atividade 5.7).</summary>
/// <remarks>As mensagens dão o nome da configuração e nunca o valor configurado.</remarks>
internal sealed class ValidacaoDasOpcoesDoToken : IValidateOptions<OpcoesDoToken>
{
    /// <summary>256 bits, o mínimo da chave do HS256 (ADR 0005, seção 4).</summary>
    internal const int TamanhoMinimoDaChaveEmBytes = 32;

    public ValidateOptionsResult Validate(string? name, OpcoesDoToken options)
    {
        ArgumentNullException.ThrowIfNull(options);

        ValidateOptionsResultBuilder resultado = new();

        if (string.IsNullOrWhiteSpace(options.Emissor))
        {
            resultado.AddError(Ausente(nameof(OpcoesDoToken.Emissor)));
        }

        if (string.IsNullOrWhiteSpace(options.Publico))
        {
            resultado.AddError(Ausente(nameof(OpcoesDoToken.Publico)));
        }

        if (string.IsNullOrWhiteSpace(options.Chave))
        {
            resultado.AddError(Ausente(nameof(OpcoesDoToken.Chave)));
        }
        else if (!ChaveValida(options.Chave))
        {
            resultado.AddError(
                $"A configuração {OpcoesDoToken.Secao}:{nameof(OpcoesDoToken.Chave)} é inválida: use 256 bits aleatórios em Base64 (ver o README).");
        }

        return resultado.Build();
    }

    private static string Ausente(string nome) => $"A configuração {OpcoesDoToken.Secao}:{nome} está ausente.";

    /// <summary>Base64 com pelo menos 32 bytes; a cópia decodificada é apagada antes de sair.</summary>
    private static bool ChaveValida(string chave)
    {
        byte[] bytes = new byte[chave.Length];
        try
        {
            return Convert.TryFromBase64String(chave, bytes, out int tamanho) && tamanho >= TamanhoMinimoDaChaveEmBytes;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(bytes);
        }
    }
}
