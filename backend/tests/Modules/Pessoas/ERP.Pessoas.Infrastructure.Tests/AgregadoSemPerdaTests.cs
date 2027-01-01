using System.Reflection;
using ERP.Pessoas.Domain;
using ERP.Pessoas.Infrastructure.Persistence;
using ERP.SharedKernel;
using Microsoft.EntityFrameworkCore;

namespace ERP.Pessoas.Infrastructure.Tests;

/// <summary>Agregado Pessoa gravado e lido sem perda (CA-E04-06): dados comuns, papéis, endereços, contatos e marcas.</summary>
public class AgregadoSemPerdaTests(BancoDeTeste banco)
{
    private static CancellationToken Cancelamento => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_pessoa_com_todas_as_partes_e_lida_igual_a_gravada()
    {
        Guid empresa = BancoDeTeste.NovaEmpresa();
        Pessoa vendedora = PessoasDeTeste.Cadastrar(new DadosCadastroPessoa
        {
            Tipo = TipoPessoa.Fisica,
            Nome = "Vendedora Responsável",
            Email = "vendedora@empresa.com",
            Vendedor = new DadosVendedor { Codigo = "V-001" },
        });
        Pessoa original = PessoasDeTeste.Cadastrar(PessoasDeTeste.DadosCompletos(vendedora.Id));

        await using (PessoasDbContext cadastro = banco.CriarContexto(empresa))
        {
            cadastro.Pessoas.AddRange(vendedora, original);
            await cadastro.SaveChangesAsync(Cancelamento);
        }

        // As marcas são gravadas numa alteração, como na operação real; o original recebe as mesmas operações em memória.
        await using (PessoasDbContext alteracao = banco.CriarContexto(empresa))
        {
            Pessoa carregada = await PessoasDeTeste.CarregarAsync(alteracao, original.Id);
            RetirarTransportadoraEExcluir(carregada);
            await alteracao.SaveChangesAsync(Cancelamento);
        }

        RetirarTransportadoraEExcluir(original);

        await using PessoasDbContext leitura = banco.CriarContexto(empresa);
        Pessoa lida = await PessoasDeTeste.CarregarAsync(leitura, original.Id);

        AssertMesmosDados(original, lida);
        AssertMesmosDados(original.Cliente!, lida.Cliente!);
        AssertMesmosDados(original.Fornecedor!, lida.Fornecedor!);
        AssertMesmosDados(original.Vendedor!, lida.Vendedor!);
        AssertMesmosDados(original.Transportadora!, lida.Transportadora!);
        AssertMesmosDados(original.Colaborador!, lida.Colaborador!);
        AssertMesmasPartes(original.Enderecos, lida.Enderecos);
        AssertMesmasPartes(original.Contatos, lida.Contatos);

        // As marcas do critério, além da comparação geral.
        Assert.True(lida.Excluida);
        Assert.True(lida.Transportadora!.Retirado);
    }

    private static void RetirarTransportadoraEExcluir(Pessoa pessoa)
    {
        Assert.True(pessoa.RetirarTransportadora().IsSuccess);
        Assert.True(pessoa.Excluir(possuiClientesVinculados: false).IsSuccess);
    }

    // A ordem das coleções não é gravada (nenhum requisito pede): as partes são comparadas pelo Id.
    private static void AssertMesmasPartes<TParte>(IReadOnlyList<TParte> esperadas, IReadOnlyList<TParte> lidas)
        where TParte : Entity
    {
        Assert.Equal(esperadas.Count, lidas.Count);
        foreach ((TParte esperada, TParte lida) in esperadas.OrderBy(p => p.Id).Zip(lidas.OrderBy(p => p.Id)))
        {
            AssertMesmosDados(esperada, lida);
        }
    }

    // Toda propriedade pública, exceto as partes do agregado, comparadas à parte: uma propriedade nova entra sozinha.
    private static void AssertMesmosDados(object esperado, object lido)
    {
        Type tipo = esperado.GetType();
        Assert.Equal(tipo, lido.GetType());

        foreach (PropertyInfo propriedade in tipo.GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (EhParteDoAgregado(propriedade.PropertyType))
            {
                continue;
            }

            object? valorEsperado = propriedade.GetValue(esperado);
            object? valorLido = propriedade.GetValue(lido);
            Assert.True(
                Equals(valorEsperado, valorLido),
                $"{tipo.Name}.{propriedade.Name}: gravado {valorEsperado ?? "null"}, lido {valorLido ?? "null"}.");
        }
    }

    private static bool EhParteDoAgregado(Type tipo) =>
        typeof(Papel).IsAssignableFrom(tipo)
        || (tipo.IsGenericType && tipo.GetGenericTypeDefinition() == typeof(IReadOnlyList<>));
}
