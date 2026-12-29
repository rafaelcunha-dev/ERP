using ERP.SharedKernel;

namespace ERP.Pessoas.Domain.Tests;

public class PessoaUnicidadeTests
{
    private static readonly VerificacoesDoCadastro _tudoEmUso =
        new(EmailEmUso: true, DocumentoEmUso: true, CodigoVendedorEmUso: true);

    // Valores consultados pela Application (primeira fase).

    [Fact]
    public void Valores_para_verificar_vem_normalizados_como_sao_guardados()
    {
        ValoresUnicos valores = Pessoa.ValoresParaVerificar(DadosPessoaValidos.Criar() with
        {
            Email = " ana@empresa.com ",
            Documento = "123.456.789-09",
            Vendedor = new DadosVendedor { Codigo = " V01 " },
        });

        Assert.Equal(new ValoresUnicos("ana@empresa.com", "12345678909", "V01"), valores);
    }

    [Fact]
    public void Valores_nao_informados_nao_sao_verificados()
    {
        Assert.Equal(
            new ValoresUnicos("maria@empresa.com", null, null),
            Pessoa.ValoresParaVerificar(DadosPessoaValidos.Criar()));
        Assert.Null(
            Pessoa.ValoresParaVerificar(
                DadosPessoaValidos.Criar() with { Vendedor = new DadosVendedor { Codigo = "   " } })
            .CodigoVendedor);
    }

    [Fact]
    public void Valores_recusados_por_uma_regra_anterior_a_unicidade_nao_sao_verificados()
    {
        ValoresUnicos valores = Pessoa.ValoresParaVerificar(DadosPessoaValidos.Criar() with
        {
            Tipo = TipoPessoa.Juridica,
            Email = "ana.empresa.com",
            Documento = "12..345.678/0001-90",
            Vendedor = new DadosVendedor { Codigo = new string('V', 31) },
        });

        Assert.Equal(new ValoresUnicos(null, null, null), valores);
    }

    // Recusa de cada valor em uso (segunda fase).

    [Fact]
    public void Email_em_uso_e_recusado()
    {
        Result<Pessoa> resultado = Pessoa.Cadastrar(
            DadosPessoaValidos.Criar(), DadosPessoaValidos.Hoje,
            new VerificacoesDoCadastro(EmailEmUso: true, DocumentoEmUso: false, CodigoVendedorEmUso: false));

        Assert.Equal(
            [new Error("Pessoa.Email.JaCadastrado", "O e-mail já pertence a outra pessoa.", field: "Email")],
            resultado.Errors);
    }

    [Theory]
    [InlineData(TipoPessoa.Fisica, "12345678909", "O CPF já pertence a outra pessoa.")]
    [InlineData(TipoPessoa.Juridica, "12345678000190", "O CNPJ já pertence a outra pessoa.")]
    public void Documento_em_uso_e_recusado(TipoPessoa tipo, string documento, string mensagem)
    {
        Result<Pessoa> resultado = Pessoa.Cadastrar(
            DadosPessoaValidos.Criar() with { Tipo = tipo, Documento = documento }, DadosPessoaValidos.Hoje,
            new VerificacoesDoCadastro(EmailEmUso: false, DocumentoEmUso: true, CodigoVendedorEmUso: false));

        Assert.Equal([new Error("Pessoa.Documento.JaCadastrado", mensagem, field: "Documento")], resultado.Errors);
    }

    [Fact]
    public void Codigo_de_vendedor_em_uso_e_recusado()
    {
        Result<Pessoa> resultado = Pessoa.Cadastrar(
            DadosPessoaValidos.Criar() with { Vendedor = new DadosVendedor { Codigo = "V01" } },
            DadosPessoaValidos.Hoje,
            new VerificacoesDoCadastro(EmailEmUso: false, DocumentoEmUso: false, CodigoVendedorEmUso: true));

        Assert.Equal(
            [
                new Error(
                    "Vendedor.Codigo.JaCadastrado", "O código de vendedor já pertence a outro vendedor.",
                    field: "Vendedor.Codigo"),
            ],
            resultado.Errors);
    }

    // Um motivo por campo (RN-24, "Várias recusas").

    [Fact]
    public void Valor_em_uso_com_outra_regra_do_campo_violada_traz_so_o_erro_dessa_regra()
    {
        Result<Pessoa> resultado = Pessoa.Cadastrar(
            DadosPessoaValidos.Criar() with
            {
                Tipo = TipoPessoa.Juridica,
                Email = "ana.empresa.com",
                Documento = "12..345.678/0001-90",
                Vendedor = new DadosVendedor { Codigo = new string('V', 31) },
            },
            DadosPessoaValidos.Hoje, _tudoEmUso);

        Assert.Equal(
            [
                new Error("Pessoa.Email.FormatoInvalido", "O e-mail não está num formato válido.", field: "Email"),
                new Error("Documento.TamanhoMaximo", "O CNPJ tem no máximo 18 caracteres.", field: "Documento"),
                new Error(
                    "Vendedor.Codigo.TamanhoMaximo", "O código de vendedor tem no máximo 30 caracteres.",
                    field: "Vendedor.Codigo"),
            ],
            resultado.Errors);
    }

    [Fact]
    public void Resposta_em_uso_para_um_valor_nao_informado_e_ignorada()
    {
        Result<Pessoa> resultado = Pessoa.Cadastrar(
            DadosPessoaValidos.Criar() with { Vendedor = new DadosVendedor() }, DadosPessoaValidos.Hoje,
            new VerificacoesDoCadastro(EmailEmUso: false, DocumentoEmUso: true, CodigoVendedorEmUso: true));

        Assert.True(resultado.IsSuccess);
    }

    // Ordem entre os campos.

    [Fact]
    public void Erros_de_unicidade_vem_na_posicao_de_cada_campo()
    {
        Result<Pessoa> resultado = Pessoa.Cadastrar(
            DadosPessoaValidos.Criar() with
            {
                Nome = "Al",
                Documento = "12345678909",
                Cliente = new DadosCliente { LimiteCredito = -1m },
                Vendedor = new DadosVendedor { Codigo = "V01" },
            },
            DadosPessoaValidos.Hoje, _tudoEmUso);

        Assert.Equal(
            [
                new Error("Pessoa.Nome.TamanhoMinimo", "O nome ou razão social tem no mínimo 3 caracteres.", field: "Nome"),
                new Error("Pessoa.Email.JaCadastrado", "O e-mail já pertence a outra pessoa.", field: "Email"),
                new Error("Pessoa.Documento.JaCadastrado", "O CPF já pertence a outra pessoa.", field: "Documento"),
                new Error(
                    "Cliente.LimiteCredito.ForaDoIntervalo",
                    "O limite de crédito deve estar entre 0,00 e 9.999.999.999.999,99.",
                    field: "Cliente.LimiteCredito"),
                new Error(
                    "Vendedor.Codigo.JaCadastrado", "O código de vendedor já pertence a outro vendedor.",
                    field: "Vendedor.Codigo"),
            ],
            resultado.Errors);
    }
}
