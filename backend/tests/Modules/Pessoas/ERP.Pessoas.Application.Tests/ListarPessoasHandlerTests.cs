using ERP.BuildingBlocks.Application;
using ERP.Pessoas.Application.Listagem;
using ERP.Pessoas.Application.Tests.Dubles;
using ERP.Pessoas.Domain;
using ERP.SharedKernel;

namespace ERP.Pessoas.Application.Tests;

/// <summary>Listagem (RF-04 a RF-09) com o dublê, sem banco: a conversão dos parâmetros (D1 e D3 da atividade 6.8) e a regra da página (D2; D13 e D14 da atividade 6.1).</summary>
/// <remarks>O dublê não filtra nem ordena (D7): situação, papel, busca e ordem são provados no LocalDB.</remarks>
public class ListarPessoasHandlerTests
{
    private static readonly Error _paginaInvalida = new(
        "Pessoa.Listagem.Pagina.Invalida", "A página deve ser 1 ou maior.", field: nameof(ListarPessoasQuery.Pagina));

    private static readonly Error _situacaoInvalida = new(
        "Pessoa.Listagem.Situacao.Invalida",
        "A situação deve ser Todas, Ativas, Bloqueadas ou Excluidas.",
        field: nameof(ListarPessoasQuery.Situacao));

    private static readonly Error _papelInvalido = new(
        "Pessoa.Listagem.Papel.Invalido",
        "O papel deve ser Cliente, Fornecedor, Vendedor, Transportadora ou Colaborador.",
        field: nameof(ListarPessoasQuery.Papel));

    private readonly ConsultasEmMemoria _consultas = new();

    private static CancellationToken Cancelamento => TestContext.Current.CancellationToken;

    // Padrões (RF-05 e RF-07): sem parâmetros, todas as situações sem as excluídas, todos os papéis e sem busca.

    [Fact]
    [Trait("CA", "CA-383")]
    [Trait("CA", "CA-406")]
    public async Task Sem_parametros_vale_Todas_todos_os_papeis_e_sem_busca()
    {
        Result<PagedResult<PessoaDaListagemDto>> resultado = await ListarAsync(new ListarPessoasQuery());

        Assert.True(resultado.IsSuccess);
        Assert.Equal(new FiltroDaListagem(SituacaoDaListagem.Todas, Papel: null, Termo: null), FiltroRecebido());
    }

    // Conversão dos filtros (D1): só os nomes das opções, sem diferença de maiúsculas (CA-E06-27).

    [Theory]
    [InlineData("Todas", SituacaoDaListagem.Todas)]
    [InlineData("ativas", SituacaoDaListagem.Ativas)]
    [InlineData("BLOQUEADAS", SituacaoDaListagem.Bloqueadas)]
    [InlineData("Excluidas", SituacaoDaListagem.Excluidas)]
    public async Task A_situacao_e_convertida_pelo_nome_sem_diferenca_de_maiusculas(string situacao, SituacaoDaListagem esperada)
    {
        await ListarAsync(new ListarPessoasQuery(Situacao: situacao));

        Assert.Equal(esperada, FiltroRecebido().Situacao);
    }

    [Theory]
    [InlineData("Cliente", PapelDaListagem.Cliente)]
    [InlineData("fornecedor", PapelDaListagem.Fornecedor)]
    [InlineData("VENDEDOR", PapelDaListagem.Vendedor)]
    [InlineData("Transportadora", PapelDaListagem.Transportadora)]
    [InlineData("colaborador", PapelDaListagem.Colaborador)]
    public async Task O_papel_e_convertido_pelo_nome_sem_diferenca_de_maiusculas(string papel, PapelDaListagem esperado)
    {
        await ListarAsync(new ListarPessoasQuery(Papel: papel));

        Assert.Equal(esperado, FiltroRecebido().Papel);
    }

