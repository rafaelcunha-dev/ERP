namespace ERP.Pessoas.Domain.Tests;

public class FotoPessoaTests
{
    // Foto guardada da pessoa (D14 e D15 da atividade 6.7): o Id é o da pessoa, e a troca substitui a foto.

    private static readonly Foto _png = CriarFoto([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);
    private static readonly Foto _jpeg = CriarFoto([0xFF, 0xD8, 0xFF]);

    [Fact]
    public void Criacao_guarda_o_id_da_pessoa_e_a_foto()
    {
        Guid pessoaId = Guid.CreateVersion7();

        FotoPessoa fotoPessoa = FotoPessoa.Criar(pessoaId, _png);

        Assert.Equal(pessoaId, fotoPessoa.Id);
        Assert.Same(_png, fotoPessoa.Foto);
    }

    [Fact]
    public void Troca_substitui_a_foto_e_mantem_o_id()
    {
        Guid pessoaId = Guid.CreateVersion7();
        FotoPessoa fotoPessoa = FotoPessoa.Criar(pessoaId, _png);

        fotoPessoa.Trocar(_jpeg);

        Assert.Equal(pessoaId, fotoPessoa.Id);
        Assert.Same(_jpeg, fotoPessoa.Foto);
    }

    [Fact]
    public void Criar_com_id_vazio_lanca_ArgumentException() =>
        Assert.Throws<ArgumentException>(() => FotoPessoa.Criar(Guid.Empty, _png));

    [Fact]
    public void Criar_com_foto_nula_lanca_ArgumentNullException() =>
        Assert.Throws<ArgumentNullException>(() => FotoPessoa.Criar(Guid.CreateVersion7(), null!));

    [Fact]
    public void Trocar_com_foto_nula_lanca_ArgumentNullException() =>
        Assert.Throws<ArgumentNullException>(() => FotoPessoa.Criar(Guid.CreateVersion7(), _png).Trocar(null!));

    private static Foto CriarFoto(byte[] bytes) => Foto.Criar(bytes).Value;
}
