using ERP.Pessoas.Application.Listagem;
using ERP.Pessoas.Domain;
using ERP.Pessoas.Infrastructure.Persistence;
using ERP.Pessoas.Infrastructure.Persistence.Consultas;

namespace ERP.Pessoas.Infrastructure.Tests;

/// <summary>Contagem e leitura da listagem no LocalDB (passo 5 da D6 da atividade 6.8): situação, papel, busca, ordem e fatia (RF-04 a RF-09).</summary>
/// <remarks>A regra da página (última página, sem resultados) é do handler e é provada na Application (D2 da atividade 6.8).</remarks>
public class PessoaConsultasListagemTests(BancoDeTeste banco)
{
    private static CancellationToken Cancelamento => TestContext.Current.CancellationToken;

    // Listagem única (RF-04): qualquer tipo, com ou sem papéis, só da empresa atual.

    [Fact]
    [Trait("CA", "CA-374")]
    public async Task Pessoas_de_qualquer_tipo_com_ou_sem_papeis_aparecem_na_mesma_listagem()
    {
        Guid empresa = await GravarEmEmpresaNovaAsync(
            NovaPessoa("Ana Física"),
            NovaPessoa("Beta Comércio Ltda", cnpj: "12345678000190", cliente: true),
            NovaPessoa("Caio Fornecedor", fornecedor: true, vendedor: new DadosVendedor()));

        Assert.Equal(["Ana Física", "Beta Comércio Ltda", "Caio Fornecedor"], await NomesAsync(empresa, Filtro()));
    }

    [Theory]
    [Trait("CA", "CA-375")]
    [InlineData(SituacaoDaListagem.Todas)]
    [InlineData(SituacaoDaListagem.Ativas)]
    [InlineData(SituacaoDaListagem.Bloqueadas)]
    [InlineData(SituacaoDaListagem.Excluidas)]
    public async Task So_aparecem_as_pessoas_da_empresa_atual_em_qualquer_situacao(SituacaoDaListagem situacao)
    {
        Guid empresaA = await GravarUmaDeCadaSituacaoAsync("Da A");
        await GravarUmaDeCadaSituacaoAsync("Da B");

        List<string> nomes = await NomesAsync(empresaA, Filtro(situacao));

        Assert.NotEmpty(nomes);
        Assert.All(nomes, nome => Assert.StartsWith("Da A", nome, StringComparison.Ordinal));
        Assert.Equal(nomes.Count, await ContarAsync(empresaA, Filtro(situacao)));
    }

    // Situação (RF-05): a excluída só aparece em Excluidas, qualquer que seja a situação guardada (RN-25).

    [Fact]
    [Trait("CA", "CA-384")]
    public async Task Todas_traz_as_ativas_e_as_bloqueadas_sem_as_excluidas()
    {
        Guid empresa = await GravarUmaDeCadaSituacaoAsync("Pessoa");

        Assert.Equal(["Pessoa Ativa", "Pessoa Bloqueada"], await NomesAsync(empresa, Filtro(SituacaoDaListagem.Todas)));
    }

    [Fact]
    [Trait("CA", "CA-385")]
    public async Task Ativas_traz_so_a_ativa()
    {
        Guid empresa = await GravarUmaDeCadaSituacaoAsync("Pessoa");

        Assert.Equal(["Pessoa Ativa"], await NomesAsync(empresa, Filtro(SituacaoDaListagem.Ativas)));
    }

    [Fact]
    [Trait("CA", "CA-386")]
    public async Task Bloqueadas_traz_so_a_bloqueada()
    {
        Guid empresa = await GravarUmaDeCadaSituacaoAsync("Pessoa");

        Assert.Equal(["Pessoa Bloqueada"], await NomesAsync(empresa, Filtro(SituacaoDaListagem.Bloqueadas)));
    }

    [Fact]
    [Trait("CA", "CA-387")]
    public async Task Excluidas_traz_as_duas_excluidas_com_a_marca()
    {
        Guid empresa = await GravarUmaDeCadaSituacaoAsync("Pessoa");

        IReadOnlyList<PessoaDaListagemDto> itens = await ListarAsync(empresa, Filtro(SituacaoDaListagem.Excluidas));

        Assert.Equal(["Pessoa Excluída Ativa", "Pessoa Excluída Bloqueada"], itens.Select(i => i.Nome));
        Assert.All(itens, item => Assert.True(item.Excluida));
    }

