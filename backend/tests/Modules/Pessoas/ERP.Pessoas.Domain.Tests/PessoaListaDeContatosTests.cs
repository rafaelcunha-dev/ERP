using ERP.SharedKernel;
using static ERP.Pessoas.Domain.Tests.CadastroPessoaTeste;

namespace ERP.Pessoas.Domain.Tests;

public class PessoaListaDeContatosTests
{
    // Lista de contatos (RN-23): opcional, sem contato principal.

    [Fact]
    [Trait("CA", "CA-217")]
    public void Cadastro_sem_contato_e_aceito_e_a_pessoa_fica_sem_contatos() =>
        Assert.Empty(Cadastrar(DadosPessoaValidos.Criar()).Contatos);

    [Fact]
    [Trait("CA", "CA-222")]
    public void Contato_so_com_o_nome_e_aceito()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar());

        Result<Contato> resultado = pessoa.IncluirContato(DadosContatoValidos.Criar());

        Assert.True(resultado.IsSuccess);
        Contato contato = resultado.Value;
        Assert.Equal([contato], pessoa.Contatos);
        Assert.Equal("Carlos Silva", contato.Nome);
        Assert.Null(contato.Departamento);
        Assert.Null(contato.Email);
        Assert.Null(contato.Celular);
        Assert.Null(contato.Telefone);
    }

    [Fact]
    [Trait("CA", "CA-218")]
    public void Novo_contato_entra_na_lista_depois_dos_existentes()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar());
        Contato a = Incluido(pessoa, Dados("A"));

        Contato b = Incluido(pessoa, Dados("B"));

        Assert.Equal([a, b], pessoa.Contatos);
    }

    [Fact]
    public void Cadastro_com_contatos_os_inclui_na_ordem_da_lista()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar() with { Contatos = [Dados("A"), Dados("B")] });

        Assert.Equal(["A", "B"], pessoa.Contatos.Select(c => c.Nome));
    }

    [Fact]
    public void Contato_recusado_nao_e_incluido()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar());

        Result<Contato> resultado = pessoa.IncluirContato(DadosContatoValidos.Criar() with { Nome = null });

        Assert.True(resultado.IsFailure);
        Assert.Empty(pessoa.Contatos);
    }

    // Alteração e remoção (RN-23): sem afetar a pessoa nem os demais contatos.

    [Fact]
    [Trait("CA", "CA-219")]
    public void Alterar_o_departamento_de_um_contato_nao_muda_os_demais_nem_a_pessoa()
    {
        (Pessoa pessoa, Contato a, Contato b) = ComDoisContatos();

        Result resultado = pessoa.AlterarContato(a.Id, Dados("A") with { Departamento = "Financeiro" });

        Assert.True(resultado.IsSuccess);
        Assert.Same(a, pessoa.Contatos[0]);
        Assert.Equal("Financeiro", a.Departamento);
        Assert.Equal("B", b.Nome);
        Assert.Null(b.Departamento);
        Assert.Equal("maria@empresa.com", pessoa.Email);
    }

    [Fact]
    public void Alteracao_com_dados_invalidos_e_recusada_e_nao_altera_o_contato()
    {
        (Pessoa pessoa, Contato a, _) = ComDoisContatos();

        AssertRecusado(
            pessoa.AlterarContato(a.Id, Dados("A") with { Email = "carlos@" }),
            "Contato.Email.FormatoInvalido", "O e-mail do contato não está num formato válido.", "Email");
        Assert.Null(a.Email);
    }

    [Fact]
    [Trait("CA", "CA-220")]
    public void Remover_um_contato_preserva_os_demais()
    {
        (Pessoa pessoa, Contato a, Contato b) = ComDoisContatos();

        Result resultado = pessoa.RemoverContato(a.Id);

        Assert.True(resultado.IsSuccess);
        Assert.Equal([b], pessoa.Contatos);
        Assert.Equal("B", b.Nome);
    }

    [Fact]
    [Trait("CA", "CA-221")]
    public void Remover_o_unico_contato_deixa_a_pessoa_sem_contatos()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar());
        Contato a = Incluido(pessoa, Dados("A"));

        Result resultado = pessoa.RemoverContato(a.Id);

        Assert.True(resultado.IsSuccess);
        Assert.Empty(pessoa.Contatos);
    }

    // Contato inexistente (forma, A4): recusa, não exceção; os dados não são validados.

    [Fact]
    public void Alterar_contato_inexistente_e_recusado()
    {
        (Pessoa pessoa, _, _) = ComDoisContatos();

        AssertRecusado(
            pessoa.AlterarContato(Guid.CreateVersion7(), new DadosContato()),
            "Contato.NaoEncontrado", "O contato não foi encontrado.", campo: null);
    }

    [Fact]
    public void Remover_contato_inexistente_e_recusado()
    {
        (Pessoa pessoa, Contato a, Contato b) = ComDoisContatos();

        AssertRecusado(
            pessoa.RemoverContato(Guid.CreateVersion7()),
            "Contato.NaoEncontrado", "O contato não foi encontrado.", campo: null);
        Assert.Equal([a, b], pessoa.Contatos);
    }

    // Nome (RN-23): obrigatório, normalizado (RN-02), até 100 caracteres, sem mínimo.

    [Theory]
    [Trait("CA", "CA-223")]
    [Trait("CA", "CA-225")]
    [InlineData(null)]
    [InlineData("   ")]
    public void Contato_sem_nome_e_recusado(string? nome) =>
        AssertContatoRecusado(
            DadosContatoValidos.Criar() with { Nome = nome },
            "Contato.Nome.Obrigatorio", "O nome do contato é obrigatório.", "Nome");

    [Fact]
    [Trait("CA", "CA-224")]
    public void Nome_e_guardado_normalizado() =>
        Assert.Equal("Carlos Silva", Incluido(DadosContatoValidos.Criar() with { Nome = " Carlos  Silva " }).Nome);

    [Theory]
    [Trait("CA", "CA-226")]
    [Trait("CA", "CA-227")]
    [InlineData(1)]
    [InlineData(100)]
    public void Nome_com_1_a_100_caracteres_e_aceito(int tamanho) =>
        Assert.Equal(Texto(tamanho), Incluido(DadosContatoValidos.Criar() with { Nome = Texto(tamanho) }).Nome);

    [Fact]
    [Trait("CA", "CA-228")]
    public void Nome_com_101_caracteres_e_recusado() =>
        AssertContatoRecusado(
            DadosContatoValidos.Criar() with { Nome = Texto(101) },
            "Contato.Nome.TamanhoMaximo", "O nome do contato tem no máximo 100 caracteres.", "Nome");

    // Departamento (RN-23): opcional, normalizado (RN-02), até 50 caracteres.

    [Fact]
    [Trait("CA", "CA-229")]
    public void Departamento_e_guardado_normalizado() =>
        Assert.Equal("Compras", Incluido(DadosContatoValidos.Criar() with { Departamento = " Compras " }).Departamento);

    [Fact]
    [Trait("CA", "CA-230")]
    public void Departamento_so_com_espacos_fica_sem_departamento() =>
        Assert.Null(Incluido(DadosContatoValidos.Criar() with { Departamento = "   " }).Departamento);

    [Fact]
    [Trait("CA", "CA-231")]
    public void Departamento_com_50_caracteres_e_aceito() =>
        Assert.Equal(Texto(50), Incluido(DadosContatoValidos.Criar() with { Departamento = Texto(50) }).Departamento);

    [Fact]
    [Trait("CA", "CA-232")]
    public void Departamento_com_51_caracteres_e_recusado() =>
        AssertContatoRecusado(
            DadosContatoValidos.Criar() with { Departamento = Texto(51) },
            "Contato.Departamento.TamanhoMaximo", "O departamento tem no máximo 50 caracteres.", "Departamento");

    // E-mail (RN-23): opcional, normalizado (RN-02), até 100 caracteres, com formato; não é único.

    [Fact]
    [Trait("CA", "CA-233")]
    public void Email_e_guardado_normalizado_e_como_informado() =>
        Assert.Equal(
            "Carlos@Empresa.com",
            Incluido(DadosContatoValidos.Criar() with { Email = " Carlos@Empresa.com " }).Email);

    [Fact]
    [Trait("CA", "CA-234")]
    public void Email_so_com_espacos_fica_sem_email() =>
        Assert.Null(Incluido(DadosContatoValidos.Criar() with { Email = "   " }).Email);

    [Fact]
    [Trait("CA", "CA-235")]
    public void Email_com_100_caracteres_e_aceito() =>
        Assert.Equal(EmailCom(100), Incluido(DadosContatoValidos.Criar() with { Email = EmailCom(100) }).Email);

    [Fact]
    [Trait("CA", "CA-236")]
    public void Email_com_101_caracteres_e_recusado() =>
        AssertContatoRecusado(
            DadosContatoValidos.Criar() with { Email = EmailCom(101) },
            "Contato.Email.TamanhoMaximo", "O e-mail do contato tem no máximo 100 caracteres.", "Email");

    [Fact]
    [Trait("CA", "CA-237")]
    public void Email_fora_do_formato_e_recusado() =>
        AssertContatoRecusado(
            DadosContatoValidos.Criar() with { Email = "carlos@" },
            "Contato.Email.FormatoInvalido", "O e-mail do contato não está num formato válido.", "Email");

    [Fact]
    [Trait("CA", "CA-238")]
    public void Email_repetido_em_outro_contato_da_pessoa_e_aceito()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar());
        Incluido(pessoa, Dados("A") with { Email = "financeiro@empresa.com" });

        Contato b = Incluido(pessoa, Dados("B") with { Email = "financeiro@empresa.com" });

        Assert.Equal("financeiro@empresa.com", b.Email);
    }

    [Fact]
    [Trait("CA", "CA-239")]
    public void Email_igual_ao_da_pessoa_e_aceito()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar() with { Email = "financeiro@empresa.com" });

        Contato contato = Incluido(pessoa, Dados("A") with { Email = "financeiro@empresa.com" });

        Assert.Equal("financeiro@empresa.com", contato.Email);
    }

    // Celular e telefone (RN-23, com as regras da RN-07): normalizados, tamanho contado e só depois sem máscara.

    [Theory]
    [Trait("CA", "CA-241")]
    [Trait("CA", "CA-462")]
    [InlineData("(98) 99999-1234")]
    [InlineData(" (98) 99999-1234 ")]
    public void Celular_e_guardado_sem_mascara(string celular) =>
        Assert.Equal("98999991234", Incluido(DadosContatoValidos.Criar() with { Celular = celular }).Celular);

    [Fact]
    [Trait("CA", "CA-242")]
    public void Telefone_e_guardado_sem_mascara() =>
        Assert.Equal("9832221234", Incluido(DadosContatoValidos.Criar() with { Telefone = "(98) 3222-1234" }).Telefone);

    [Fact]
    [Trait("CA", "CA-243")]
    public void Celular_e_telefone_so_com_espacos_ficam_como_nao_informados()
    {
        Contato contato = Incluido(DadosContatoValidos.Criar() with { Celular = "   ", Telefone = "   " });

        Assert.Null(contato.Celular);
        Assert.Null(contato.Telefone);
    }

    [Fact]
    [Trait("CA", "CA-244")]
    public void Celular_com_15_caracteres_e_aceito() =>
        Assert.Equal(
            new string('1', 15),
            Incluido(DadosContatoValidos.Criar() with { Celular = new string('1', 15) }).Celular);

    [Fact]
    [Trait("CA", "CA-245")]
    public void Celular_com_16_caracteres_e_recusado() =>
        AssertContatoRecusado(
            DadosContatoValidos.Criar() with { Celular = new string('1', 16) },
            "Contato.Celular.TamanhoMaximo", "O celular do contato tem no máximo 15 caracteres.", "Celular");

    [Theory]
    [Trait("CA", "CA-246")]
    [Trait("CA", "CA-463")]
    [InlineData("11111111111111111111")]
    [InlineData(" 11111111111111111111 ")]
    public void Telefone_com_20_caracteres_depois_da_normalizacao_e_aceito(string telefone) =>
        Assert.Equal(
            "11111111111111111111",
            Incluido(DadosContatoValidos.Criar() with { Telefone = telefone }).Telefone);

    [Fact]
    [Trait("CA", "CA-247")]
    public void Telefone_com_21_caracteres_e_recusado() =>
        AssertContatoRecusado(
            DadosContatoValidos.Criar() with { Telefone = new string('1', 21) },
            "Contato.Telefone.TamanhoMaximo", "O telefone do contato tem no máximo 20 caracteres.", "Telefone");

    // Contato responsável da transportadora (RN-19): independente dos contatos.

    [Fact]
    [Trait("CA", "CA-248")]
    public void Incluir_contato_com_o_nome_do_contato_responsavel_nao_altera_a_transportadora()
    {
        Pessoa pessoa = ComContatoResponsavel("Roberto Silva");

        Incluido(pessoa, Dados("Roberto Silva"));

        Assert.Equal("Roberto Silva", pessoa.Transportadora?.ContatoResponsavel);
    }

    [Fact]
    [Trait("CA", "CA-249")]
    public void Remover_contato_com_o_nome_do_contato_responsavel_nao_altera_a_transportadora()
    {
        Pessoa pessoa = ComContatoResponsavel("Roberto Silva");
        Contato contato = Incluido(pessoa, Dados("Roberto Silva"));

        Assert.True(pessoa.RemoverContato(contato.Id).IsSuccess);
        Assert.Equal("Roberto Silva", pessoa.Transportadora?.ContatoResponsavel);
    }

    // Ordem dos erros (forma, B4).

    [Fact]
    public void Erros_de_um_contato_vem_na_ordem_do_formulario()
    {
        Result<Contato> resultado = Incluir(new DadosContato
        {
            Departamento = Texto(51),
            Email = "carlos@",
            Celular = new string('1', 16),
            Telefone = new string('1', 21),
        });

        Assert.Equal(
            [
                new Error("Contato.Nome.Obrigatorio", "O nome do contato é obrigatório.", field: "Nome"),
                new Error("Contato.Departamento.TamanhoMaximo", "O departamento tem no máximo 50 caracteres.", field: "Departamento"),
                new Error("Contato.Email.FormatoInvalido", "O e-mail do contato não está num formato válido.", field: "Email"),
                new Error("Contato.Celular.TamanhoMaximo", "O celular do contato tem no máximo 15 caracteres.", field: "Celular"),
                new Error("Contato.Telefone.TamanhoMaximo", "O telefone do contato tem no máximo 20 caracteres.", field: "Telefone"),
            ],
            resultado.Errors);
    }

    // Pessoa com os contatos A e B.
    private static (Pessoa Pessoa, Contato A, Contato B) ComDoisContatos()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar());
        Contato a = Incluido(pessoa, Dados("A"));
        Contato b = Incluido(pessoa, Dados("B"));

        return (pessoa, a, b);
    }

    [Fact]
    public void Lista_de_contatos_nao_pode_ser_alterada_por_fora_da_pessoa()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar() with { Contatos = [DadosContatoValidos.Criar()] });

        Assert.Throws<NotSupportedException>(() => ((ICollection<Contato>)pessoa.Contatos).Clear());
        Assert.Single(pessoa.Contatos);
    }

    private static Pessoa ComContatoResponsavel(string contatoResponsavel) =>
        Cadastrar(DadosPessoaValidos.Criar() with
        {
            Transportadora = new DadosTransportadora { ContatoResponsavel = contatoResponsavel },
        });

    private static DadosContato Dados(string nome) => DadosContatoValidos.Criar() with { Nome = nome };

    private static Result<Contato> Incluir(DadosContato dados) =>
        Cadastrar(DadosPessoaValidos.Criar()).IncluirContato(dados);

    private static Contato Incluido(DadosContato dados) => Incluido(Cadastrar(DadosPessoaValidos.Criar()), dados);

    private static Contato Incluido(Pessoa pessoa, DadosContato dados)
    {
        Result<Contato> resultado = pessoa.IncluirContato(dados);

        Assert.True(resultado.IsSuccess);
        return resultado.Value;
    }

    private static void AssertContatoRecusado(DadosContato dados, string codigo, string mensagem, string? campo) =>
        AssertRecusado(Incluir(dados), codigo, mensagem, campo);

    private static string Texto(int tamanho) => new('a', tamanho);

    private static string EmailCom(int tamanho) => new string('a', tamanho - 12) + "@empresa.com";
}
