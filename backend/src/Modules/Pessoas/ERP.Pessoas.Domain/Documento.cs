using ERP.SharedKernel;

namespace ERP.Pessoas.Domain;

/// <summary>Documento da pessoa (RN-14): CPF para pessoa física ou CNPJ para pessoa jurídica, guardado só com os dígitos.</summary>
public sealed record Documento
{
    private Documento(string numero) => Numero = numero;

    /// <summary>Só os dígitos, sem a máscara.</summary>
    public string Numero { get; }

    /// <summary>Indica se o texto fica vazio depois de tirar a máscara, ou seja, se o documento não foi informado.</summary>
    public static bool EstaVazio(string? texto) => texto is null || TirarMascara(texto).Length == 0;

    /// <exception cref="ArgumentException">Texto vazio depois de tirar a máscara: consulte EstaVazio antes.</exception>
    public static Result<Documento> CriarCpf(string texto) => Criar(texto, "CPF", digitos: 11, tamanhoMaximo: 14);

    /// <exception cref="ArgumentException">Texto vazio depois de tirar a máscara: consulte EstaVazio antes.</exception>
    public static Result<Documento> CriarCnpj(string texto) => Criar(texto, "CNPJ", digitos: 14, tamanhoMaximo: 18);

    // Ordem das verificações da RN-14: somente números, quantidade de dígitos e tamanho.
    private static Result<Documento> Criar(string texto, string nome, int digitos, int tamanhoMaximo)
    {
        ArgumentNullException.ThrowIfNull(texto);
        if (EstaVazio(texto))
        {
            throw new ArgumentException("Documento vazio: consulte EstaVazio antes de criar.", nameof(texto));
        }

        string comMascara = AjustarEspacos(texto);
        string numero = TirarMascara(comMascara);

        if (!numero.All(char.IsAsciiDigit))
        {
            return Result<Documento>.Failure(
                new Error("Documento.SomenteNumeros", $"O {nome} deve conter somente números."));
        }

        if (numero.Length != digitos)
        {
            return Result<Documento>.Failure(
                new Error("Documento.QuantidadeDeDigitos", $"O {nome} deve ter {digitos} dígitos."));
        }

        if (comMascara.Length > tamanhoMaximo)
        {
            return Result<Documento>.Failure(
                new Error("Documento.TamanhoMaximo", $"O {nome} tem no máximo {tamanhoMaximo} caracteres."));
        }

        return Result<Documento>.Success(new Documento(numero));
    }

    // Normalização da RN-02: tira os espaços das pontas e junta os repetidos do meio.
    private static string AjustarEspacos(string texto) =>
        string.Join(' ', texto.Split(' ', StringSplitOptions.RemoveEmptyEntries));

    private static string TirarMascara(string texto) =>
        string.Concat(texto.Where(c => c is not ('.' or '/' or '-' or ' ')));
}
