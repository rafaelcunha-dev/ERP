using ERP.SharedKernel;

namespace ERP.Pessoas.Domain.Tests;

public class FotoTests
{
    // Assinaturas do ADR 0007, seção 3; o restante do arquivo é preenchido com zeros.
    private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly byte[] _jpeg = [0xFF, 0xD8, 0xFF];
    private static readonly byte[] _webp = [.. "RIFF"u8, 0x24, 0x00, 0x00, 0x00, .. "WEBP"u8];
    private static readonly byte[] _pdf = [.. "%PDF-1.7"u8];

    private static readonly Error _formato =
        new("Foto.Formato", "A foto deve ser uma imagem PNG, JPEG ou WEBP.");

    private static readonly Error _tamanho =
        new("Foto.Tamanho", "A foto deve ter no máximo 2 MB (2.097.152 bytes).");

    // Formatos aceitos (RN-08).

    [Fact]
    [Trait("CA", "CA-35")]
    public void Png_e_aceito() => AssertAceita(Arquivo(_png, 100), TipoFoto.Png);

    // A extensão (.jpg ou .jpeg) não chega ao domínio: o conteúdo é o mesmo.
    [Fact]
    [Trait("CA", "CA-35")]
    public void Jpeg_e_aceito() => AssertAceita(Arquivo(_jpeg, 100), TipoFoto.Jpeg);

    [Fact]
    [Trait("CA", "CA-35")]
    public void Webp_e_aceito() => AssertAceita(Arquivo(_webp, 100), TipoFoto.Webp);

    // Tamanho (RN-08).

    [Fact]
    [Trait("CA", "CA-464")]
    public void Png_com_2_097_152_bytes_e_aceito() =>
        AssertAceita(Arquivo(_png, 2_097_152), TipoFoto.Png);

    [Fact]
    [Trait("CA", "CA-465")]
    public void Png_com_2_097_153_bytes_e_recusado_so_pelo_tamanho() =>
        AssertRecusada(Arquivo(_png, 2_097_153), _tamanho);

    // Outros formatos (RN-08).

    [Fact]
    [Trait("CA", "CA-36")]
    public void Pdf_e_recusado() => AssertRecusada(Arquivo(_pdf, 100), _formato);

    // O nome do arquivo não chega à API: o PDF renomeado para "foto.png" é o mesmo conteúdo.
    [Fact]
    [Trait("CA", "CA-466")]
    public void Pdf_com_nome_de_png_e_recusado_pelo_conteudo() =>
        AssertRecusada(Arquivo(_pdf, 100), _formato);

    [Theory]
    [InlineData(new byte[] { })]
    [InlineData(new byte[] { 0xFF, 0xD8 })]
    [InlineData(new byte[] { 0x89, 0x50, 0x4E, 0x47 })]
    [InlineData(new byte[] { 0x52, 0x49, 0x46, 0x46, 0x24, 0x00, 0x00, 0x00, 0x57, 0x41, 0x56, 0x45 })]
    [InlineData(new byte[] { 0x52, 0x49, 0x46, 0x46, 0x24, 0x00, 0x00, 0x00, 0x57, 0x45, 0x42 })]
    public void Conteudo_sem_assinatura_completa_e_recusado(byte[] bytes) =>
        AssertRecusada(bytes, _formato);

    // Os dois motivos, na ordem da RN-08 (D10).
    [Fact]
    public void Pdf_acima_do_limite_recebe_as_duas_recusas_na_ordem() =>
        AssertRecusada(Arquivo(_pdf, 2_097_153), _formato, _tamanho);

    // Conteúdo guardado (D12) e erros de programação.

    [Fact]
    public void Mudar_o_array_enviado_depois_nao_muda_a_foto()
    {
        byte[] bytes = Arquivo(_png, 100);
        Foto foto = Foto.Criar(bytes).Value;

        bytes[^1] = 0xFF;

        Assert.Equal(Arquivo(_png, 100), foto.Conteudo.ToArray());
    }

    [Fact]
    public void Criar_com_nulo_lanca_ArgumentNullException() =>
        Assert.Throws<ArgumentNullException>(() => Foto.Criar(null!));

    private static byte[] Arquivo(byte[] assinatura, int tamanho)
    {
        byte[] bytes = new byte[tamanho];
        assinatura.CopyTo(bytes, 0);
        return bytes;
    }

    private static void AssertAceita(byte[] bytes, TipoFoto tipo)
    {
        Result<Foto> resultado = Foto.Criar(bytes);

        Assert.True(resultado.IsSuccess);
        Assert.Equal(tipo, resultado.Value.Tipo);
        Assert.Equal(bytes, resultado.Value.Conteudo.ToArray());
    }

    private static void AssertRecusada(byte[] bytes, params Error[] erros)
    {
        Result<Foto> resultado = Foto.Criar(bytes);

        Assert.True(resultado.IsFailure);
        Assert.Equal(erros, resultado.Errors);
    }
}
