using ERP.SharedKernel;

namespace ERP.Identidade.Domain;

/// <summary>Senha digitada (RN-ID-07): só existe validada e é usada exatamente como digitada; não é guardada, e a Application gera o hash a partir dela (D4 da atividade 5.4).</summary>
public sealed class Senha
{
    private const int TamanhoMinimo = 15;
    private const int TamanhoMaximo = 128;

    private Senha(string texto) => Texto = texto;

    /// <summary>A senha como digitada, sem normalização; usada só para gerar o hash.</summary>
    public string Texto { get; }

    /// <summary>Cria a senha: obrigatória, de 15 a 128 caracteres, cada ponto de código Unicode contado como um (RN-ID-07).</summary>
    /// <remarks>Uma senha só de espaços (U+0020) conta como não informada.</remarks>
    public static Result<Senha> Criar(string? texto)
    {
        if (texto is null || texto.All(c => c == ' '))
        {
            return Recusa("Senha.Obrigatoria", "A senha é obrigatória.");
        }

        int tamanho = texto.EnumerateRunes().Count();

        if (tamanho < TamanhoMinimo)
        {
            return Recusa("Senha.TamanhoMinimo", $"A senha tem no mínimo {TamanhoMinimo} caracteres.");
        }

        if (tamanho > TamanhoMaximo)
        {
            return Recusa("Senha.TamanhoMaximo", $"A senha tem no máximo {TamanhoMaximo} caracteres.");
        }

        return Result<Senha>.Success(new Senha(texto));
    }

    /// <summary>Não revela a senha, que nunca é exibida (RN-ID-07).</summary>
    public override string ToString() => "Senha (oculta)";

    private static Result<Senha> Recusa(string codigo, string mensagem) =>
        Result<Senha>.Failure(new Error(codigo, mensagem));
}