    [Theory]
    [InlineData(SituacaoDaListagem.Todas, 2)]
    [InlineData(SituacaoDaListagem.Ativas, 1)]
    [InlineData(SituacaoDaListagem.Bloqueadas, 1)]
    [InlineData(SituacaoDaListagem.Excluidas, 2)]
    public async Task A_contagem_usa_o_mesmo_filtro_da_leitura(SituacaoDaListagem situacao, int total)
    {
        Guid empresa = await GravarUmaDeCadaSituacaoAsync("Pessoa");

        Assert.Equal(total, await ContarAsync(empresa, Filtro(situacao)));
    }

    // Busca (RF-06): nome e apelido sem diferença de maiúsculas e acentos; documento sem a máscara; o termo inteiro.

    [Fact]
    [Trait("CA", "CA-391")]
    public async Task A_busca_encontra_parte_do_nome_sem_diferenca_de_maiusculas()
    {
        Guid empresa = await GravarEmEmpresaNovaAsync(NovaPessoa("Maria Silva"), NovaPessoa("João Souza"));

        Assert.Equal(["Maria Silva"], await NomesAsync(empresa, Filtro(busca: "silva")));
    }

    [Fact]
    [Trait("CA", "CA-392")]
    public async Task A_busca_sem_acentos_encontra_o_nome_com_acentos_e_cedilha()
    {
        Guid empresa = await GravarEmEmpresaNovaAsync(NovaPessoa("José Conceição"));

        Assert.Equal(["José Conceição"], await NomesAsync(empresa, Filtro(busca: "jose conceicao")));
    }

    [Fact]
    [Trait("CA", "CA-393")]
    public async Task A_busca_com_acento_encontra_o_nome_sem_acentos()
    {
        Guid empresa = await GravarEmEmpresaNovaAsync(NovaPessoa("Jose Conceicao"));

        Assert.Equal(["Jose Conceicao"], await NomesAsync(empresa, Filtro(busca: "José")));
    }

    [Fact]
    [Trait("CA", "CA-394")]
    public async Task A_busca_encontra_pelo_nome_fantasia()
    {
        Guid empresa = await GravarEmEmpresaNovaAsync(
            NovaPessoa("Mercado Silva Ltda", nomeFantasia: "Mercadinho do Zé", cnpj: "12345678000190"));

        Assert.Equal(["Mercado Silva Ltda"], await NomesAsync(empresa, Filtro(busca: "mercadinho")));
    }

    [Fact]
    [Trait("CA", "CA-395")]
    public async Task O_termo_e_procurado_inteiro_e_nao_palavra_por_palavra()
    {
        Guid empresa = await GravarEmEmpresaNovaAsync(NovaPessoa("Maria da Silva"));

        Assert.Empty(await NomesAsync(empresa, Filtro(busca: "Maria Silva")));
    }

    [Fact]
    public async Task O_termo_nao_junta_o_fim_do_nome_com_o_inicio_do_apelido()
    {
        Guid empresa = await GravarEmEmpresaNovaAsync(
            NovaPessoa("Mercado Silva Ltda", nomeFantasia: "Mercadinho do Zé", cnpj: "12345678000190"));

        Assert.Empty(await NomesAsync(empresa, Filtro(busca: "ltda mercadinho")));
    }

    [Fact]
    [Trait("CA", "CA-396")]
    public async Task Os_espacos_do_termo_sao_normalizados()
    {
        Guid empresa = await GravarEmEmpresaNovaAsync(NovaPessoa("Maria Silva"));

        Assert.Equal(["Maria Silva"], await NomesAsync(empresa, Filtro(busca: "  maria   silva ")));
    }

    [Fact]
    [Trait("CA", "CA-397")]
    public async Task O_termo_so_com_espacos_vale_sem_busca()
    {
        Guid empresa = await GravarEmEmpresaNovaAsync(NovaPessoa("Maria Silva"), NovaPessoa("João Souza"));

        Assert.Equal(["João Souza", "Maria Silva"], await NomesAsync(empresa, Filtro(busca: "   ")));
    }

