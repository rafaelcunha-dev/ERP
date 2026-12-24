namespace ERP.SharedKernel.Tests;

public class EntityTests
{
    private static readonly Guid _id = Guid.CreateVersion7();

    [Fact]
    public void Id_e_gerado_na_versao_7()
    {
        Assert.Equal(7, new EntidadeA().Id.Version);
    }

    [Fact]
    public void Entidades_novas_tem_ids_diferentes()
    {
        Assert.NotEqual(new EntidadeA().Id, new EntidadeA().Id);
    }

    [Fact]
    public void Entidades_do_mesmo_tipo_com_o_mesmo_id_sao_iguais()
    {
        var a = new EntidadeA(_id);
        var b = new EntidadeA(_id);

        Assert.True(a.Equals(b));
        Assert.True(a == b);
        Assert.False(a != b);
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
    }

    [Fact]
    public void Entidades_com_ids_diferentes_sao_diferentes()
    {
        var a = new EntidadeA();
        var b = new EntidadeA();

        Assert.False(a.Equals(b));
        Assert.True(a != b);
    }

    [Fact]
    public void Entidades_de_tipos_diferentes_com_o_mesmo_id_sao_diferentes()
    {
        Assert.False(new EntidadeA(_id).Equals(new EntidadeB(_id)));
    }

    [Fact]
    public void Entidade_nao_e_igual_a_null()
    {
        var a = new EntidadeA();

        Assert.False(a.Equals(null));
        Assert.False(a == null);
    }

    [Fact]
    public void Id_vazio_lanca_ArgumentException()
    {
        Assert.Throws<ArgumentException>(() => new EntidadeA(Guid.Empty));
    }

    private sealed class EntidadeA : Entity
    {
        public EntidadeA()
        {
        }

        public EntidadeA(Guid id) : base(id)
        {
        }
    }

    private sealed class EntidadeB : Entity
    {
        public EntidadeB(Guid id) : base(id)
        {
        }
    }
}
