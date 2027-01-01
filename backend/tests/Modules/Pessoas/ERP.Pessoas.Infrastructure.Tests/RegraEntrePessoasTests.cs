using ERP.Pessoas.Application;
using ERP.Pessoas.Application.Abstractions;
using ERP.Pessoas.Application.Alteracao;
using ERP.Pessoas.Application.Exclusao;
using ERP.Pessoas.Application.FotoDaPessoa;
using ERP.Pessoas.Application.Listagem;
using ERP.Pessoas.Application.Restauracao;
using ERP.Pessoas.Domain;
using ERP.Pessoas.Infrastructure.Persistence;
using ERP.Pessoas.Infrastructure.Persistence.Consultas;
using ERP.Pessoas.Infrastructure.Persistence.Repositories;
using ERP.SharedKernel;

namespace ERP.Pessoas.Infrastructure.Tests;

/// <summary>
/// Regra entre pessoas e situação da pessoa sob operações simultâneas (RNF-03, RN-16, RN-26 e RN-27; D23 e D24 da atividade 6.5;
/// D9 da atividade 6.6): a indicação de um vendedor novo e a restauração de um cliente protegem a pessoa vendedora, e elas, a
/// exclusão e a retirada do papel Vendedor disputam a mesma versão; duas exclusões disputam a versão da própria pessoa. A corrida
/// é feita à mão, com dois contextos intercalados, para ser determinística.
/// </summary>
public class RegraEntrePessoasTests(BancoDeTeste banco)
{
    private static CancellationToken Cancelamento => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("CA", "CA-451")]
    public async Task A_retirada_gravada_entre_a_protecao_e_a_gravacao_da_indicacao_recusa_a_indicacao()
    {
        (Guid empresa, Guid idDeA, Guid idDeB) = await GravarClienteEVendedorAsync();
        await using PessoasDbContext indicacao = banco.CriarContexto(empresa);
        await using PessoasDbContext retirada = banco.CriarContexto(empresa);
        PessoaRepository repositorioDaIndicacao = new(indicacao);
        Pessoa a = Assert.IsType<Pessoa>(await repositorioDaIndicacao.ObterPorIdAsync(idDeA, Cancelamento));
        await repositorioDaIndicacao.ProtegerVendedorAsync(idDeB, Cancelamento);
        Assert.True(await new PessoaConsultas(indicacao).VendedorAptoAsync(idDeB, Cancelamento));

        await RetirarVendedorAsync(retirada, idDeB);

        IndicarVendedor(a, idDeB);
        ConflitoDeEdicaoException conflito = await Assert.ThrowsAsync<ConflitoDeEdicaoException>(
            () => ((IUnitOfWork)indicacao).SaveChangesAsync(Cancelamento));

        Assert.Equal([idDeB], conflito.PessoaIds);
        Assert.Null((await LerAsync(empresa, idDeA)).Cliente!.VendedorResponsavelId);
        Assert.True((await LerAsync(empresa, idDeB)).Vendedor!.Retirado);
    }

    [Fact]
    [Trait("CA", "CA-451")]
    public async Task A_indicacao_gravada_antes_da_gravacao_da_retirada_recusa_a_retirada()
    {
        (Guid empresa, Guid idDeA, Guid idDeB) = await GravarClienteEVendedorAsync();
        await using PessoasDbContext indicacao = banco.CriarContexto(empresa);
        await using PessoasDbContext retirada = banco.CriarContexto(empresa);
        Pessoa b = Assert.IsType<Pessoa>(await new PessoaRepository(retirada).ObterPorIdAsync(idDeB, Cancelamento));
        Assert.False(await new PessoaConsultas(retirada).PossuiOutrosClientesVinculadosAsync(idDeB, Cancelamento));

        PessoaRepository repositorioDaIndicacao = new(indicacao);
        Pessoa a = Assert.IsType<Pessoa>(await repositorioDaIndicacao.ObterPorIdAsync(idDeA, Cancelamento));
        await repositorioDaIndicacao.ProtegerVendedorAsync(idDeB, Cancelamento);
        Assert.True(await new PessoaConsultas(indicacao).VendedorAptoAsync(idDeB, Cancelamento));
        IndicarVendedor(a, idDeB);
        await ((IUnitOfWork)indicacao).SaveChangesAsync(Cancelamento);

        Assert.True(b.RetirarVendedor(possuiOutrosClientesVinculados: false).IsSuccess);
        ConflitoDeEdicaoException conflito = await Assert.ThrowsAsync<ConflitoDeEdicaoException>(
            () => ((IUnitOfWork)retirada).SaveChangesAsync(Cancelamento));

        Assert.Equal([idDeB], conflito.PessoaIds);
        Assert.Equal(idDeB, (await LerAsync(empresa, idDeA)).Cliente!.VendedorResponsavelId);
        Assert.False((await LerAsync(empresa, idDeB)).Vendedor!.Retirado);
    }

    [Fact]
    [Trait("CA", "CA-451")]
    public async Task A_indicacao_que_perde_a_corrida_e_recusada_pela_aptidao_na_nova_tentativa()
    {
        (Guid empresa, Guid idDeA, Guid idDeB) = await GravarClienteEVendedorAsync();
        PessoaDto consultaDeA = await ConsultarAsync(empresa, idDeA);
        await using PessoasDbContext indicacao = banco.CriarContexto(empresa);
        await using PessoasDbContext retirada = banco.CriarContexto(empresa);
        ConsultasComOperacaoNoMeio consultas = new(
            new PessoaConsultas(indicacao), nameof(IPessoaConsultas.VendedorAptoAsync), () => RetirarVendedorAsync(retirada, idDeB));
        AlterarPessoaHandler handler = new(new PessoaRepository(indicacao), indicacao, consultas, TimeProvider.System);
        DadosAlteracaoPessoa dados = new()
        {
            Comuns = new DadosComunsPessoa { Tipo = consultaDeA.Tipo, Nome = consultaDeA.Nome, Email = consultaDeA.Email },
            Cliente = new DadosCliente { VendedorResponsavelId = idDeB },
        };

        Result<PessoaDto> resultado = await handler.ExecutarAsync(new AlterarPessoaCommand(idDeA, consultaDeA.Versao, dados), Cancelamento);

        Assert.Equal("Cliente.VendedorResponsavel.Inapto", Assert.Single(resultado.Errors).Code);
        Assert.Equal(1, consultas.OperacoesNoMeio);
        Assert.Null((await LerAsync(empresa, idDeA)).Cliente!.VendedorResponsavelId);
        Assert.True((await LerAsync(empresa, idDeB)).Vendedor!.Retirado);
    }

    // Exclusão e restauração (D9 da atividade 6.6): o handler real de quem perde a corrida, com a operação de quem ganha gravada
    // por outro contexto logo depois da primeira chamada de uma consulta; a nova tentativa relê o estado gravado.

    [Fact]
    [Trait("CA", "CA-448")]
    public async Task A_exclusao_que_perde_a_corrida_para_outra_exclusao_e_recusada_por_ja_excluida()
    {
        (Guid empresa, Guid idDeA, _) = await GravarClienteEVendedorAsync();
        await using PessoasDbContext exclusao = banco.CriarContexto(empresa);
        await using PessoasDbContext outraExclusao = banco.CriarContexto(empresa);
        ConsultasComOperacaoNoMeio consultas = new(
            new PessoaConsultas(exclusao), nameof(IPessoaConsultas.PossuiOutrosClientesVinculadosAsync),
            () => ExcluirAsync(outraExclusao, idDeA));

        Result resultado = await new ExcluirPessoaHandler(new PessoaRepository(exclusao), exclusao, consultas)
            .ExecutarAsync(new ExcluirPessoaCommand(idDeA), Cancelamento);

        Assert.Equal("Pessoa.Exclusao.JaExcluida", Assert.Single(resultado.Errors).Code);
        Assert.Equal(1, consultas.OperacoesNoMeio);
        Assert.True((await LerAsync(empresa, idDeA)).Excluida);
    }

    [Fact]
    [Trait("CA", "CA-450")]
    public async Task A_exclusao_do_vendedor_que_perde_a_corrida_para_a_indicacao_e_recusada_pelos_clientes_vinculados()
    {
        (Guid empresa, Guid idDeA, Guid idDeB) = await GravarClienteEVendedorAsync();
        await using PessoasDbContext exclusao = banco.CriarContexto(empresa);
        await using PessoasDbContext indicacao = banco.CriarContexto(empresa);
        ConsultasComOperacaoNoMeio consultas = new(
            new PessoaConsultas(exclusao), nameof(IPessoaConsultas.PossuiOutrosClientesVinculadosAsync),
            () => IndicarVendedorAsync(indicacao, idDeA, idDeB));

        Result resultado = await new ExcluirPessoaHandler(new PessoaRepository(exclusao), exclusao, consultas)
            .ExecutarAsync(new ExcluirPessoaCommand(idDeB), Cancelamento);

        Assert.Equal("Vendedor.ClientesVinculados", Assert.Single(resultado.Errors).Code);
        Assert.Equal(1, consultas.OperacoesNoMeio);
        Assert.Equal(idDeB, (await LerAsync(empresa, idDeA)).Cliente!.VendedorResponsavelId);
        Assert.False((await LerAsync(empresa, idDeB)).Excluida);
    }

    [Fact]
    [Trait("CA", "CA-450")]
    public async Task A_indicacao_que_perde_a_corrida_para_a_exclusao_do_vendedor_e_recusada_pela_aptidao()
    {
        (Guid empresa, Guid idDeA, Guid idDeB) = await GravarClienteEVendedorAsync();
        PessoaDto consultaDeA = await ConsultarAsync(empresa, idDeA);
        await using PessoasDbContext indicacao = banco.CriarContexto(empresa);
        await using PessoasDbContext exclusao = banco.CriarContexto(empresa);
        ConsultasComOperacaoNoMeio consultas = new(
            new PessoaConsultas(indicacao), nameof(IPessoaConsultas.VendedorAptoAsync), () => ExcluirAsync(exclusao, idDeB));
        AlterarPessoaHandler handler = new(new PessoaRepository(indicacao), indicacao, consultas, TimeProvider.System);
        DadosAlteracaoPessoa dados = new()
        {
            Comuns = new DadosComunsPessoa { Tipo = consultaDeA.Tipo, Nome = consultaDeA.Nome, Email = consultaDeA.Email },
            Cliente = new DadosCliente { VendedorResponsavelId = idDeB },
        };

        Result<PessoaDto> resultado = await handler.ExecutarAsync(new AlterarPessoaCommand(idDeA, consultaDeA.Versao, dados), Cancelamento);

        Assert.Equal("Cliente.VendedorResponsavel.Inapto", Assert.Single(resultado.Errors).Code);
        Assert.Equal(1, consultas.OperacoesNoMeio);
        Assert.Null((await LerAsync(empresa, idDeA)).Cliente!.VendedorResponsavelId);
        Assert.True((await LerAsync(empresa, idDeB)).Excluida);
    }

    [Fact]
    [Trait("CA", "CA-E06-19")]
    public async Task A_restauracao_que_perde_a_corrida_para_a_exclusao_do_vendedor_desfaz_o_vinculo_com_o_aviso()
    {
        (Guid empresa, Guid idDeA, Guid idDeB) = await GravarClienteExcluidoDoVendedorAsync();
        await using PessoasDbContext restauracao = banco.CriarContexto(empresa);
        await using PessoasDbContext exclusao = banco.CriarContexto(empresa);
        ConsultasComOperacaoNoMeio consultas = new(
            new PessoaConsultas(restauracao), nameof(IPessoaConsultas.VendedorExercePapelAsync), () => ExcluirAsync(exclusao, idDeB));

        Result<RestauracaoDto> resultado = await new RestaurarPessoaHandler(new PessoaRepository(restauracao), restauracao, consultas)
            .ExecutarAsync(new RestaurarPessoaCommand(idDeA), Cancelamento);

        Assert.Equal("Cliente.VendedorResponsavel.Desfeito", Assert.Single(resultado.Value.Avisos).Codigo);
        Assert.Equal(1, consultas.OperacoesNoMeio);
        Pessoa a = await LerAsync(empresa, idDeA);
        Assert.False(a.Excluida);
        Assert.Null(a.Cliente!.VendedorResponsavelId);
        Assert.True((await LerAsync(empresa, idDeB)).Excluida);
    }

    [Fact]
    [Trait("CA", "CA-E06-19")]
    public async Task A_exclusao_do_vendedor_que_perde_a_corrida_para_a_restauracao_e_recusada_pelos_clientes_vinculados()
    {
        (Guid empresa, Guid idDeA, Guid idDeB) = await GravarClienteExcluidoDoVendedorAsync();
        await using PessoasDbContext exclusao = banco.CriarContexto(empresa);
        await using PessoasDbContext restauracao = banco.CriarContexto(empresa);
        ConsultasComOperacaoNoMeio consultas = new(
            new PessoaConsultas(exclusao), nameof(IPessoaConsultas.PossuiOutrosClientesVinculadosAsync),
            () => RestaurarAsync(restauracao, idDeA));

        Result resultado = await new ExcluirPessoaHandler(new PessoaRepository(exclusao), exclusao, consultas)
            .ExecutarAsync(new ExcluirPessoaCommand(idDeB), Cancelamento);

        Assert.Equal("Vendedor.ClientesVinculados", Assert.Single(resultado.Errors).Code);
        Assert.Equal(1, consultas.OperacoesNoMeio);
        Pessoa a = await LerAsync(empresa, idDeA);
        Assert.False(a.Excluida);
        Assert.Equal(idDeB, a.Cliente!.VendedorResponsavelId);
        Assert.False((await LerAsync(empresa, idDeB)).Excluida);
    }

    [Fact]
    [Trait("CA", "CA-E06-19")]
    public async Task A_restauracao_que_perde_a_corrida_para_a_retirada_do_vendedor_desfaz_o_vinculo_com_o_aviso()
    {
        (Guid empresa, Guid idDeA, Guid idDeB) = await GravarClienteExcluidoDoVendedorAsync();
        await using PessoasDbContext restauracao = banco.CriarContexto(empresa);
        await using PessoasDbContext retirada = banco.CriarContexto(empresa);
        ConsultasComOperacaoNoMeio consultas = new(
            new PessoaConsultas(restauracao), nameof(IPessoaConsultas.VendedorExercePapelAsync),
            () => RetirarVendedorAsync(retirada, idDeB));

        Result<RestauracaoDto> resultado = await new RestaurarPessoaHandler(new PessoaRepository(restauracao), restauracao, consultas)
            .ExecutarAsync(new RestaurarPessoaCommand(idDeA), Cancelamento);

        Assert.Equal("Cliente.VendedorResponsavel.Desfeito", Assert.Single(resultado.Value.Avisos).Codigo);
        Assert.Equal(1, consultas.OperacoesNoMeio);
        Pessoa a = await LerAsync(empresa, idDeA);
        Assert.False(a.Excluida);
        Assert.Null(a.Cliente!.VendedorResponsavelId);
        Assert.True((await LerAsync(empresa, idDeB)).Vendedor!.Retirado);
    }

    [Fact]
    [Trait("CA", "CA-E06-19")]
    public async Task A_retirada_do_vendedor_que_perde_a_corrida_para_a_restauracao_e_recusada_pelo_conflito_de_edicao()
    {
        (Guid empresa, Guid idDeA, Guid idDeB) = await GravarClienteExcluidoDoVendedorAsync();
        PessoaDto consultaDeB = await ConsultarAsync(empresa, idDeB);
        await using PessoasDbContext retirada = banco.CriarContexto(empresa);
        await using PessoasDbContext restauracao = banco.CriarContexto(empresa);
        ConsultasComOperacaoNoMeio consultas = new(
            new PessoaConsultas(retirada), nameof(IPessoaConsultas.PossuiOutrosClientesVinculadosAsync),
            () => RestaurarAsync(restauracao, idDeA));
        AlterarPessoaHandler handler = new(new PessoaRepository(retirada), retirada, consultas, TimeProvider.System);
        DadosAlteracaoPessoa semVendedor = new()
        {
            Comuns = new DadosComunsPessoa { Tipo = consultaDeB.Tipo, Nome = consultaDeB.Nome, Email = consultaDeB.Email },
        };

        Result<PessoaDto> resultado = await handler.ExecutarAsync(
            new AlterarPessoaCommand(idDeB, consultaDeB.Versao, semVendedor), Cancelamento);

        Assert.Equal("Pessoa.ConflitoDeEdicao", Assert.Single(resultado.Errors).Code);
        Assert.Equal(1, consultas.OperacoesNoMeio);
        Pessoa a = await LerAsync(empresa, idDeA);
        Assert.False(a.Excluida);
        Assert.Equal(idDeB, a.Cliente!.VendedorResponsavelId);
        Assert.False((await LerAsync(empresa, idDeB)).Vendedor!.Retirado);
    }

    [Fact]
    public async Task A_protecao_muda_so_a_versao_do_vendedor()
    {
        (Guid empresa, _, Guid idDeB) = await GravarClienteEVendedorAsync();
        PessoaDto antes = await ConsultarAsync(empresa, idDeB);

        await using (PessoasDbContext contexto = banco.CriarContexto(empresa))
        {
            await new PessoaRepository(contexto).ProtegerVendedorAsync(idDeB, Cancelamento);
            await ((IUnitOfWork)contexto).SaveChangesAsync(Cancelamento);
        }

        PessoaDto depois = await ConsultarAsync(empresa, idDeB);
        Assert.NotEqual(antes.Versao, depois.Versao);
        Assert.Equal(antes with { Versao = depois.Versao, Enderecos = depois.Enderecos, Contatos = depois.Contatos }, depois);
    }

    [Fact]
    public async Task A_protecao_de_quem_nao_e_encontrado_nao_grava_nada()
    {
        (Guid outraEmpresa, _, Guid daOutraEmpresa) = await GravarClienteEVendedorAsync();
        PessoaDto antes = await ConsultarAsync(outraEmpresa, daOutraEmpresa);

        await using (PessoasDbContext contexto = banco.CriarContexto(BancoDeTeste.NovaEmpresa()))
        {
            PessoaRepository repositorio = new(contexto);
            await repositorio.ProtegerVendedorAsync(daOutraEmpresa, Cancelamento);
            await repositorio.ProtegerVendedorAsync(Guid.CreateVersion7(), Cancelamento);

            Assert.Empty(contexto.ChangeTracker.Entries());
            await ((IUnitOfWork)contexto).SaveChangesAsync(Cancelamento);
        }

        Assert.Equal(antes.Versao, (await ConsultarAsync(outraEmpresa, daOutraEmpresa)).Versao);
    }

    // O cliente A, sem vendedor responsável, e o vendedor B, ativo e sem clientes, na mesma empresa nova.
    private async Task<(Guid Empresa, Guid IdDeA, Guid IdDeB)> GravarClienteEVendedorAsync()
    {
        Pessoa a = Cliente(new DadosCliente());
        Pessoa b = Vendedor();
        return (await GravarAsync(a, b), a.Id, b.Id);
    }

    // O vendedor B, ativo, e o cliente A, excluído, com B como vendedor responsável, na mesma empresa nova (CA-E06-19).
    private async Task<(Guid Empresa, Guid IdDeA, Guid IdDeB)> GravarClienteExcluidoDoVendedorAsync()
    {
        Pessoa b = Vendedor();
        Pessoa a = Cliente(new DadosCliente { VendedorResponsavelId = b.Id, VendedorResponsavelApto = true });
        Assert.True(a.Excluir(possuiClientesVinculados: false).IsSuccess);
        return (await GravarAsync(b, a), a.Id, b.Id);
    }

    private static Pessoa Cliente(DadosCliente cliente) => PessoasDeTeste.Cadastrar(new DadosCadastroPessoa
    {
        Tipo = TipoPessoa.Fisica,
        Nome = "Ana Cliente",
        Email = $"{Guid.CreateVersion7():N}@teste.com",
        Cliente = cliente,
    });

    private static Pessoa Vendedor() => PessoasDeTeste.Cadastrar(new DadosCadastroPessoa
    {
        Tipo = TipoPessoa.Fisica,
        Nome = "Bruno Vendedor",
        Email = $"{Guid.CreateVersion7():N}@teste.com",
        Vendedor = new DadosVendedor { Codigo = "V01" },
    });

    private async Task<Guid> GravarAsync(params Pessoa[] pessoas)
    {
        Guid empresa = BancoDeTeste.NovaEmpresa();
        await using PessoasDbContext contexto = banco.CriarContexto(empresa);
        contexto.Pessoas.AddRange(pessoas);
        await contexto.SaveChangesAsync(Cancelamento);
        return empresa;
    }

    // A indicação inteira, na ordem do handler: carrega o cliente, protege a pessoa vendedora, consulta a aptidão, indica e grava.
    private static async Task IndicarVendedorAsync(PessoasDbContext contexto, Guid clienteId, Guid vendedorId)
    {
        PessoaRepository repositorio = new(contexto);
        Pessoa cliente = Assert.IsType<Pessoa>(await repositorio.ObterPorIdAsync(clienteId, Cancelamento));
        await repositorio.ProtegerVendedorAsync(vendedorId, Cancelamento);
        Assert.True(await new PessoaConsultas(contexto).VendedorAptoAsync(vendedorId, Cancelamento));
        IndicarVendedor(cliente, vendedorId);
        await ((IUnitOfWork)contexto).SaveChangesAsync(Cancelamento);
    }

    // A exclusão inteira, pelo handler real, aceita.
    private static async Task ExcluirAsync(PessoasDbContext contexto, Guid pessoaId)
    {
        Result resultado = await new ExcluirPessoaHandler(new PessoaRepository(contexto), contexto, new PessoaConsultas(contexto))
            .ExecutarAsync(new ExcluirPessoaCommand(pessoaId), Cancelamento);
        Assert.True(resultado.IsSuccess);
    }

    // A restauração inteira, pelo handler real, aceita com o vínculo mantido, sem aviso.
    private static async Task RestaurarAsync(PessoasDbContext contexto, Guid pessoaId)
    {
        Result<RestauracaoDto> resultado = await new RestaurarPessoaHandler(
            new PessoaRepository(contexto), contexto, new PessoaConsultas(contexto))
            .ExecutarAsync(new RestaurarPessoaCommand(pessoaId), Cancelamento);
        Assert.True(resultado.IsSuccess);
        Assert.Empty(resultado.Value.Avisos);
    }

    // A retirada inteira, na ordem do handler: carrega a pessoa, consulta os clientes vinculados, retira e grava.
    private static async Task RetirarVendedorAsync(PessoasDbContext contexto, Guid vendedorId)
    {
        Pessoa b = Assert.IsType<Pessoa>(await new PessoaRepository(contexto).ObterPorIdAsync(vendedorId, Cancelamento));
        bool vinculados = await new PessoaConsultas(contexto).PossuiOutrosClientesVinculadosAsync(vendedorId, Cancelamento);
        Assert.True(b.RetirarVendedor(vinculados).IsSuccess);
        await ((IUnitOfWork)contexto).SaveChangesAsync(Cancelamento);
    }

    // A aptidão já foi consultada pelo teste (D23: depois da proteção).
    private static void IndicarVendedor(Pessoa cliente, Guid vendedorId) =>
        Assert.True(cliente.AlterarCliente(
            new DadosCliente { VendedorResponsavelId = vendedorId, VendedorResponsavelApto = true }).IsSuccess);

    private async Task<Pessoa> LerAsync(Guid empresa, Guid pessoaId)
    {
        await using PessoasDbContext contexto = banco.CriarContexto(empresa);
        return await PessoasDeTeste.CarregarAsync(contexto, pessoaId);
    }

    private async Task<PessoaDto> ConsultarAsync(Guid empresa, Guid pessoaId)
    {
        await using PessoasDbContext contexto = banco.CriarContexto(empresa);
        return Assert.IsType<PessoaDto>(await new PessoaConsultas(contexto).ObterPorIdAsync(pessoaId, Cancelamento));
    }

    // As consultas reais, com outra operação gravada logo depois da primeira chamada da consulta escolhida: entre a leitura e a
    // gravação do handler, como numa corrida real; na nova tentativa, a consulta já vê o estado gravado.
    private sealed class ConsultasComOperacaoNoMeio(IPessoaConsultas consultas, string consultaDoMeio, Func<Task> operacao)
        : IPessoaConsultas
    {
        public int OperacoesNoMeio { get; private set; }

        public async Task<bool> VendedorAptoAsync(Guid pessoaId, CancellationToken cancellationToken) =>
            await DepoisDaConsultaAsync(nameof(VendedorAptoAsync), await consultas.VendedorAptoAsync(pessoaId, cancellationToken));

        public async Task<bool> PossuiOutrosClientesVinculadosAsync(Guid vendedorId, CancellationToken cancellationToken) =>
            await DepoisDaConsultaAsync(
                nameof(PossuiOutrosClientesVinculadosAsync),
                await consultas.PossuiOutrosClientesVinculadosAsync(vendedorId, cancellationToken));

        public async Task<bool> VendedorExercePapelAsync(Guid pessoaId, CancellationToken cancellationToken) =>
            await DepoisDaConsultaAsync(
                nameof(VendedorExercePapelAsync), await consultas.VendedorExercePapelAsync(pessoaId, cancellationToken));

        public Task<PessoaDto?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken) =>
            consultas.ObterPorIdAsync(id, cancellationToken);

        public Task<bool> EmailEmUsoAsync(string email, Guid? pessoaIgnoradaId, CancellationToken cancellationToken) =>
            consultas.EmailEmUsoAsync(email, pessoaIgnoradaId, cancellationToken);

        public Task<bool> DocumentoEmUsoAsync(string documento, Guid? pessoaIgnoradaId, CancellationToken cancellationToken) =>
            consultas.DocumentoEmUsoAsync(documento, pessoaIgnoradaId, cancellationToken);

        public Task<bool> CodigoVendedorEmUsoAsync(string codigo, Guid? pessoaIgnoradaId, CancellationToken cancellationToken) =>
            consultas.CodigoVendedorEmUsoAsync(codigo, pessoaIgnoradaId, cancellationToken);

        public Task<bool> PossuiClientesComVinculoGuardadoAsync(Guid vendedorId, CancellationToken cancellationToken) =>
            consultas.PossuiClientesComVinculoGuardadoAsync(vendedorId, cancellationToken);

        public Task<FotoDto?> ObterFotoAsync(Guid pessoaId, CancellationToken cancellationToken) =>
            consultas.ObterFotoAsync(pessoaId, cancellationToken);

        public Task<bool> PessoaExisteAsync(Guid id, CancellationToken cancellationToken) =>
            consultas.PessoaExisteAsync(id, cancellationToken);

        public Task<int> ContarAsync(FiltroDaListagem filtro, CancellationToken cancellationToken) =>
            consultas.ContarAsync(filtro, cancellationToken);

        public Task<IReadOnlyList<PessoaDaListagemDto>> ListarAsync(
            FiltroDaListagem filtro, int pular, int quantidade, CancellationToken cancellationToken) =>
            consultas.ListarAsync(filtro, pular, quantidade, cancellationToken);

        // A outra operação é gravada uma vez, logo depois da primeira chamada da consulta escolhida.
        private async Task<bool> DepoisDaConsultaAsync(string consulta, bool resposta)
        {
            if (consulta == consultaDoMeio && OperacoesNoMeio == 0)
            {
                OperacoesNoMeio++;
                await operacao();
            }

            return resposta;
        }
    }
}
