using ERP.SharedKernel;

namespace ERP.Identidade.Domain;

/// <summary>CNPJ da empresa (RN-ID-01), com as regras de forma da RN-14 dos requisitos do Cadastro de Pessoas, guardado só com os dígitos.</summary>
/// <remarks>Regras copiadas do Documento do ERP.Pessoas.Domain, que a fronteira entre módulos impede de usar (D2 da atividade 5.4): uma mudança na RN-14 é feita nos dois.</remarks>
public sealed record Cnpj
{
    private const int QuantidadeDeDigitos = 14;
    private const int TamanhoMaximo = 18;

    private Cnpj(string numero) => Numero = numero;

    /// <summary>Só os dígitos, sem a máscara.</summary>
    public string Numero { get; }

    /// <summary>Cria o CNPJ, na ordem das verificações da RN-ID-01: obrigatório, somente números, quantidade de dígitos e tamanho; a unicidade é verificada fora do domínio.</summary>
    /// <remarks>Texto vazio depois de tirar a máscara conta como não informado.</remarks>
    public static Result<Cnpj> Criar(string? texto)
    {
        string comMascara = Normalizacao.AjustarEspacos(texto ?? string.Empty);
        string numero = TirarMascara(comMascara);

        if (numero.Length == 0)
        {
            return Recusa("Cnpj.Obrigatorio", "O CNPJ é obrigatório.");
        }

        if (!numero.All(char.IsAsciiDigit))
        {
            return Recusa("Cnpj.SomenteNumeros", "O CNPJ deve conter somente números.");
        }

        if (numero.Length != QuantidadeDeDigitos)
        {
            return Recusa("Cnpj.QuantidadeDeDigitos", $"O CNPJ deve ter {QuantidadeDeDigitos} dígitos.");
        }

        if (comMascara.Length > TamanhoMaximo)
        {
            return Recusa("Cnpj.TamanhoMaximo", $"O CNPJ tem no máximo {TamanhoMaximo} caracteres.");
        }

        return Result<Cnpj>.Success(new Cnpj(numero));
    }

    private static Result<Cnpj> Recusa(string codigo, string mensagem) =>
        Result<Cnpj>.Failure(new Error(codigo, mensagem));

    private static string TirarMascara(string texto) =>
        string.Concat(texto.Where(c => c is not ('.' or '/' or '-' or ' ')));
}