    [Fact]
    [Trait("CA", "CA-398")]
    public async Task O_documento_com_mascara_encontra_o_guardado_sem_ela()
    {
        Guid empresa = await GravarEmEmpresaNovaAsync(
            NovaPessoa("Pessoa Física", cpf: "12345678909"),
            NovaPessoa("Pessoa Jurídica Ltda", cnpj: "12345678000190"));

        Assert.Equal(["Pessoa Física"], await NomesAsync(empresa, Filtro(busca: "123.456.789-09")));
        Assert.Equal(["Pessoa Jurídica Ltda"], await NomesAsync(empresa, Filtro(busca: "12.345.678/0001-90")));
    }

    [Fact]
    [Trait("CA", "CA-399")]
    public async Task A_busca_encontra_parte_do_documento()
    {
        Guid empresa = await GravarEmEmpresaNovaAsync(NovaPessoa("Pessoa Física", cpf: "12345678909"));

        Assert.Equal(["Pessoa Física"], await NomesAsync(empresa, Filtro(busca: "456789")));
    }

    [Fact]
    [Trait("CA", "CA-400")]
    public async Task O_termo_so_de_mascara_nao_compara_o_documento()
    {
        Guid empresa = await GravarEmEmpresaNovaAsync(
            NovaPessoa("Pessoa Física", cpf: "12345678909"),
            NovaPessoa("Pessoa Jurídica Ltda", cnpj: "12345678000190"));

        Assert.Empty(await NomesAsync(empresa, Filtro(busca: ".-")));
    }

    [Fact]
    [Trait("CA", "CA-401")]
    public async Task A_busca_em_Todas_nao_traz_a_excluida()
    {
        Guid empresa = await GravarMariaAtivaEMariaExcluidaAsync();

        Assert.Equal(["Maria Silva"], await NomesAsync(empresa, Filtro(SituacaoDaListagem.Todas, busca: "maria")));
    }

    [Fact]
    [Trait("CA", "CA-402")]
    public async Task A_busca_em_Excluidas_traz_so_a_excluida()
    {
        Guid empresa = await GravarMariaAtivaEMariaExcluidaAsync();

        Assert.Equal(["Maria Souza"], await NomesAsync(empresa, Filtro(SituacaoDaListagem.Excluidas, busca: "maria")));
    }

    [Fact]
    [Trait("CA", "CA-403")]
    public async Task A_busca_nao_traz_pessoa_de_outra_empresa()
    {
        Pessoa daA = NovaPessoa("Maria Silva");
        Guid empresaA = await GravarEmEmpresaNovaAsync(daA);
        await GravarEmEmpresaNovaAsync(NovaPessoa("Maria Silva"));

        IReadOnlyList<PessoaDaListagemDto> itens = await ListarAsync(empresaA, Filtro(busca: "maria"));

        Assert.Equal([daA.Id], itens.Select(i => i.Id));
    }

    [Fact]
    public async Task Os_curingas_do_LIKE_no_termo_sao_procurados_como_texto()
    {
        Guid empresa = await GravarEmEmpresaNovaAsync(NovaPessoa("Desconto 50% Ltda"), NovaPessoa("Desconto 500 Ltda"));

        Assert.Equal(["Desconto 50% Ltda"], await NomesAsync(empresa, Filtro(busca: "50%")));
        Assert.Empty(await NomesAsync(empresa, Filtro(busca: "Desconto_5")));
    }

    // Papel (RF-07): só quem exerce o papel atualmente; "todos" inclui as pessoas sem papel.

    [Fact]
    [Trait("CA", "CA-407")]
    public async Task Todos_os_papeis_traz_tambem_a_pessoa_sem_papel()
    {
        Guid empresa = await GravarClientesEPessoaSemPapelAsync();

        Assert.Equal(["Pessoa A", "Pessoa B", "Pessoa C"], await NomesAsync(empresa, Filtro(papel: null)));
    }

    [Fact]
    [Trait("CA", "CA-408")]
    public async Task Cliente_traz_quem_exerce_o_papel_com_ou_sem_outros()
    {
        Guid empresa = await GravarClientesEPessoaSemPapelAsync();

        Assert.Equal(["Pessoa A", "Pessoa B"], await NomesAsync(empresa, Filtro(papel: PapelDaListagem.Cliente)));
    }

    [Fact]
    [Trait("CA", "CA-409")]
    public async Task Fornecedor_traz_so_quem_exerce_o_papel()
    {
        Guid empresa = await GravarClientesEPessoaSemPapelAsync();

        Assert.Equal(["Pessoa B"], await NomesAsync(empresa, Filtro(papel: PapelDaListagem.Fornecedor)));
    }

