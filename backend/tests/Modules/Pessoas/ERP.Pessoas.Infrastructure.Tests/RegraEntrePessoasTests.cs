using ERP.Pessoas.Application;
using ERP.Pessoas.Application.Abstractions;
using ERP.Pessoas.Application.Alteracao;
using ERP.Pessoas.Domain;
using ERP.Pessoas.Infrastructure.Persistence;
using ERP.Pessoas.Infrastructure.Persistence.Consultas;
using ERP.Pessoas.Infrastructure.Persistence.Repositories;
using ERP.SharedKernel;

namespace ERP.Pessoas.Infrastructure.Tests;

/// <summary>
/// Regra entre pessoas sob operações simultâneas (RNF-03 e RN-16; D23 e D24 da atividade 6.5): a indicação de um vendedor novo
/// protege a pessoa vendedora, e a indicação e a retirada do papel Vendedor disputam a mesma versão. A corrida é feita à mão,
/// com dois contextos intercalados, para ser determinística.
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
        ConsultasComOperacaoNoMeio consultas = new(new PessoaConsultas(indicacao), () => RetirarVendedorAsync(retirada, idDeB));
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
        Guid empresa = BancoDeTeste.NovaEmpresa();
        Pessoa a = PessoasDeTeste.Cadastrar(new DadosCadastroPessoa
        {
            Tipo = TipoPessoa.Fisica,
            Nome = "Ana Cliente",
            Email = $"{Guid.CreateVersion7():N}@teste.com",
            Cliente = new DadosCliente(),
        });
        Pessoa b = PessoasDeTeste.Cadastrar(new DadosCadastroPessoa
        {
            Tipo = TipoPessoa.Fisica,
            Nome = "Bruno Vendedor",
            Email = $"{Guid.CreateVersion7():N}@teste.com",
            Vendedor = new DadosVendedor { Codigo = "V01" },
        });

        await using PessoasDbContext contexto = banco.CriarContexto(empresa);
        contexto.Pessoas.AddRange(a, b);
        await contexto.SaveChangesAsync(Cancelamento);
        return (empresa, a.Id, b.Id);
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

    // As consultas reais, com outra operação gravada logo depois da primeira consulta da aptidão: entre a proteção e a gravação do
    // handler, como numa corrida real; na nova tentativa, a consulta já vê o estado gravado.
    private sealed class ConsultasComOperacaoNoMeio(IPessoaConsultas consultas, Func<Task> operacao) : IPessoaConsultas
    {
        public int OperacoesNoMeio { get; private set; }

        public async Task<bool> VendedorAptoAsync(Guid pessoaId, CancellationToken cancellationToken)
        {
            bool apto = await consultas.VendedorAptoAsync(pessoaId, cancellationToken);
            if (OperacoesNoMeio == 0)
            {
                OperacoesNoMeio++;
                await operacao();
            }

            return apto;
        }

        public Task<PessoaDto?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken) =>
            consultas.ObterPorIdAsync(id, cancellationToken);

        public Task<bool> EmailEmUsoAsync(string email, Guid? pessoaIgnoradaId, CancellationToken cancellationToken) =>
            consultas.EmailEmUsoAsync(email, pessoaIgnoradaId, cancellationToken);

        public Task<bool> DocumentoEmUsoAsync(string documento, Guid? pessoaIgnoradaId, CancellationToken cancellationToken) =>
            consultas.DocumentoEmUsoAsync(documento, pessoaIgnoradaId, cancellationToken);

        public Task<bool> CodigoVendedorEmUsoAsync(string codigo, Guid? pessoaIgnoradaId, CancellationToken cancellationToken) =>
            consultas.CodigoVendedorEmUsoAsync(codigo, pessoaIgnoradaId, cancellationToken);

        public Task<bool> PossuiOutrosClientesVinculadosAsync(Guid vendedorId, CancellationToken cancellationToken) =>
            consultas.PossuiOutrosClientesVinculadosAsync(vendedorId, cancellationToken);

        public Task<bool> VendedorExercePapelAsync(Guid pessoaId, CancellationToken cancellationToken) =>
            consultas.VendedorExercePapelAsync(pessoaId, cancellationToken);

        public Task<bool> PossuiClientesComVinculoGuardadoAsync(Guid vendedorId, CancellationToken cancellationToken) =>
            consultas.PossuiClientesComVinculoGuardadoAsync(vendedorId, cancellationToken);
    }
}
