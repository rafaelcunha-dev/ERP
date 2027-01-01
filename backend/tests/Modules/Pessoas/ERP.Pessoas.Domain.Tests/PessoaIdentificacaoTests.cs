using ERP.SharedKernel;
using static ERP.Pessoas.Domain.Tests.CadastroPessoaTeste;

namespace ERP.Pessoas.Domain.Tests;

public class PessoaIdentificacaoTests
{
    private static readonly string _texto150 = new('a', 150);
    private static readonly string _texto151 = new('a', 151);

    // Tipo de pessoa (RN-01 · INV-01).

    [Theory]
    [Trait("CA", "CA-01")]
    [InlineData(TipoPessoa.Fisica)]
    [InlineData(TipoPessoa.Juridica)]
    public void Pessoa_e_cadastrada_com_o_tipo_informado(TipoPessoa tipo) =>
        Assert.Equal(tipo, Cadastrar(DadosPessoaValidos.Criar() with { Tipo = tipo }).Tipo);

    [Fact]
    [Trait("CA", "CA-02")]
    public void Tipo_nao_informado_e_recusado() =>
        AssertRecusado(
            DadosPessoaValidos.Criar() with { Tipo = 0 },
            "Pessoa.Tipo.Obrigatorio", "O tipo de pessoa é obrigatório.", "Tipo");

    [Fact]
    [Trait("CA", "CA-03")]
    public void Tipo_fora_do_enum_e_recusado() =>
        AssertRecusado(
            DadosPessoaValidos.Criar() with { Tipo = (TipoPessoa)99 },
            "Pessoa.Tipo.Invalido", "O tipo de pessoa é inválido.", "Tipo");

    // Nome ou razão social (RN-02 · INV-02).

    [Fact]
    [Trait("CA", "CA-04")]
    public void Nome_com_3_caracteres_e_aceito() =>
        Assert.Equal("Ana", Cadastrar(DadosPessoaValidos.Criar() with { Nome = "Ana" }).Nome);