    [Fact]
    [Trait("CA", "CA-410")]
    public async Task O_papel_retirado_nao_conta()
    {
        Pessoa retirada = NovaPessoa("Pessoa D", cliente: true);
        Guid empresa = await GravarEmEmpresaNovaAsync(retirada);
        await AlterarAsync(empresa, retirada.Id, p => Assert.True(p.RetirarCliente().IsSuccess));

        Assert.Empty(await NomesAsync(empresa, Filtro(papel: PapelDaListagem.Cliente)));
    }

    [Fact]
    [Trait("CA", "CA-411")]
    public async Task O_vendedor_inativo_conta()
    {
        Guid empresa = await GravarEmEmpresaNovaAsync(NovaPessoa("Pessoa E", vendedor: new DadosVendedor { Ativo = false }));

        Assert.Equal(["Pessoa E"], await NomesAsync(empresa, Filtro(papel: PapelDaListagem.Vendedor)));
    }

    [Fact]
    [Trait("CA", "CA-412")]
    public async Task Papel_e_situacao_Bloqueadas_juntos()
    {
        Guid empresa = await GravarClientesEmCadaSituacaoAsync();

        Assert.Equal(
            ["Pessoa G"], await NomesAsync(empresa, Filtro(SituacaoDaListagem.Bloqueadas, PapelDaListagem.Cliente)));
    }

    [Fact]
    [Trait("CA", "CA-413")]
    public async Task Papel_e_situacao_Excluidas_juntos_valem_o_papel_de_quando_foi_excluida()
    {
        Guid empresa = await GravarClientesEmCadaSituacaoAsync();

        Assert.Equal(
            ["Pessoa H"], await NomesAsync(empresa, Filtro(SituacaoDaListagem.Excluidas, PapelDaListagem.Cliente)));
    }

    [Fact]
    [Trait("CA", "CA-414")]
    public async Task Busca_e_papel_juntos()
    {
        Guid empresa = await GravarEmEmpresaNovaAsync(
            NovaPessoa("Maria Silva", cliente: true), NovaPessoa("Maria Souza", fornecedor: true));

        Assert.Equal(["Maria Souza"], await NomesAsync(empresa, Filtro(papel: PapelDaListagem.Fornecedor, busca: "maria")));
    }

    [Theory]
    [InlineData(PapelDaListagem.Cliente, "Só Cliente")]
    [InlineData(PapelDaListagem.Fornecedor, "Só Fornecedor")]
    [InlineData(PapelDaListagem.Vendedor, "Só Vendedor")]
    [InlineData(PapelDaListagem.Transportadora, "Só Transportadora")]
    [InlineData(PapelDaListagem.Colaborador, "Só Colaborador")]
    public async Task Cada_opcao_de_papel_traz_so_o_seu_papel(PapelDaListagem papel, string nome)
    {
        Guid empresa = await GravarEmEmpresaNovaAsync(
            NovaPessoa("Só Cliente", cliente: true),
            NovaPessoa("Só Fornecedor", fornecedor: true),
            NovaPessoa("Só Vendedor", vendedor: new DadosVendedor()),
            NovaPessoa("Só Transportadora", transportadora: true),
            NovaPessoa("Só Colaborador", colaborador: true));

        Assert.Equal([nome], await NomesAsync(empresa, Filtro(papel: papel)));
    }

    // Ordem (RF-09) e fatia (RF-08).

    [Fact]
    [Trait("CA", "CA-421")]
    public async Task A_ordem_e_pelo_nome_sem_diferenca_de_maiusculas_e_acentos()
    {
        Guid empresa = await GravarEmEmpresaNovaAsync(
            NovaPessoa("Carlos Lima"), NovaPessoa("Álvaro Souza"), NovaPessoa("bruno Alves"));

        Assert.Equal(["Álvaro Souza", "bruno Alves", "Carlos Lima"], await NomesAsync(empresa, Filtro()));
    }

    [Fact]
    [Trait("CA", "CA-422")]
    public async Task O_nome_fantasia_nao_entra_na_ordem()
    {
        Guid empresa = await GravarEmEmpresaNovaAsync(
            NovaPessoa("Zeta Comércio Ltda", nomeFantasia: "Armazém Zeta", cnpj: "12345678000190"),
            NovaPessoa("Bruno Alves"));

        Assert.Equal(["Bruno Alves", "Zeta Comércio Ltda"], await NomesAsync(empresa, Filtro()));
    }

