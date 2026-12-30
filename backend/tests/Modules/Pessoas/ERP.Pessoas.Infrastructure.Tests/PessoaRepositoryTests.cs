using ERP.Pessoas.Application;
using ERP.Pessoas.Application.Abstractions;
using ERP.Pessoas.Domain;
using ERP.Pessoas.Infrastructure.Persistence;
using ERP.Pessoas.Infrastructure.Persistence.Consultas;
using ERP.Pessoas.Infrastructure.Persistence.Repositories;

namespace ERP.Pessoas.Infrastructure.Tests;

/// <summary>Leitura da pessoa para a alteração, conferência da versão e conflito de edição (passo 3 da D3; D6; RNF-03).</summary>
public class PessoaRepositoryTests(BancoDeTeste banco)
{
    private const string NomeNovo = "Maria Souza";

    private static CancellationToken Cancelamento => TestContext.Current.CancellationToken;

    // Leitura da pessoa inteira.

    [Fact]
    public async Task Obter_por_id_carrega_a_pessoa_inteira()
    {
        Guid empresa = BancoDeTeste.NovaEmpresa();
        Pessoa vendedora = PessoasDeTeste.ComNome("Vendedora Responsável");
        Pessoa pessoa = PessoasDeTeste.Cadastrar(PessoasDeTeste.DadosCompletos(vendedora.Id));
        await GravarAsync(empresa, vendedora, pessoa);

        await using PessoasDbContext contexto = banco.CriarContexto(empresa);
        Pessoa lida = Assert.IsType<Pessoa>(await new PessoaRepository(contexto).ObterPorIdAsync(pessoa.Id, Cancelamento));

        Assert.NotNull(lida.Cliente);
        Assert.NotNull(lida.Fornecedor);
        Assert.NotNull(lida.Vendedor);
        Assert.NotNull(lida.Transportadora);
        Assert.NotNull(lida.Colaborador);
        Assert.Equal(2, lida.Enderecos.Count);
        Assert.Equal(2, lida.Contatos.Count);
    }

    [Fact]
    public async Task Obter_por_id_carrega_a_pessoa_excluida_da_empresa()
    {
        (Guid empresa, Pessoa pessoa) = await GravarPessoaAsync();
        await using (PessoasDbContext exclusao = banco.CriarContexto(empresa))
        {
            Pessoa carregada = await PessoasDeTeste.CarregarAsync(exclusao, pessoa.Id);
            Assert.True(carregada.Excluir(possuiClientesVinculados: false).IsSuccess);
            await exclusao.SaveChangesAsync(Cancelamento);
        }

        await using PessoasDbContext contexto = banco.CriarContexto(empresa);
        Pessoa lida = Assert.IsType<Pessoa>(await new PessoaRepository(contexto).ObterPorIdAsync(pessoa.Id, Cancelamento));

        Assert.True(lida.Excluida);
    }

    [Fact]
    public async Task Obter_por_id_nao_encontra_a_pessoa_de_outra_empresa_nem_a_inexistente()
    {
        (_, Pessoa pessoa) = await GravarPessoaAsync();

        await using PessoasDbContext contexto = banco.CriarContexto(BancoDeTeste.NovaEmpresa());
        PessoaRepository repositorio = new(contexto);

        Assert.Null(await repositorio.ObterPorIdAsync(pessoa.Id, Cancelamento));
        Assert.Null(await repositorio.ObterPorIdAsync(Guid.CreateVersion7(), Cancelamento));
    }

    // Versão enviada pelo usuário (RNF-03).

    [Fact]
    public async Task A_versao_da_consulta_confere_com_a_lida()
    {
        (Guid empresa, Pessoa pessoa) = await GravarPessoaAsync();
        byte[] versao = await VersaoDaConsultaAsync(empresa, pessoa.Id);

        Assert.True(await ConfereAsync(empresa, pessoa.Id, versao));
    }

    [Fact]
    [Trait("CA", "CA-444")]
    public async Task A_versao_anterior_a_outra_gravacao_nao_confere()
    {
        (Guid empresa, Pessoa pessoa) = await GravarPessoaAsync();
        byte[] versaoDeY = await VersaoDaConsultaAsync(empresa, pessoa.Id);

        await AlterarAsync(empresa, pessoa.Id, p => AlterarComuns(p, NomeNovo, telefone: null));

        Assert.False(await ConfereAsync(empresa, pessoa.Id, versaoDeY));
    }

    [Fact]
    [Trait("CA", "CA-445")]
    public async Task A_versao_lida_de_novo_confere_e_a_alteracao_e_gravada()
    {
        (Guid empresa, Pessoa pessoa) = await GravarPessoaAsync();
        await AlterarAsync(empresa, pessoa.Id, p => AlterarComuns(p, NomeNovo, telefone: null));
        byte[] versaoNova = await VersaoDaConsultaAsync(empresa, pessoa.Id);

        await using (PessoasDbContext contexto = banco.CriarContexto(empresa))
        {
            PessoaRepository repositorio = new(contexto);
            Pessoa lida = Assert.IsType<Pessoa>(await repositorio.ObterPorIdAsync(pessoa.Id, Cancelamento));
            Assert.True(repositorio.VersaoConfere(lida, versaoNova));
            AlterarComuns(lida, NomeNovo, telefone: "(11) 3333-4444");
            await ((IUnitOfWork)contexto).SaveChangesAsync(Cancelamento);
        }

        Pessoa gravada = await LerAsync(empresa, pessoa.Id);
        Assert.Equal(NomeNovo, gravada.Nome);
        Assert.Equal("1133334444", gravada.Telefone);
    }

