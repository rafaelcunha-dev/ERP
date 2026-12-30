using ERP.Pessoas.Application.Abstractions;
using ERP.Pessoas.Domain;
using ERP.Pessoas.Infrastructure.Persistence;
using ERP.Pessoas.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;

namespace ERP.Pessoas.Infrastructure.Tests;

/// <summary>Repositório e unidade de trabalho do Cadastro de Pessoas, com a violação de um índice único traduzida para a Application (CA-449; RNF-03; D22).</summary>
public class UnidadeDeTrabalhoTests(BancoDeTeste banco)
{
    private static CancellationToken Cancelamento => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_pessoa_adicionada_pelo_repositorio_e_gravada_pela_unidade_de_trabalho()
    {
        Guid empresa = BancoDeTeste.NovaEmpresa();
        Pessoa pessoa = PessoasDeTeste.ComNome("Pessoa Gravada");
        await using (PessoasDbContext contexto = banco.CriarContexto(empresa))
        {
            new PessoaRepository(contexto).Adicionar(pessoa);
            await ((IUnitOfWork)contexto).SaveChangesAsync(Cancelamento);
        }

        await using PessoasDbContext leitura = banco.CriarContexto(empresa);
        Assert.True(await leitura.Pessoas.AnyAsync(p => p.Id == pessoa.Id, Cancelamento));
    }

    [Theory]
    [Trait("CA", "CA-449")]
    [InlineData(ValorUnico.Documento)]
    [InlineData(ValorUnico.Email)]
    [InlineData(ValorUnico.CodigoVendedor)]
    public async Task O_valor_gravado_por_outra_operacao_depois_da_consulta_e_traduzido(ValorUnico valor)
    {
        (ValorUnicoEmUsoException erro, int pendentes) = await GravarDuasVezesAsync(() => ComOValor(valor));

        Assert.Equal(valor, erro.Valor);
        Assert.Equal(0, pendentes);
    }

    [Fact]
    public async Task O_nome_de_outro_indice_dentro_do_valor_duplicado_nao_muda_a_traducao()
    {
        // O código repetido cita o índice do e-mail; na mensagem do banco, ele vem depois do nome do índice violado.
        (ValorUnicoEmUsoException erro, _) = await GravarDuasVezesAsync(
            () => ComOValor(ValorUnico.CodigoVendedor, codigo: "'IX_Pessoas_TenantId_Email'"));

        Assert.Equal(ValorUnico.CodigoVendedor, erro.Valor);
    }

    [Fact]
    public async Task Outra_recusa_do_banco_nao_e_traduzida()
    {
        // O vendedor responsável não existe: quem recusa é a FK, e não um índice único.
        Pessoa cliente = PessoasDeTeste.Cadastrar(new DadosCadastroPessoa
        {
            Tipo = TipoPessoa.Fisica,
            Nome = "Cliente sem Vendedor",
            Email = $"{Guid.CreateVersion7():N}@teste.com",
            Cliente = new DadosCliente { VendedorResponsavelId = Guid.CreateVersion7(), VendedorResponsavelApto = true },
        });
        await using PessoasDbContext contexto = banco.CriarContexto(BancoDeTeste.NovaEmpresa());
        contexto.Pessoas.Add(cliente);

        await Assert.ThrowsAsync<DbUpdateException>(() => ((IUnitOfWork)contexto).SaveChangesAsync(Cancelamento));
    }

    // As duas operações consultaram a unicidade antes de qualquer gravação: só o índice único barra a segunda.
    private async Task<(ValorUnicoEmUsoException Erro, int Pendentes)> GravarDuasVezesAsync(Func<Pessoa> nova)
    {
        Guid empresa = BancoDeTeste.NovaEmpresa();
        await using (PessoasDbContext primeira = banco.CriarContexto(empresa))
        {
            primeira.Pessoas.Add(nova());
            await ((IUnitOfWork)primeira).SaveChangesAsync(Cancelamento);
        }

        await using PessoasDbContext segunda = banco.CriarContexto(empresa);
        segunda.Pessoas.Add(nova());
        ValorUnicoEmUsoException erro = await Assert.ThrowsAsync<ValorUnicoEmUsoException>(
            () => ((IUnitOfWork)segunda).SaveChangesAsync(Cancelamento));
        return (erro, segunda.ChangeTracker.Entries().Count());
    }

    // Só o valor do caso é repetido; os demais são únicos ou não informados.
    private static Pessoa ComOValor(ValorUnico valor, string codigo = "V01") => PessoasDeTeste.Cadastrar(new DadosCadastroPessoa
    {
        Tipo = TipoPessoa.Fisica,
        Nome = "Pessoa da Corrida",
        Email = valor == ValorUnico.Email ? "ana@empresa.com" : $"{Guid.CreateVersion7():N}@teste.com",
        Documento = valor == ValorUnico.Documento ? "12345678909" : null,
        Vendedor = valor == ValorUnico.CodigoVendedor ? new DadosVendedor { Codigo = codigo } : null,
    });
}