    [Fact]
    [Trait("CA", "CA-423")]
    public async Task Pessoas_com_o_mesmo_nome_ficam_sempre_na_mesma_fatia()
    {
        Guid empresa = await GravarEmEmpresaNovaAsync([.. Enumerable.Range(0, 12).Select(_ => NovaPessoa("Maria Silva"))]);

        List<Guid> pagina1 = await IdsAsync(empresa, pular: 0, quantidade: 10);
        List<Guid> pagina2 = await IdsAsync(empresa, pular: 10, quantidade: 10);
        List<Guid> pagina1DeNovo = await IdsAsync(empresa, pular: 0, quantidade: 10);

        Assert.Equal(10, pagina1.Count);
        Assert.Equal(2, pagina2.Count);
        Assert.Equal(pagina1, pagina1DeNovo);
        Assert.Empty(pagina1.Intersect(pagina2));
        Assert.Equal(12, await ContarAsync(empresa, Filtro()));
    }

    // Dados do item (D15 da atividade 6.1): brutos, como guardados.

    [Fact]
    public async Task O_item_traz_os_dados_guardados_sem_formatacao()
    {
        Pessoa pessoa = PessoasDeTeste.Cadastrar(new DadosCadastroPessoa
        {
            Tipo = TipoPessoa.Juridica,
            Nome = "Mercado Silva Ltda",
            NomeFantasia = "Mercadinho do Zé",
            Documento = "12.345.678/0001-90",
            Celular = "(98) 99999-1234",
            Telefone = "(98) 3222-1234",
            Email = "contato@mercado.com",
            Situacao = SituacaoPessoa.Bloqueada,
        });
        Guid empresa = await GravarEmEmpresaNovaAsync(pessoa);
        await AlterarAsync(empresa, pessoa.Id, p => Assert.True(p.Excluir(possuiClientesVinculados: false).IsSuccess));

        PessoaDaListagemDto item = Assert.Single(await ListarAsync(empresa, Filtro(SituacaoDaListagem.Excluidas)));

        Assert.Equal(
            new PessoaDaListagemDto
            {
                Id = pessoa.Id,
                Tipo = TipoPessoa.Juridica,
                Nome = "Mercado Silva Ltda",
                NomeFantasia = "Mercadinho do Zé",
                Documento = "12345678000190",
                Celular = "98999991234",
                Telefone = "9832221234",
                Email = "contato@mercado.com",
                Situacao = SituacaoPessoa.Bloqueada,
                Excluida = true,
            },
            item);
    }

    private static FiltroDaListagem Filtro(
        SituacaoDaListagem situacao = SituacaoDaListagem.Todas, PapelDaListagem? papel = null, string? busca = null) =>
        new(situacao, papel, TermoDeBusca.Criar(busca));

    // Física, salvo com CNPJ; e-mail único, para não esbarrar no índice do e-mail; papéis só com os dados padrão.
    private static Pessoa NovaPessoa(
        string nome,
        string? nomeFantasia = null,
        string? cpf = null,
        string? cnpj = null,
        SituacaoPessoa situacao = SituacaoPessoa.Ativa,
        bool cliente = false,
        bool fornecedor = false,
        DadosVendedor? vendedor = null,
        bool transportadora = false,
        bool colaborador = false) =>
        PessoasDeTeste.Cadastrar(new DadosCadastroPessoa
        {
            Tipo = cnpj is null ? TipoPessoa.Fisica : TipoPessoa.Juridica,
            Nome = nome,
            NomeFantasia = nomeFantasia,
            Email = $"{Guid.CreateVersion7():N}@teste.com",
            Documento = cnpj ?? cpf,
            Situacao = situacao,
            Cliente = cliente ? new DadosCliente() : null,
            Fornecedor = fornecedor ? new DadosFornecedor() : null,
            Vendedor = vendedor,
            Transportadora = transportadora ? new DadosTransportadora() : null,
            Colaborador = colaborador ? new DadosColaborador() : null,
        });