    [Fact]
    [Trait("CA", "CA-446")]
    public async Task A_inclusao_de_um_endereco_por_outro_usuario_muda_a_versao()
    {
        (Guid empresa, Pessoa pessoa) = await GravarPessoaAsync();
        byte[] versaoDeY = await VersaoDaConsultaAsync(empresa, pessoa.Id);

        await AlterarAsync(empresa, pessoa.Id, p => Assert.True(p.IncluirEndereco(Endereco()).IsSuccess));

        Assert.False(await ConfereAsync(empresa, pessoa.Id, versaoDeY));
        Assert.Single((await LerAsync(empresa, pessoa.Id)).Enderecos);
    }

    // Gravação entre a leitura e o SaveChanges: recusada pela rowversion.

    [Fact]
    public async Task A_gravacao_depois_de_outra_entre_a_leitura_e_o_save_e_recusada_como_conflito()
    {
        (Guid empresa, Pessoa pessoa) = await GravarPessoaAsync();
        await using PessoasDbContext primeiro = banco.CriarContexto(empresa);
        await using PessoasDbContext segundo = banco.CriarContexto(empresa);
        Pessoa noPrimeiro = Assert.IsType<Pessoa>(await new PessoaRepository(primeiro).ObterPorIdAsync(pessoa.Id, Cancelamento));
        Pessoa noSegundo = Assert.IsType<Pessoa>(await new PessoaRepository(segundo).ObterPorIdAsync(pessoa.Id, Cancelamento));

        AlterarComuns(noPrimeiro, NomeNovo, telefone: null);
        await ((IUnitOfWork)primeiro).SaveChangesAsync(Cancelamento);

        AlterarComuns(noSegundo, "Nome do Segundo", telefone: "(11) 3333-4444");
        await Assert.ThrowsAsync<ConflitoDeEdicaoException>(() => ((IUnitOfWork)segundo).SaveChangesAsync(Cancelamento));

        Assert.Empty(segundo.ChangeTracker.Entries());
        Pessoa gravada = await LerAsync(empresa, pessoa.Id);
        Assert.Equal(NomeNovo, gravada.Nome);
        Assert.Null(gravada.Telefone);
    }

    private async Task<(Guid Empresa, Pessoa Pessoa)> GravarPessoaAsync()
    {
        Guid empresa = BancoDeTeste.NovaEmpresa();
        Pessoa pessoa = PessoasDeTeste.ComNome("Maria Silva");
        await GravarAsync(empresa, pessoa);
        return (empresa, pessoa);
    }

    private async Task GravarAsync(Guid empresa, params Pessoa[] pessoas)
    {
        await using PessoasDbContext contexto = banco.CriarContexto(empresa);
        contexto.Pessoas.AddRange(pessoas);
        await contexto.SaveChangesAsync(Cancelamento);
    }

    // A versão como o usuário a recebe na consulta (D8 da atividade 6.1), já convertida do Base64.
    private async Task<byte[]> VersaoDaConsultaAsync(Guid empresa, Guid pessoaId)
    {
        await using PessoasDbContext contexto = banco.CriarContexto(empresa);
        PessoaDto lida = Assert.IsType<PessoaDto>(await new PessoaConsultas(contexto).ObterPorIdAsync(pessoaId, Cancelamento));
        return Convert.FromBase64String(lida.Versao);
    }

    private async Task<bool> ConfereAsync(Guid empresa, Guid pessoaId, byte[] versao)
    {
        await using PessoasDbContext contexto = banco.CriarContexto(empresa);
        PessoaRepository repositorio = new(contexto);
        Pessoa lida = Assert.IsType<Pessoa>(await repositorio.ObterPorIdAsync(pessoaId, Cancelamento));
        return repositorio.VersaoConfere(lida, versao);
    }

    // Outro usuário: a pessoa é carregada, alterada pelo domínio e gravada.
    private async Task AlterarAsync(Guid empresa, Guid pessoaId, Action<Pessoa> operacao)
    {
        await using PessoasDbContext contexto = banco.CriarContexto(empresa);
        operacao(await PessoasDeTeste.CarregarAsync(contexto, pessoaId));
        await contexto.SaveChangesAsync(Cancelamento);
    }

    private async Task<Pessoa> LerAsync(Guid empresa, Guid pessoaId)
    {
        await using PessoasDbContext contexto = banco.CriarContexto(empresa);
        return await PessoasDeTeste.CarregarAsync(contexto, pessoaId);
    }

    private static void AlterarComuns(Pessoa pessoa, string nome, string? telefone) =>
        Assert.True(pessoa.Alterar(
            new DadosComunsPessoa { Tipo = pessoa.Tipo, Nome = nome, Email = pessoa.Email, Telefone = telefone },
            PessoasDeTeste.Hoje, VerificacoesDoCadastro.SemValoresEmUso).IsSuccess);

    private static DadosEndereco Endereco() => new()
    {
        NomeLocal = "Matriz",
        Cep = "01001-000",
        Logradouro = "Praça da Sé",
        Numero = "100",
        Bairro = "Sé",
        Cidade = "São Paulo",
        Uf = "SP",
    };
}