    [Theory]
    [Trait("CA", "CA-05")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Nome_nao_informado_ou_so_com_espacos_e_recusado(string? nome) =>
        AssertRecusado(
            DadosPessoaValidos.Criar() with { Nome = nome },
            "Pessoa.Nome.Obrigatorio", "O nome ou razão social é obrigatório.", "Nome");

    [Fact]
    [Trait("CA", "CA-06")]
    public void Nome_com_2_caracteres_e_recusado() =>
        AssertRecusado(
            DadosPessoaValidos.Criar() with { Nome = "Jo" },
            "Pessoa.Nome.TamanhoMinimo", "O nome ou razão social tem no mínimo 3 caracteres.", "Nome");

    [Fact]
    [Trait("CA", "CA-07")]
    public void Nome_com_150_caracteres_e_aceito() =>
        Assert.Equal(_texto150, Cadastrar(DadosPessoaValidos.Criar() with { Nome = _texto150 }).Nome);

    [Fact]
    [Trait("CA", "CA-08")]
    public void Nome_com_151_caracteres_e_recusado() =>
        AssertRecusado(
            DadosPessoaValidos.Criar() with { Nome = _texto151 },
            "Pessoa.Nome.TamanhoMaximo", "O nome ou razão social tem no máximo 150 caracteres.", "Nome");

    [Fact]
    [Trait("CA", "CA-09")]
    public void Nome_e_guardado_sem_espacos_nas_pontas_e_sem_espacos_repetidos() =>
        Assert.Equal(
            "Maria Silva",
            Cadastrar(DadosPessoaValidos.Criar() with { Nome = "  Maria   Silva  " }).Nome);

    [Fact]
    [Trait("CA", "CA-10")]
    public void Tamanho_minimo_do_nome_e_contado_depois_da_normalizacao() =>
        AssertRecusado(
            DadosPessoaValidos.Criar() with { Nome = "   Jo   " },
            "Pessoa.Nome.TamanhoMinimo", "O nome ou razão social tem no mínimo 3 caracteres.", "Nome");

    [Fact]
    [Trait("CA", "CA-11")]
    public void Nome_preserva_acentos_maiusculas_e_minusculas() =>
        Assert.Equal(
            "José da SILVA Ção",
            Cadastrar(DadosPessoaValidos.Criar() with { Nome = "José da SILVA Ção" }).Nome);

    [Fact]
    public void Tabulacao_no_nome_nao_conta_como_espaco() =>
        Assert.Equal("Ana\t", Cadastrar(DadosPessoaValidos.Criar() with { Nome = "Ana\t" }).Nome);

    // Nome fantasia ou apelido (RN-03).

    [Theory]
    [Trait("CA", "CA-12")]
    [Trait("CA", "CA-13")]
    [InlineData(null)]
    [InlineData("   ")]
    public void Nome_fantasia_nao_informado_ou_so_com_espacos_fica_como_nao_informado(string? valor) =>
        Assert.Null(Cadastrar(DadosPessoaValidos.Criar() with { NomeFantasia = valor }).NomeFantasia);

    [Fact]
    [Trait("CA", "CA-14")]
    public void Nome_fantasia_e_guardado_normalizado() =>
        Assert.Equal(
            "Mercadinho do Zé",
            Cadastrar(DadosPessoaValidos.Criar() with { NomeFantasia = " Mercadinho  do Zé " }).NomeFantasia);

    [Fact]
    [Trait("CA", "CA-15")]
    public void Nome_fantasia_com_150_caracteres_e_aceito() =>
        Assert.Equal(
            _texto150,
            Cadastrar(DadosPessoaValidos.Criar() with { NomeFantasia = _texto150 }).NomeFantasia);

    [Fact]
    [Trait("CA", "CA-16")]
    public void Nome_fantasia_com_151_caracteres_e_recusado() =>
        AssertRecusado(
            DadosPessoaValidos.Criar() with { NomeFantasia = _texto151 },
            "Pessoa.NomeFantasia.TamanhoMaximo",
            "O nome fantasia ou apelido tem no máximo 150 caracteres.",
            "NomeFantasia");

    // RG ou inscrição estadual (RN-04).

    [Theory]
    [Trait("CA", "CA-17")]
    [Trait("CA", "CA-18")]
    [InlineData(null)]
    [InlineData("   ")]
    public void Rg_nao_informado_ou_so_com_espacos_fica_como_nao_informado(string? valor) =>
        Assert.Null(Cadastrar(DadosPessoaValidos.Criar() with { RgInscricaoEstadual = valor }).RgInscricaoEstadual);

    [Fact]
    [Trait("CA", "CA-19")]
    public void Rg_e_guardado_sem_espacos_nas_pontas() =>
        Assert.Equal(
            "12.345.678-9",
            Cadastrar(DadosPessoaValidos.Criar() with { RgInscricaoEstadual = " 12.345.678-9 " }).RgInscricaoEstadual);

    [Fact]
    [Trait("CA", "CA-20")]
    public void Rg_com_25_caracteres_e_aceito()
    {
        string valor = new('1', 25);
        Assert.Equal(valor, Cadastrar(DadosPessoaValidos.Criar() with { RgInscricaoEstadual = valor }).RgInscricaoEstadual);
    }

    [Fact]
    [Trait("CA", "CA-21")]
    public void Rg_com_26_caracteres_e_recusado() =>
        AssertRecusado(
            DadosPessoaValidos.Criar() with { RgInscricaoEstadual = new string('1', 26) },
            "Pessoa.RgInscricaoEstadual.TamanhoMaximo",
            "O RG ou inscrição estadual tem no máximo 25 caracteres.",
            "RgInscricaoEstadual");

    // Isenção de inscrição estadual (RN-05).

    [Fact]
    [Trait("CA", "CA-22")]
    public void Isencao_vem_desmarcada_por_padrao() =>
        Assert.False(Cadastrar(DadosPessoaValidos.Criar()).IsentoInscricaoEstadual);

    [Theory]
    [Trait("CA", "CA-23")]
    [InlineData(null)]
    [InlineData("12.345.678-9")]
    [InlineData("12345678901234567890123456")]
    public void Com_isencao_marcada_o_rg_fica_isento_mesmo_com_outro_valor_informado(string? valor)
    {
        Pessoa pessoa = Cadastrar(
            DadosPessoaValidos.Criar() with { IsentoInscricaoEstadual = true, RgInscricaoEstadual = valor });

        Assert.True(pessoa.IsentoInscricaoEstadual);
        Assert.Equal("ISENTO", pessoa.RgInscricaoEstadual);
    }

    [Theory]
    [Trait("CA", "CA-511")]
    [InlineData("ISENTO")]
    [InlineData("isento")]
    [InlineData(" Isento ")]
    public void Isento_digitado_com_a_isencao_desmarcada_e_recusado(string valor) =>
        AssertRecusado(
            DadosPessoaValidos.Criar() with { RgInscricaoEstadual = valor },
            "Pessoa.RgInscricaoEstadual.IsentoSemIndicacao",
            "A isenção deve ser indicada pela caixa de isenção.",
            "RgInscricaoEstadual");

    [Fact]
    [Trait("CA", "CA-513")]
    public void Texto_que_contem_isento_com_outros_caracteres_e_aceito() =>
        Assert.Equal(
            "ISENTO IE",
            Cadastrar(DadosPessoaValidos.Criar() with { RgInscricaoEstadual = "ISENTO IE" }).RgInscricaoEstadual);

    // Data de nascimento ou fundação (RN-06).

    [Fact]
    [Trait("CA", "CA-25")]
    public void Data_nao_informada_fica_como_nao_informada() =>
        Assert.Null(Cadastrar(DadosPessoaValidos.Criar()).DataNascimentoFundacao);

    [Theory]
    [Trait("CA", "CA-26")]
    [Trait("CA", "CA-470")]
    [Trait("CA", "CA-472")]
    [InlineData(1990, 5, 10)]
    [InlineData(2026, 12, 23)]
    [InlineData(1800, 1, 1)]
    public void Data_entre_1800_e_a_data_atual_e_aceita(int ano, int mes, int dia)
    {
        DateOnly data = new(ano, mes, dia);
        Assert.Equal(data, Cadastrar(DadosPessoaValidos.Criar() with { DataNascimentoFundacao = data }).DataNascimentoFundacao);
    }

    [Theory]
    [Trait("CA", "CA-471")]
    [Trait("CA", "CA-473")]
    [InlineData(2026, 12, 24)]
    [InlineData(1799, 12, 31)]
    public void Data_fora_do_intervalo_e_recusada(int ano, int mes, int dia) =>
        AssertRecusado(
            DadosPessoaValidos.Criar() with { DataNascimentoFundacao = new DateOnly(ano, mes, dia) },
            "Pessoa.DataNascimentoFundacao.ForaDoIntervalo",
            "A data de nascimento ou fundação deve estar entre 01/01/1800 e a data atual.",
            "DataNascimentoFundacao");

    // Documento conforme o tipo (RN-14, encaminhado pela atividade 3.3).

    [Theory]
    [Trait("CA", "CA-58")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("./-")]
    public void Documento_nao_informado_fica_como_nao_informado(string? documento) =>
        Assert.Null(Cadastrar(DadosPessoaValidos.Criar() with { Documento = documento }).Documento);

    [Fact]
    public void Pessoa_fisica_recebe_cpf() =>
        Assert.Equal(
            "52998224725",
            Cadastrar(DadosPessoaValidos.Criar() with { Documento = "529.982.247-25" }).Documento?.Numero);

    [Fact]
    public void Pessoa_juridica_recebe_cnpj() =>
        Assert.Equal(
            "11222333000181",
            Cadastrar(DadosPessoaValidos.Criar() with
            {
                Tipo = TipoPessoa.Juridica,
                Documento = "11.222.333/0001-81",
            }).Documento?.Numero);

    [Fact]
    public void Pessoa_juridica_com_cpf_e_recusada_pela_regra_do_cnpj() =>
        AssertRecusado(
            DadosPessoaValidos.Criar() with { Tipo = TipoPessoa.Juridica, Documento = "529.982.247-25" },
            "Documento.QuantidadeDeDigitos", "O CNPJ deve ter 14 dígitos.", "Documento");

    [Fact]
    public void Com_tipo_invalido_o_documento_nao_e_verificado() =>
        AssertRecusado(
            DadosPessoaValidos.Criar() with { Tipo = (TipoPessoa)99, Documento = "123" },
            "Pessoa.Tipo.Invalido", "O tipo de pessoa é inválido.", "Tipo");

    // Regras gerais do cadastro.

    [Fact]
    public void Recusa_traz_o_primeiro_erro_de_cada_campo_na_ordem_dos_requisitos()
    {
        Result<Pessoa> resultado = Pessoa.Cadastrar(
            DadosPessoaValidos.Criar() with { Tipo = 0, Nome = "Jo" },
            DadosPessoaValidos.Hoje, VerificacoesDoCadastro.SemValoresEmUso);

        Assert.Equal(
            [
                new Error("Pessoa.Tipo.Obrigatorio", "O tipo de pessoa é obrigatório.", field: "Tipo"),
                new Error("Pessoa.Nome.TamanhoMinimo", "O nome ou razão social tem no mínimo 3 caracteres.", field: "Nome"),
            ],
            resultado.Errors);
    }

    [Fact]
    public void Pessoa_cadastrada_recebe_um_id() =>
        Assert.NotEqual(Guid.Empty, Cadastrar(DadosPessoaValidos.Criar()).Id);
}
