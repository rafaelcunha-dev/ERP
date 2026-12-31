using ERP.BuildingBlocks.Infrastructure;
using ERP.Pessoas.Domain;
using ERP.Pessoas.Infrastructure.Persistence;
using ERP.Pessoas.Infrastructure.Persistence.Configurations;
using ERP.Pessoas.Infrastructure.Persistence.Repositories;
using ERP.SharedKernel;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ERP.Pessoas.Infrastructure.Tests;

/// <summary>Exclusão definitiva no banco (CA-E04-10, RN-28, D4 da Etapa 04): cascata nas partes e na foto e referência do vendedor responsável sem cascata; leitura dos vínculos guardados e remoção pelo repositório (D5 da atividade 6.6).</summary>
public class ExclusaoDefinitivaTests(BancoDeTeste banco)
{
    private const string FkVendedorResponsavel = "FK_Clientes_Pessoas_TenantId_VendedorResponsavelId";

    private static CancellationToken Cancelamento => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(false)]
    [InlineData(true)] // Cliente rastreado: o EF Core não limpa a referência por conta própria (ClientNoAction).
    public async Task Sem_limpar_a_referencia_do_cliente_o_banco_recusa_e_nada_e_removido(bool clienteRastreado)
    {
        (Guid empresa, Pessoa a, Pessoa b) = await GravarCenarioAsync();

        await using (PessoasDbContext remocao = banco.CriarContexto(empresa))
        {
            if (clienteRastreado)
            {
                await PessoasDeTeste.CarregarAsync(remocao, a.Id);
            }

            remocao.Pessoas.Remove(await CarregarParaRemoverAsync(remocao, b.Id));

            DbUpdateException erro = await Assert.ThrowsAsync<DbUpdateException>(() => remocao.SaveChangesAsync(Cancelamento));
            SqlException sql = Assert.IsType<SqlException>(erro.InnerException);
            Assert.Equal(547, sql.Number); // Conflito com uma restrição: a FK do cliente ainda aponta para B.
            Assert.Contains(FkVendedorResponsavel, sql.Message);
        }

        await using PessoasDbContext leitura = banco.CriarContexto(empresa);
        Pessoa bGravada = await PessoasDeTeste.CarregarAsync(leitura, b.Id);
        Assert.True(bGravada.Excluida);
        Assert.NotNull(bGravada.Vendedor);
        Assert.Single(bGravada.Enderecos);
        Assert.Single(bGravada.Contatos);
        Pessoa aGravada = await PessoasDeTeste.CarregarAsync(leitura, a.Id);
        Assert.Equal(b.Id, aGravada.Cliente!.VendedorResponsavelId);
    }

    [Fact]
    public async Task Com_a_referencia_limpa_na_mesma_gravacao_a_pessoa_e_as_partes_sao_removidas()
    {
        (Guid empresa, Pessoa a, Pessoa b) = await GravarCenarioAsync();

        await using (PessoasDbContext remocao = banco.CriarContexto(empresa))
        {
            Pessoa cliente = await PessoasDeTeste.CarregarAsync(remocao, a.Id);

            Assert.True(cliente.DesfazerVinculoGuardadoComVendedor(b.Id).IsSuccess);
            remocao.Pessoas.Remove(await CarregarParaRemoverAsync(remocao, b.Id));
            await remocao.SaveChangesAsync(Cancelamento);
        }

        await using PessoasDbContext leitura = banco.CriarContexto(empresa);
        Assert.False(await leitura.Pessoas
            .IgnoreQueryFilters([TenantDbContext.SoftDeleteFilter])
            .AnyAsync(p => p.Id == b.Id, Cancelamento));
        Assert.Equal(0, await ContarPartesAsync<Vendedor>(leitura, b.Id));
        Assert.Equal(0, await ContarPartesAsync<Endereco>(leitura, b.Id));
        Assert.Equal(0, await ContarPartesAsync<Contato>(leitura, b.Id));
        Pessoa aGravada = await PessoasDeTeste.CarregarAsync(leitura, a.Id);
        Assert.Null(aGravada.Cliente!.VendedorResponsavelId);
    }

    // Repositório (D5 da atividade 6.6): a leitura dos clientes com vínculo guardado e a remoção, como o handler as usará.

    [Fact]
    public async Task A_leitura_traz_inteiros_os_clientes_excluidos_ou_com_o_papel_retirado_e_so_eles()
    {
        Guid empresa = BancoDeTeste.NovaEmpresa();
        Pessoa vendedora = Vendedora();
        Assert.True(vendedora.IncluirCliente(new DadosCliente { VendedorResponsavelId = vendedora.Id }).IsSuccess);
        Pessoa excluido = ClienteDe(vendedora.Id);
        Pessoa retirado = ClienteDe(vendedora.Id);
        Pessoa emAtividade = ClienteDe(vendedora.Id);
        await GravarAsync(empresa, vendedora, excluido, retirado, emAtividade);
        await AlterarAsync(empresa, excluido.Id, p => p.Excluir(possuiClientesVinculados: false));
        await AlterarAsync(empresa, retirado.Id, p => p.RetirarCliente());

        await using PessoasDbContext contexto = banco.CriarContexto(empresa);
        IReadOnlyList<Pessoa> clientes =
            await new PessoaRepository(contexto).ObterClientesComVinculoGuardadoAsync(vendedora.Id, Cancelamento);

        Assert.Equal(new[] { excluido.Id, retirado.Id }.Order(), clientes.Select(c => c.Id).Order());
        Assert.All(clientes, c => Assert.Single(c.Enderecos));
        Assert.All(clientes, c => Assert.Single(c.Contatos));
    }

    [Fact]
    [Trait("CA", "CA-309")]
    public async Task A_remocao_pelo_repositorio_apaga_a_pessoa_o_papel_o_endereco_e_o_contato()
    {
        Guid empresa = BancoDeTeste.NovaEmpresa();
        Pessoa pessoa = ClienteDe(vendedorId: null);
        await GravarAsync(empresa, pessoa);
        await AlterarAsync(empresa, pessoa.Id, p => p.Excluir(possuiClientesVinculados: false));

        await RemoverPeloRepositorioAsync(empresa, pessoa.Id);

        await using PessoasDbContext leitura = banco.CriarContexto(empresa);
        Assert.False(await ExisteAsync(leitura, pessoa.Id));
        Assert.Equal(0, await ContarPartesAsync<Cliente>(leitura, pessoa.Id));
        Assert.Equal(0, await ContarPartesAsync<Endereco>(leitura, pessoa.Id));
        Assert.Equal(0, await ContarPartesAsync<Contato>(leitura, pessoa.Id));
    }

    [Theory]
    [Trait("CA", "CA-365")]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Os_vinculos_guardados_sao_desfeitos_na_mesma_gravacao_da_remocao(bool clienteExcluido) =>
        await AssertVinculoDesfeitoNaRemocaoAsync(clienteExcluido, vendedorRetirado: false);

    [Fact]
    [Trait("CA", "CA-372")]
    public async Task Os_vinculos_guardados_sao_desfeitos_tambem_com_o_papel_vendedor_ja_retirado() =>
        await AssertVinculoDesfeitoNaRemocaoAsync(clienteExcluido: true, vendedorRetirado: true);

    [Fact]
    public async Task A_propria_vendedora_e_removida_sem_a_recusa_da_chave_do_vendedor_responsavel()
    {
        Guid empresa = BancoDeTeste.NovaEmpresa();
        Pessoa vendedora = Vendedora();
        Assert.True(vendedora.IncluirCliente(new DadosCliente { VendedorResponsavelId = vendedora.Id }).IsSuccess);
        await GravarAsync(empresa, vendedora);
        await AlterarAsync(empresa, vendedora.Id, p => p.Excluir(possuiClientesVinculados: false));

        await RemoverPeloRepositorioAsync(empresa, vendedora.Id);

        await using PessoasDbContext leitura = banco.CriarContexto(empresa);
        Assert.False(await ExisteAsync(leitura, vendedora.Id));
        Assert.Equal(0, await ContarPartesAsync<Cliente>(leitura, vendedora.Id));
    }

    // Foto (CA-E06-24; D5 e D18 da atividade 6.7): a cascata do banco apaga a foto junto com a pessoa, ou nada é apagado.

    [Fact]
    [Trait("CA", "CA-E06-24")]
    public async Task A_remocao_pelo_repositorio_apaga_tambem_a_foto()
    {
        Guid empresa = BancoDeTeste.NovaEmpresa();
        Pessoa pessoa = ClienteDe(vendedorId: null);
        await GravarAsync(empresa, pessoa);
        await GravarFotoAsync(empresa, pessoa.Id);
        await AlterarAsync(empresa, pessoa.Id, p => p.Excluir(possuiClientesVinculados: false));

        await RemoverPeloRepositorioAsync(empresa, pessoa.Id);

        await using PessoasDbContext leitura = banco.CriarContexto(empresa);
        Assert.False(await ExisteAsync(leitura, pessoa.Id));
        Assert.False(await leitura.Set<FotoPessoa>().AnyAsync(f => f.Id == pessoa.Id, Cancelamento));
    }

    [Fact]
    [Trait("CA", "CA-E06-24")]
    public async Task Com_a_remocao_da_pessoa_recusada_pelo_banco_a_foto_continua()
    {
        (Guid empresa, _, Pessoa b) = await GravarCenarioAsync();
        await GravarFotoAsync(empresa, b.Id);

        await using (PessoasDbContext remocao = banco.CriarContexto(empresa))
        {
            remocao.Pessoas.Remove(await CarregarParaRemoverAsync(remocao, b.Id));
            await Assert.ThrowsAsync<DbUpdateException>(() => remocao.SaveChangesAsync(Cancelamento));
        }

        await using PessoasDbContext leitura = banco.CriarContexto(empresa);
        Assert.True(await ExisteAsync(leitura, b.Id));
        Assert.True(await leitura.Set<FotoPessoa>().AnyAsync(f => f.Id == b.Id, Cancelamento));
    }

    // A, cliente de B, excluída ou com o papel Cliente retirado; B excluída, com o papel Vendedor retirado antes, se pedido.
    private async Task AssertVinculoDesfeitoNaRemocaoAsync(bool clienteExcluido, bool vendedorRetirado)
    {
        Guid empresa = BancoDeTeste.NovaEmpresa();
        Pessoa b = Vendedora();
        Pessoa a = ClienteDe(b.Id);
        await GravarAsync(empresa, b, a);
        await AlterarAsync(
            empresa, a.Id, p => clienteExcluido ? p.Excluir(possuiClientesVinculados: false) : p.RetirarCliente());
        if (vendedorRetirado)
        {
            await AlterarAsync(empresa, b.Id, p => p.RetirarVendedor(possuiOutrosClientesVinculados: false));
        }

        await AlterarAsync(empresa, b.Id, p => p.Excluir(possuiClientesVinculados: false));

        await using (PessoasDbContext remocao = banco.CriarContexto(empresa))
        {
            PessoaRepository repositorio = new(remocao);
            foreach (Pessoa cliente in await repositorio.ObterClientesComVinculoGuardadoAsync(b.Id, Cancelamento))
            {
                Assert.True(cliente.DesfazerVinculoGuardadoComVendedor(b.Id).IsSuccess);
            }

            Pessoa vendedora = Assert.IsType<Pessoa>(await repositorio.ObterPorIdAsync(b.Id, Cancelamento));
            Assert.True(vendedora.VerificarExclusaoDefinitiva().IsSuccess);
            repositorio.Remover(vendedora);
            await remocao.SaveChangesAsync(Cancelamento);
        }

        await using PessoasDbContext leitura = banco.CriarContexto(empresa);
        Assert.False(await ExisteAsync(leitura, b.Id));
        Pessoa aGravada = await PessoasDeTeste.CarregarAsync(leitura, a.Id);
        Assert.NotNull(aGravada.Cliente);
        Assert.Null(aGravada.Cliente.VendedorResponsavelId);
    }

    // Como o handler fará: a pessoa lida inteira pelo repositório, verificada pelo domínio e removida.
    private async Task RemoverPeloRepositorioAsync(Guid empresa, Guid pessoaId)
    {
        await using PessoasDbContext remocao = banco.CriarContexto(empresa);
        PessoaRepository repositorio = new(remocao);
        Pessoa pessoa = Assert.IsType<Pessoa>(await repositorio.ObterPorIdAsync(pessoaId, Cancelamento));
        Assert.True(pessoa.VerificarExclusaoDefinitiva().IsSuccess);
        repositorio.Remover(pessoa);
        await remocao.SaveChangesAsync(Cancelamento);
    }

    private static Pessoa Vendedora() => PessoasDeTeste.Cadastrar(new DadosCadastroPessoa
    {
        Tipo = TipoPessoa.Fisica,
        Nome = "Vendedora",
        Email = $"{Guid.CreateVersion7():N}@teste.com",
        Vendedor = new DadosVendedor(),
    });

    // Cliente com um endereço e um contato; o vendedor responsável já apto, verificado pela Application, não aqui.
    private static Pessoa ClienteDe(Guid? vendedorId) => PessoasDeTeste.Cadastrar(new DadosCadastroPessoa
    {
        Tipo = TipoPessoa.Fisica,
        Nome = "Cliente",
        Email = $"{Guid.CreateVersion7():N}@teste.com",
        Cliente = new DadosCliente { VendedorResponsavelId = vendedorId, VendedorResponsavelApto = vendedorId is not null },
        Enderecos =
        [
            new DadosEndereco
            {
                NomeLocal = "Casa",
                Cep = "01001-000",
                Logradouro = "Praça da Sé",
                Numero = "1",
                Bairro = "Sé",
                Cidade = "São Paulo",
                Uf = "SP",
            },
        ],
        Contatos = [new DadosContato { Nome = "Contato" }],
    });

    private async Task GravarAsync(Guid empresa, params Pessoa[] pessoas)
    {
        await using PessoasDbContext contexto = banco.CriarContexto(empresa);
        contexto.Pessoas.AddRange(pessoas);
        await contexto.SaveChangesAsync(Cancelamento);
    }

    // Direto no contexto, sem o repositório da foto: o teste é só da cascata do banco; a pessoa já existe no banco.
    private async Task GravarFotoAsync(Guid empresa, Guid pessoaId)
    {
        await using PessoasDbContext contexto = banco.CriarContexto(empresa);
        contexto.Add(FotoPessoa.Criar(pessoaId, Foto.Criar([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]).Value));
        await contexto.SaveChangesAsync(Cancelamento);
    }

    // Como na operação real: a pessoa é carregada com as partes, alterada pelo domínio, que precisa aceitar, e gravada.
    private async Task AlterarAsync(Guid empresa, Guid pessoaId, Func<Pessoa, Result> operacao)
    {
        await using PessoasDbContext contexto = banco.CriarContexto(empresa);
        Assert.True(operacao(await PessoasDeTeste.CarregarAsync(contexto, pessoaId)).IsSuccess);
        await contexto.SaveChangesAsync(Cancelamento);
    }

    private static Task<bool> ExisteAsync(PessoasDbContext contexto, Guid pessoaId) =>
        contexto.Pessoas
            .IgnoreQueryFilters([TenantDbContext.SoftDeleteFilter])
            .AnyAsync(p => p.Id == pessoaId, Cancelamento);

    // B, vendedora com papel, endereço e contato; A, cliente de B. As duas são excluídas, como na operação real:
    // com A excluída, B não tem clientes vinculados e pode ser excluída (RN-26).
    private async Task<(Guid Empresa, Pessoa A, Pessoa B)> GravarCenarioAsync()
    {
        Guid empresa = BancoDeTeste.NovaEmpresa();
        Pessoa b = PessoasDeTeste.Cadastrar(new DadosCadastroPessoa
        {
            Tipo = TipoPessoa.Fisica,
            Nome = "Vendedora B",
            Email = $"{Guid.CreateVersion7():N}@teste.com",
            Vendedor = new DadosVendedor { Codigo = "V-B" },
            Enderecos =
            [
                new DadosEndereco
                {
                    NomeLocal = "Matriz",
                    Cep = "01001-000",
                    Logradouro = "Praça da Sé",
                    Numero = "100",
                    Bairro = "Sé",
                    Cidade = "São Paulo",
                    Uf = "SP",
                },
            ],
            Contatos = [new DadosContato { Nome = "Contato de B" }],
        });
        Pessoa a = PessoasDeTeste.Cadastrar(new DadosCadastroPessoa
        {
            Tipo = TipoPessoa.Fisica,
            Nome = "Cliente A",
            Email = $"{Guid.CreateVersion7():N}@teste.com",
            Cliente = new DadosCliente { VendedorResponsavelId = b.Id, VendedorResponsavelApto = true },
        });

        await using (PessoasDbContext cadastro = banco.CriarContexto(empresa))
        {
            cadastro.Pessoas.AddRange(b, a);
            await cadastro.SaveChangesAsync(Cancelamento);
        }

        await using (PessoasDbContext exclusao = banco.CriarContexto(empresa))
        {
            Assert.True((await PessoasDeTeste.CarregarAsync(exclusao, a.Id)).Excluir(possuiClientesVinculados: false).IsSuccess);
            Assert.True((await PessoasDeTeste.CarregarAsync(exclusao, b.Id)).Excluir(possuiClientesVinculados: false).IsSuccess);
            await exclusao.SaveChangesAsync(Cancelamento);
        }

        return (empresa, a, b);
    }

    // Só a pessoa, sem as partes: quem remove os papéis, os endereços e os contatos é a cascata do banco (D4).
    private static async Task<Pessoa> CarregarParaRemoverAsync(PessoasDbContext contexto, Guid pessoaId)
    {
        Pessoa pessoa = await contexto.Pessoas
            .IgnoreQueryFilters([TenantDbContext.SoftDeleteFilter])
            .SingleAsync(p => p.Id == pessoaId, Cancelamento);
        Assert.True(pessoa.VerificarExclusaoDefinitiva().IsSuccess);
        return pessoa;
    }

    private static Task<int> ContarPartesAsync<TParte>(PessoasDbContext contexto, Guid pessoaId)
        where TParte : class =>
        contexto.Set<TParte>().CountAsync(
            parte => EF.Property<Guid>(parte, PessoaConfiguration.PessoaIdProperty) == pessoaId,
            Cancelamento);
}
