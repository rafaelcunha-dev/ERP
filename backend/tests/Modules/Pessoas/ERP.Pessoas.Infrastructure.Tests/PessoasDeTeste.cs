using ERP.BuildingBlocks.Infrastructure;
using ERP.Pessoas.Domain;
using ERP.Pessoas.Infrastructure.Persistence;
using ERP.SharedKernel;
using Microsoft.EntityFrameworkCore;

namespace ERP.Pessoas.Infrastructure.Tests;

/// <summary>Pessoas montadas pelo domínio para os testes de integração do módulo.</summary>
internal static class PessoasDeTeste
{
    /// <summary>Data atual usada nos testes.</summary>
    public static readonly DateOnly Hoje = new(2026, 12, 27);

    /// <summary>Cadastra com a data atual dos testes e exige sucesso, com os erros na mensagem.</summary>
    public static Pessoa Cadastrar(DadosCadastroPessoa dados)
    {
        Result<Pessoa> resultado = Pessoa.Cadastrar(dados, Hoje, VerificacoesDoCadastro.SemValoresEmUso);
        Assert.True(resultado.IsSuccess, string.Join(" ", resultado.Errors.Select(erro => erro.Message)));
        return resultado.Value;
    }

    /// <summary>Pessoa física só com os dados obrigatórios; o e-mail é único, para não esbarrar no índice único (RN-07).</summary>
    public static Pessoa ComNome(string nome) => Cadastrar(new DadosCadastroPessoa
    {
        Tipo = TipoPessoa.Fisica,
        Nome = nome,
        Email = $"{Guid.CreateVersion7():N}@teste.com",
    });

    /// <summary>Carrega a pessoa com todas as partes, inclusive a excluída; o filtro de empresa continua (ADR 0003).</summary>
    /// <remarks>AsSingleQuery: com duas coleções, o EF Core avisa sobre a consulta cartesiana, e o aviso vira exceção (D14).</remarks>
    public static Task<Pessoa> CarregarAsync(PessoasDbContext contexto, Guid pessoaId) =>
        contexto.Pessoas
            .IgnoreQueryFilters([TenantDbContext.SoftDeleteFilter])
            .Include(p => p.Cliente)
            .Include(p => p.Fornecedor)
            .Include(p => p.Vendedor)
            .Include(p => p.Transportadora)
            .Include(p => p.Colaborador)
            .Include(p => p.Enderecos)
            .Include(p => p.Contatos)
            .AsSingleQuery()
            .SingleAsync(p => p.Id == pessoaId, TestContext.Current.CancellationToken);
}
