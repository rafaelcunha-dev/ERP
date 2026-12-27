using ERP.BuildingBlocks.Infrastructure;
using ERP.Pessoas.Domain;
using ERP.Pessoas.Infrastructure.Persistence;
using ERP.Pessoas.Infrastructure.Persistence.Configurations;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ERP.Pessoas.Infrastructure.Tests;

/// <summary>Exclusão definitiva no banco (CA-E04-10, RN-28, D4 da Etapa 04): cascata nas partes e referência do vendedor responsável sem cascata.</summary>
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

            // O domínio ainda não tem operação pública para desfazer o vínculo guardado de um cliente excluído
            // (RN-28; ponto da Etapa 06). Como o teste é do banco, a coluna é limpa diretamente.
            remocao.Entry(cliente.Cliente!).Property(c => c.VendedorResponsavelId).CurrentValue = null;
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