    [Theory]
    [InlineData("1")]
    [InlineData("7")]
    [InlineData("Ativas,Bloqueadas")]
    [InlineData("Ativa")]
    [InlineData(" Ativas")]
    [InlineData("Todos")]
    public async Task A_situacao_fora_das_opcoes_e_recusada_sem_consultar(string situacao)
    {
        Result<PagedResult<PessoaDaListagemDto>> resultado = await ListarAsync(new ListarPessoasQuery(Situacao: situacao));

        Assert.Equal([_situacaoInvalida], resultado.Errors);
        Assert.Empty(_consultas.FiltrosRecebidos);
    }

    [Theory]
    [InlineData("1")]
    [InlineData("Gerente")]
    [InlineData("Todos")]
    [InlineData("Cliente,Fornecedor")]
    public async Task O_papel_fora_das_opcoes_e_recusado_sem_consultar(string papel)
    {
        Result<PagedResult<PessoaDaListagemDto>> resultado = await ListarAsync(new ListarPessoasQuery(Papel: papel));

        Assert.Equal([_papelInvalido], resultado.Errors);
        Assert.Empty(_consultas.FiltrosRecebidos);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task A_pagina_menor_que_1_e_recusada_sem_consultar(int pagina)
    {
        Result<PagedResult<PessoaDaListagemDto>> resultado = await ListarAsync(new ListarPessoasQuery(Pagina: pagina));

        Assert.Equal([_paginaInvalida], resultado.Errors);
        Assert.Empty(_consultas.FiltrosRecebidos);
    }

    // QUESTÃO-12: todos os motivos, um por campo, na ordem dos campos.
    [Fact]
    public async Task Os_tres_parametros_invalidos_sao_recusados_juntos_na_ordem_dos_campos()
    {
        Result<PagedResult<PessoaDaListagemDto>> resultado =
            await ListarAsync(new ListarPessoasQuery(Pagina: 0, Situacao: "Todos", Papel: "Gerente"));

        Assert.Equal([_paginaInvalida, _situacaoInvalida, _papelInvalido], resultado.Errors);
    }

    // Busca (D3): o termo passa pelo TermoDeBusca; vazio depois da normalização vale sem busca.

    [Fact]
    public async Task A_busca_vai_para_a_consulta_como_TermoDeBusca()
    {
        await ListarAsync(new ListarPessoasQuery(Busca: "  123.456  "));

        Assert.Equal(TermoDeBusca.Criar("123.456"), FiltroRecebido().Termo);
    }

    [Fact]
    public async Task A_busca_so_com_espacos_vai_como_sem_busca()
    {
        await ListarAsync(new ListarPessoasQuery(Busca: "   "));

        Assert.Null(FiltroRecebido().Termo);
    }

    [Fact]
    public async Task A_contagem_e_a_leitura_recebem_o_mesmo_filtro()
    {
        GuardarPessoas(3);

        await ListarAsync(new ListarPessoasQuery(Situacao: "Bloqueadas", Papel: "Cliente", Busca: "maria"));

        Assert.Equal(2, _consultas.FiltrosRecebidos.Count);
        Assert.Equal(_consultas.FiltrosRecebidos[0], _consultas.FiltrosRecebidos[1]);
    }

    // Página (RF-08): 10 por página, a última existente quando a pedida passa dela, e página 1 sem páginas quando não há resultado.

    [Fact]
    [Trait("CA", "CA-415")]
    public async Task A_primeira_de_tres_paginas_traz_10_itens_e_os_totais()
    {
        List<PessoaDaListagemDto> pessoas = GuardarPessoas(25);

        PagedResult<PessoaDaListagemDto> pagina = await PaginaAsync(1);

        Assert.Equal(pessoas.Take(10), pagina.Itens);
        Assert.Equal((1, 3, 25), (pagina.Pagina, pagina.TotalPaginas, pagina.TotalItens));
        Assert.Equal([(0, 10)], _consultas.FatiasPedidas);
    }

    [Fact]
    [Trait("CA", "CA-416")]
    public async Task As_tres_paginas_trazem_10_10_e_5_itens_cada_pessoa_uma_vez()
    {
        List<PessoaDaListagemDto> pessoas = GuardarPessoas(25);

        List<PagedResult<PessoaDaListagemDto>> paginas = [await PaginaAsync(1), await PaginaAsync(2), await PaginaAsync(3)];

        Assert.Equal([10, 10, 5], paginas.Select(p => p.Itens.Count));
        Assert.Equal(pessoas, paginas.SelectMany(p => p.Itens));
        Assert.Equal([(0, 10), (10, 10), (20, 10)], _consultas.FatiasPedidas);
    }

    [Fact]
    [Trait("CA", "CA-417")]
    public async Task Sete_pessoas_cabem_numa_pagina_so()
    {
        GuardarPessoas(7);

        PagedResult<PessoaDaListagemDto> pagina = await PaginaAsync(1);

        Assert.Equal((7, 1, 1, 7), (pagina.Itens.Count, pagina.Pagina, pagina.TotalPaginas, pagina.TotalItens));
    }

    [Fact]
    [Trait("CA", "CA-419")]
    public async Task A_pagina_que_deixou_de_existir_devolve_a_ultima()
    {
        GuardarPessoas(10); // Eram 11; a única pessoa da página 2 foi excluída.

        PagedResult<PessoaDaListagemDto> pagina = await PaginaAsync(2);

        Assert.Equal((10, 1, 1, 10), (pagina.Itens.Count, pagina.Pagina, pagina.TotalPaginas, pagina.TotalItens));
        Assert.Equal([(0, 10)], _consultas.FatiasPedidas);
    }

    [Theory]
    [InlineData(7)]
    [InlineData(int.MaxValue)]
    public async Task A_pagina_alem_da_ultima_devolve_a_ultima_com_o_numero_dela(int pedida)
    {
        GuardarPessoas(25);

        PagedResult<PessoaDaListagemDto> pagina = await PaginaAsync(pedida);

        Assert.Equal((5, 3, 3), (pagina.Itens.Count, pagina.Pagina, pagina.TotalPaginas));
        Assert.Equal([(20, 10)], _consultas.FatiasPedidas);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    public async Task Sem_resultados_vem_a_pagina_1_sem_paginas_e_sem_ler_a_fatia(int pedida)
    {
        PagedResult<PessoaDaListagemDto> pagina = await PaginaAsync(pedida);

        Assert.Empty(pagina.Itens);
        Assert.Equal((1, 0, 0), (pagina.Pagina, pagina.TotalPaginas, pagina.TotalItens));
        Assert.Empty(_consultas.FatiasPedidas);
    }

    // Pessoas na ordem em que a consulta real as entregaria; o dublê só corta a fatia (D7).
    private List<PessoaDaListagemDto> GuardarPessoas(int quantidade)
    {
        List<PessoaDaListagemDto> pessoas =
        [
            .. Enumerable.Range(1, quantidade).Select(numero => new PessoaDaListagemDto
            {
                Id = Guid.CreateVersion7(),
                Tipo = TipoPessoa.Fisica,
                Nome = $"Pessoa {numero:D2}",
                Email = $"pessoa{numero}@teste.com",
                Situacao = SituacaoPessoa.Ativa,
                Excluida = false,
            }),
        ];
        _consultas.PessoasDaListagem.AddRange(pessoas);
        return pessoas;
    }

    // O filtro que chegou à porta, igual na contagem e na leitura; falha se nenhum chegou.
    private FiltroDaListagem FiltroRecebido() => Assert.Single(_consultas.FiltrosRecebidos.Distinct());

    private async Task<PagedResult<PessoaDaListagemDto>> PaginaAsync(int pagina)
    {
        Result<PagedResult<PessoaDaListagemDto>> resultado = await ListarAsync(new ListarPessoasQuery(Pagina: pagina));
        Assert.True(resultado.IsSuccess);
        return resultado.Value;
    }

    private Task<Result<PagedResult<PessoaDaListagemDto>>> ListarAsync(ListarPessoasQuery query) =>
        new ListarPessoasHandler(_consultas).ExecutarAsync(query, Cancelamento);
}