    // As pessoas A a D do CA-384, com o prefixo no nome: ativa, bloqueada, excluída quando ativa e excluída quando bloqueada.
    private async Task<Guid> GravarUmaDeCadaSituacaoAsync(string prefixo)
    {
        Pessoa excluidaAtiva = NovaPessoa($"{prefixo} Excluída Ativa");
        Pessoa excluidaBloqueada = NovaPessoa($"{prefixo} Excluída Bloqueada", situacao: SituacaoPessoa.Bloqueada);
        Guid empresa = await GravarEmEmpresaNovaAsync(
            NovaPessoa($"{prefixo} Ativa"),
            NovaPessoa($"{prefixo} Bloqueada", situacao: SituacaoPessoa.Bloqueada),
            excluidaAtiva,
            excluidaBloqueada);
        await ExcluirAsync(empresa, excluidaAtiva.Id);
        await ExcluirAsync(empresa, excluidaBloqueada.Id);
        return empresa;
    }

    // As pessoas A e B do CA-401: "Maria Silva", ativa, e "Maria Souza", excluída.
    private async Task<Guid> GravarMariaAtivaEMariaExcluidaAsync()
    {
        Pessoa excluida = NovaPessoa("Maria Souza");
        Guid empresa = await GravarEmEmpresaNovaAsync(NovaPessoa("Maria Silva"), excluida);
        await ExcluirAsync(empresa, excluida.Id);
        return empresa;
    }

    // As pessoas A, B e C do CA-407: só Cliente, Cliente e Fornecedor, e sem papéis.
    private Task<Guid> GravarClientesEPessoaSemPapelAsync() =>
        GravarEmEmpresaNovaAsync(
            NovaPessoa("Pessoa A", cliente: true),
            NovaPessoa("Pessoa B", cliente: true, fornecedor: true),
            NovaPessoa("Pessoa C"));

    // As pessoas F, G e H do CA-412, todas clientes: ativa, bloqueada e excluída.
    private async Task<Guid> GravarClientesEmCadaSituacaoAsync()
    {
        Pessoa excluida = NovaPessoa("Pessoa H", cliente: true);
        Guid empresa = await GravarEmEmpresaNovaAsync(
            NovaPessoa("Pessoa F", cliente: true),
            NovaPessoa("Pessoa G", situacao: SituacaoPessoa.Bloqueada, cliente: true),
            excluida);
        await ExcluirAsync(empresa, excluida.Id);
        return empresa;
    }

    private async Task<IReadOnlyList<PessoaDaListagemDto>> ListarAsync(
        Guid empresa, FiltroDaListagem filtro, int pular = 0, int quantidade = 100)
    {
        await using PessoasDbContext contexto = banco.CriarContexto(empresa);
        return await new PessoaConsultas(contexto).ListarAsync(filtro, pular, quantidade, Cancelamento);
    }

    private async Task<List<string>> NomesAsync(Guid empresa, FiltroDaListagem filtro) =>
        [.. (await ListarAsync(empresa, filtro)).Select(item => item.Nome)];

    private async Task<List<Guid>> IdsAsync(Guid empresa, int pular, int quantidade) =>
        [.. (await ListarAsync(empresa, Filtro(), pular, quantidade)).Select(item => item.Id)];

    private async Task<int> ContarAsync(Guid empresa, FiltroDaListagem filtro)
    {
        await using PessoasDbContext contexto = banco.CriarContexto(empresa);
        return await new PessoaConsultas(contexto).ContarAsync(filtro, Cancelamento);
    }

    private async Task<Guid> GravarEmEmpresaNovaAsync(params Pessoa[] pessoas)
    {
        Guid empresa = BancoDeTeste.NovaEmpresa();
        await using PessoasDbContext contexto = banco.CriarContexto(empresa);
        contexto.Pessoas.AddRange(pessoas);
        await contexto.SaveChangesAsync(Cancelamento);
        return empresa;
    }

    private Task ExcluirAsync(Guid empresa, Guid pessoaId) =>
        AlterarAsync(empresa, pessoaId, p => Assert.True(p.Excluir(possuiClientesVinculados: false).IsSuccess));

    // Como na operação real: a pessoa é carregada com as partes, alterada pelo domínio e gravada.
    private async Task AlterarAsync(Guid empresa, Guid pessoaId, Action<Pessoa> operacao)
    {
        await using PessoasDbContext contexto = banco.CriarContexto(empresa);
        operacao(await PessoasDeTeste.CarregarAsync(contexto, pessoaId));
        await contexto.SaveChangesAsync(Cancelamento);
    }
}
