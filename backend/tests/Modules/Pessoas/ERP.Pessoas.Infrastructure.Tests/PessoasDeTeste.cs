using ERP.Pessoas.Domain;
using ERP.SharedKernel;

namespace ERP.Pessoas.Infrastructure.Tests;

/// <summary>Pessoas montadas pelo domínio para os testes de integração do módulo.</summary>
internal static class PessoasDeTeste
{
    /// <summary>Data atual usada nos testes.</summary>
    public static readonly DateOnly Hoje = new(2026, 12, 27);

    /// <summary>Cadastra com a data atual dos testes e exige sucesso, com os erros na mensagem.</summary>
    public static Pessoa Cadastrar(DadosCadastroPessoa dados)
    {
        Result<Pessoa> resultado = Pessoa.Cadastrar(dados, Hoje);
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
}
