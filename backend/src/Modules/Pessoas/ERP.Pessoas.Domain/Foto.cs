using ERP.SharedKernel;

namespace ERP.Pessoas.Domain;

/// <summary>Foto da pessoa (RN-08): PNG, JPEG ou WEBP, com no máximo 2.097.152 bytes, reconhecida pela assinatura do conteúdo, sem abrir a imagem (ADR 0007, seção 3).</summary>
public sealed class Foto
{
    /// <summary>Tamanho máximo da foto, em bytes (RN-08).</summary>
    public const int TamanhoMaximo = 2_097_152;

    private static readonly byte[] _assinaturaPng = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly byte[] _assinaturaJpeg = [0xFF, 0xD8, 0xFF];

    private static readonly Error _formato =
        new("Foto.Formato", "A foto deve ser uma imagem PNG, JPEG ou WEBP.");

    private static readonly Error _tamanho =
        new("Foto.Tamanho", "A foto deve ter no máximo 2 MB (2.097.152 bytes).");

    // Também usado pelo EF Core na leitura: os parâmetros têm o nome e o tipo das propriedades.
    private Foto(TipoFoto tipo, ReadOnlyMemory<byte> conteudo)
    {
        Tipo = tipo;
        Conteudo = conteudo;
    }

    public TipoFoto Tipo { get; }

    /// <summary>Cópia dos bytes recebidos: mudar o array enviado depois não muda a foto.</summary>
    public ReadOnlyMemory<byte> Conteudo { get; }

    // Ordem das verificações da RN-08: formato, depois tamanho; os dois motivos vêm juntos.
    /// <exception cref="ArgumentNullException">Bytes nulos.</exception>
    public static Result<Foto> Criar(byte[] bytes)
    {
        ArgumentNullException.ThrowIfNull(bytes);

        TipoFoto? tipo = Reconhecer(bytes);
        bool acimaDoLimite = bytes.Length > TamanhoMaximo;

        if (tipo is { } reconhecido && !acimaDoLimite)
        {
            return Result<Foto>.Success(new Foto(reconhecido, bytes.AsSpan().ToArray()));
        }

        List<Error> erros = [];
        if (tipo is null)
        {
            erros.Add(_formato);
        }

        if (acimaDoLimite)
        {
            erros.Add(_tamanho);
        }

        return Result<Foto>.Failure(erros);
    }

    // WEBP: "RIFF", quatro bytes de tamanho, não conferidos, e "WEBP".
    private static TipoFoto? Reconhecer(ReadOnlySpan<byte> bytes)
    {
        if (bytes.StartsWith(_assinaturaPng))
        {
            return TipoFoto.Png;
        }

        if (bytes.StartsWith(_assinaturaJpeg))
        {
            return TipoFoto.Jpeg;
        }

        if (bytes.Length >= 12 && bytes.StartsWith("RIFF"u8) && bytes[8..12].SequenceEqual("WEBP"u8))
        {
            return TipoFoto.Webp;
        }

        return null;
    }
}
