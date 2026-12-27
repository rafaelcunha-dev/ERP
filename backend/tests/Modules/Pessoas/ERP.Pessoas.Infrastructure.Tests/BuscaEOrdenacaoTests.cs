using System.Data.SqlTypes;
using ERP.Pessoas.Domain;
using ERP.Pessoas.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ERP.Pessoas.Infrastructure.Tests;

/// <summary>Busca e ordenação pelo nome sem diferenciar acentos nem maiúsculas, com desempate pelo Id (CA-E04-07, D3 da Etapa 04).</summary>
public class BuscaEOrdenacaoTests(BancoDeTeste banco)
{
    private static CancellationToken Cancelamento => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_busca_por_parte_do_nome_ignora_acentos_e_maiusculas()
    {
        Guid empresa = await GravarAsync("Conceição Lima", "conceicao souza", "Álvaro Prado");
        await using PessoasDbContext contexto = banco.CriarContexto(empresa);

        List<string> nomes = await contexto.Pessoas
            .Where(p => p.Nome.Contains("CONCEIC"))
            .OrderBy(p => p.Nome)
            .Select(p => p.Nome)
            .ToListAsync(Cancelamento);

        Assert.Equal(["Conceição Lima", "conceicao souza"], nomes);
    }

    [Fact]
    public async Task A_ordenacao_pelo_nome_ignora_acentos_e_maiusculas()
    {
        Guid empresa = await GravarAsync("conceicao souza", "Conceição Lima", "Álvaro Prado");
        await using PessoasDbContext contexto = banco.CriarContexto(empresa);

        List<string> nomes = await contexto.Pessoas
            .OrderBy(p => p.Nome)
            .ThenBy(p => p.Id)
            .Select(p => p.Nome)
            .ToListAsync(Cancelamento);

        Assert.Equal(["Álvaro Prado", "Conceição Lima", "conceicao souza"], nomes);
    }

    [Fact]
    public async Task Pessoas_com_o_mesmo_nome_saem_na_ordem_do_Id()
    {
        Guid empresa = await GravarAsync("Mesmo Nome", "Mesmo Nome", "Mesmo Nome", "Mesmo Nome", "Mesmo Nome");
        await using PessoasDbContext contexto = banco.CriarContexto(empresa);

        List<Guid> ids = await contexto.Pessoas
            .OrderBy(p => p.Nome)
            .ThenBy(p => p.Id)
            .Select(p => p.Id)
            .ToListAsync(Cancelamento);

        // A ordem esperada segue a regra do SQL Server para o uniqueidentifier (SqlGuid), e não a do .NET.
        List<Guid> esperados = [.. ids.OrderBy(id => new SqlGuid(id))];
        Assert.Equal(5, ids.Count);
        Assert.Equal(esperados, ids);
    }

    // Empresa nova por teste: a consulta só vê as pessoas gravadas aqui (filtro de empresa).
    private async Task<Guid> GravarAsync(params string[] nomes)
    {
        Guid empresa = BancoDeTeste.NovaEmpresa();
        await using PessoasDbContext contexto = banco.CriarContexto(empresa);
        contexto.Pessoas.AddRange(nomes.Select(PessoasDeTeste.ComNome));
        await contexto.SaveChangesAsync(Cancelamento);
        return empresa;
    }
}
