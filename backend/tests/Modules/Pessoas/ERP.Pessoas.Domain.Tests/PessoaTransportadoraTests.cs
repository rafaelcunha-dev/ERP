using static ERP.Pessoas.Domain.Tests.CadastroPessoaTeste;

namespace ERP.Pessoas.Domain.Tests;

public class PessoaTransportadoraTests
{
    private static DadosCadastroPessoa ComTransportadora(DadosTransportadora transportadora) =>
        DadosPessoaValidos.Criar() with { Transportadora = transportadora };

    // Padrões e dados guardados (RN-19).

    [Fact]
    [Trait("CA", "CA-134")]
    public void Transportadora_sem_dados_fica_sem_contato_e_sem_site()
    {
        Transportadora? transportadora = Cadastrar(ComTransportadora(new DadosTransportadora())).Transportadora;

        Assert.NotNull(transportadora);
        Assert.Null(transportadora.ContatoResponsavel);
        Assert.Null(transportadora.SiteRastreio);
    }

    [Fact]
    [Trait("CA", "CA-135")]
    public void Contato_e_site_informados_sao_guardados_na_transportadora()
    {
        Transportadora? transportadora = Cadastrar(ComTransportadora(new DadosTransportadora
        {
            ContatoResponsavel = "Roberto (Gerente de Frota)",
            SiteRastreio = "www.jadlog.com.br/rastreio",
        })).Transportadora;

        Assert.NotNull(transportadora);
        Assert.Equal("Roberto (Gerente de Frota)", transportadora.ContatoResponsavel);
        Assert.Equal("www.jadlog.com.br/rastreio", transportadora.SiteRastreio);
    }

    // Contato responsável (RN-19): normalização da RN-02.

    [Fact]
    [Trait("CA", "CA-136")]
    public void Contato_responsavel_e_guardado_normalizado() =>
        Assert.Equal(
            "Roberto Silva",
            Cadastrar(ComTransportadora(new DadosTransportadora { ContatoResponsavel = " Roberto  Silva " }))
                .Transportadora?.ContatoResponsavel);

    [Fact]
    public void Contato_responsavel_so_com_espacos_fica_como_nao_informado() =>
        Assert.Null(
            Cadastrar(ComTransportadora(new DadosTransportadora { ContatoResponsavel = "   " })).Transportadora?.ContatoResponsavel);

    [Fact]
    [Trait("CA", "CA-479")]
    public void Contato_responsavel_com_100_caracteres_e_aceito()
    {
        string contato = new('a', 100);
        Assert.Equal(
            contato,
            Cadastrar(ComTransportadora(new DadosTransportadora { ContatoResponsavel = contato })).Transportadora?.ContatoResponsavel);
    }

    [Fact]
    [Trait("CA", "CA-137")]
    public void Contato_responsavel_com_101_caracteres_e_recusado() =>
        AssertRecusado(
            ComTransportadora(new DadosTransportadora { ContatoResponsavel = new string('a', 101) }),
            "Transportadora.ContatoResponsavel.TamanhoMaximo", "O contato responsável tem no máximo 100 caracteres.", "Transportadora.ContatoResponsavel");

    // Site de rastreio (RN-19): só os espaços das pontas são removidos.

    [Fact]
    [Trait("CA", "CA-138")]
    public void Site_e_guardado_sem_os_espacos_das_pontas() =>
        Assert.Equal(
            "www.jadlog.com.br/rastreio",
            Cadastrar(ComTransportadora(new DadosTransportadora { SiteRastreio = " www.jadlog.com.br/rastreio " }))
                .Transportadora?.SiteRastreio);

    [Fact]
    public void Site_mantem_os_espacos_repetidos_do_meio() =>
        Assert.Equal(
            "www.exemplo.com/a  b",
            Cadastrar(ComTransportadora(new DadosTransportadora { SiteRastreio = " www.exemplo.com/a  b " }))
                .Transportadora?.SiteRastreio);

    [Fact]
    [Trait("CA", "CA-480")]
    public void Site_com_150_caracteres_e_aceito()
    {
        string site = new('a', 150);
        Assert.Equal(site, Cadastrar(ComTransportadora(new DadosTransportadora { SiteRastreio = site })).Transportadora?.SiteRastreio);
    }

    [Fact]
    [Trait("CA", "CA-139")]
    public void Site_com_151_caracteres_e_recusado() =>
        AssertRecusado(
            ComTransportadora(new DadosTransportadora { SiteRastreio = new string('a', 151) }),
            "Transportadora.SiteRastreio.TamanhoMaximo", "O site de rastreio tem no máximo 150 caracteres.", "Transportadora.SiteRastreio");

    [Fact]
    [Trait("CA", "CA-140")]
    public void Site_so_com_espacos_fica_como_nao_informado() =>
        Assert.Null(Cadastrar(ComTransportadora(new DadosTransportadora { SiteRastreio = "   " })).Transportadora?.SiteRastreio);
}
