using System.Reflection;
using ERP.Pessoas.Application;
using ERP.Pessoas.Domain;
using ERP.Pessoas.Infrastructure.Persistence;
using ERP.Pessoas.Infrastructure.Persistence.Configurations;
using ERP.Pessoas.Infrastructure.Persistence.Consultas;

namespace ERP.Pessoas.Infrastructure.Tests;

/// <summary>Leitura da pessoa por id, projetada para o PessoaDto (passo 6b da D12; RF-10; D14 e D16 da atividade 6.1).</summary>
/// <remarks>Testes técnicos, sem Trait: os critérios do RF-10 são marcados nos testes da Application e da Api (D4, grupo F).</remarks>
public class PessoaConsultasObterPorIdTests(BancoDeTeste banco)
{
    private static CancellationToken Cancelamento => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_pessoa_vem_com_todos_os_dados_gravados_e_a_versao()
    {
        Guid empresa = BancoDeTeste.NovaEmpresa();
        Pessoa vendedora = PessoasDeTeste.ComNome("Vendedora Responsável");
        Pessoa pessoa = PessoasDeTeste.Cadastrar(PessoasDeTeste.DadosCompletos(vendedora.Id));
        string versao;
        await using (PessoasDbContext cadastro = banco.CriarContexto(empresa))
        {
            cadastro.Pessoas.AddRange(vendedora, pessoa);
            await cadastro.SaveChangesAsync(Cancelamento);
            versao = Convert.ToBase64String(
                cadastro.Entry(pessoa).Property<byte[]>(PessoaConfiguration.RowVersionProperty).CurrentValue);
        }

        PessoaDto lida = Assert.IsType<PessoaDto>(await ObterAsync(empresa, pessoa.Id));

        Assert.Equal(versao, lida.Versao);
        Assert.Equal(pessoa.Documento!.Numero, lida.Documento);
        AssertMesmosValores(pessoa, lida);
        AssertMesmosValores(pessoa.Cliente!, lida.Cliente!);
        AssertMesmosValores(pessoa.Fornecedor!, lida.Fornecedor!);
        AssertMesmosValores(pessoa.Vendedor!, lida.Vendedor!);
        AssertMesmosValores(pessoa.Transportadora!, lida.Transportadora!);
        AssertMesmosValores(pessoa.Colaborador!, lida.Colaborador!);
        Assert.Equal(new PapeisDto(), lida.PapeisRetirados);
        AssertMesmasPartes(pessoa.Enderecos, lida.Enderecos, endereco => endereco.Id);
        AssertMesmasPartes(pessoa.Contatos, lida.Contatos, contato => contato.Id);
    }

    [Fact]
    public async Task A_pessoa_excluida_vem_com_a_marca_e_a_situacao_guardada()
    {
        Pessoa pessoa = PessoasDeTeste.Cadastrar(
            new DadosCadastroPessoa
            {
                Tipo = TipoPessoa.Fisica,
                Nome = "Pessoa Excluída",
                Email = $"{Guid.CreateVersion7():N}@teste.com",
                Situacao = SituacaoPessoa.Bloqueada,
            });
        Guid empresa = await GravarEmEmpresaNovaAsync(pessoa);
        await AlterarAsync(empresa, pessoa.Id, p => Assert.True(p.Excluir(possuiClientesVinculados: false).IsSuccess));

        PessoaDto lida = Assert.IsType<PessoaDto>(await ObterAsync(empresa, pessoa.Id));

        Assert.True(lida.Excluida);
        Assert.Equal(SituacaoPessoa.Bloqueada, lida.Situacao);
    }

    [Fact]
    public async Task O_papel_retirado_vem_so_nos_papeis_retirados_com_os_dados_guardados()
    {
        Pessoa pessoa = PessoasDeTeste.Cadastrar(
            new DadosCadastroPessoa
            {
                Tipo = TipoPessoa.Fisica,
                Nome = "Pessoa com Papel Retirado",
                Email = $"{Guid.CreateVersion7():N}@teste.com",
                Cliente = new DadosCliente { LimiteCredito = 1500.00m },
                Fornecedor = new DadosFornecedor { PrazoEntregaDias = 5 },
            });
        Guid empresa = await GravarEmEmpresaNovaAsync(pessoa);
        await AlterarAsync(empresa, pessoa.Id, p => Assert.True(p.RetirarCliente().IsSuccess));

        PessoaDto lida = Assert.IsType<PessoaDto>(await ObterAsync(empresa, pessoa.Id));

        Assert.Null(lida.Cliente);
        Assert.Equal(1500.00m, lida.PapeisRetirados.Cliente?.LimiteCredito);
        Assert.Equal(5, lida.Fornecedor?.PrazoEntregaDias);
        Assert.Null(lida.PapeisRetirados.Fornecedor);
    }

    [Fact]
    public async Task O_endereco_principal_vem_primeiro()
    {
        Pessoa pessoa = PessoasDeTeste.Cadastrar(PessoasDeTeste.DadosCompletos(vendedorResponsavelId: Guid.Empty) with
        {
            Cliente = null,
        });
        Guid empresa = await GravarEmEmpresaNovaAsync(pessoa);

        PessoaDto lida = Assert.IsType<PessoaDto>(await ObterAsync(empresa, pessoa.Id));

        Assert.Equal([true, false], lida.Enderecos.Select(endereco => endereco.Principal));
    }

    [Fact]
    public async Task A_pessoa_excluida_de_outra_empresa_nao_e_encontrada()
    {
        Pessoa pessoa = PessoasDeTeste.ComNome("Pessoa de Outra Empresa");
        Guid empresa = await GravarEmEmpresaNovaAsync(pessoa);
        await AlterarAsync(empresa, pessoa.Id, p => Assert.True(p.Excluir(possuiClientesVinculados: false).IsSuccess));

        Assert.Null(await ObterAsync(BancoDeTeste.NovaEmpresa(), pessoa.Id));
    }

    [Fact]
    public async Task A_pessoa_inexistente_nao_e_encontrada()
    {
        Guid empresa = await GravarEmEmpresaNovaAsync(PessoasDeTeste.ComNome("Outra Pessoa"));

        Assert.Null(await ObterAsync(empresa, Guid.CreateVersion7()));
    }

    private async Task<PessoaDto?> ObterAsync(Guid empresa, Guid pessoaId)
    {
        await using PessoasDbContext contexto = banco.CriarContexto(empresa);
        return await new PessoaConsultas(contexto).ObterPorIdAsync(pessoaId, Cancelamento);
    }

    private async Task<Guid> GravarEmEmpresaNovaAsync(Pessoa pessoa)
    {
        Guid empresa = BancoDeTeste.NovaEmpresa();
        await using PessoasDbContext contexto = banco.CriarContexto(empresa);
        contexto.Pessoas.Add(pessoa);
        await contexto.SaveChangesAsync(Cancelamento);
        return empresa;
    }

    // Como na operação real: a pessoa é carregada com as partes, alterada pelo domínio e gravada.
    private async Task AlterarAsync(Guid empresa, Guid pessoaId, Action<Pessoa> operacao)
    {
        await using PessoasDbContext contexto = banco.CriarContexto(empresa);
        operacao(await PessoasDeTeste.CarregarAsync(contexto, pessoaId));
        await contexto.SaveChangesAsync(Cancelamento);
    }

    // As partes são comparadas pelo Id: a ordem das listas não é gravada (só o principal vem primeiro).
    private static void AssertMesmasPartes<TParte, TDto>(
        IReadOnlyList<TParte> gravadas, IReadOnlyList<TDto> lidas, Func<TDto, Guid> idDoDto)
        where TParte : ERP.SharedKernel.Entity
        where TDto : notnull
    {
        Assert.Equal(gravadas.Count, lidas.Count);
        foreach (TParte gravada in gravadas)
        {
            AssertMesmosValores(gravada, Assert.Single(lidas, lida => idDoDto(lida) == gravada.Id));
        }
    }

    // Toda propriedade do DTO com o mesmo nome e o mesmo tipo de uma propriedade da entidade: uma propriedade nova entra sozinha.
    // As que não existem na entidade (Versao, PapeisRetirados) ou mudam de tipo (Documento, papéis e listas) são conferidas à parte.
    private static void AssertMesmosValores(object entidade, object dto)
    {
        int comparadas = 0;
        foreach (PropertyInfo propriedadeDoDto in dto.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            PropertyInfo? propriedadeDaEntidade = entidade.GetType().GetProperty(propriedadeDoDto.Name);
            if (propriedadeDaEntidade is null || propriedadeDaEntidade.PropertyType != propriedadeDoDto.PropertyType)
            {
                continue;
            }

            object? gravado = propriedadeDaEntidade.GetValue(entidade);
            object? lido = propriedadeDoDto.GetValue(dto);
            Assert.True(Equals(gravado, lido), $"{dto.GetType().Name}.{propriedadeDoDto.Name}: gravado {gravado ?? "null"}, lido {lido ?? "null"}.");
            comparadas++;
        }

        Assert.True(comparadas > 0, $"{dto.GetType().Name}: nenhuma propriedade comparada.");
    }
}
