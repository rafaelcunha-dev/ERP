using ERP.SharedKernel;

namespace ERP.Pessoas.Domain.Tests;

/// <summary>Verificações comuns dos testes de cadastro e das operações da pessoa.</summary>
internal static class CadastroPessoaTeste
{
    /// <summary>Cadastra com a data atual dos testes e exige sucesso.</summary>
    public static Pessoa Cadastrar(DadosCadastroPessoa dados)
    {
        Result<Pessoa> resultado = Pessoa.Cadastrar(dados, DadosPessoaValidos.Hoje, VerificacoesDoCadastro.SemValoresEmUso);

        Assert.True(resultado.IsSuccess);
        return resultado.Value;
    }

    /// <summary>Altera os dados comuns com a data atual dos testes e exige sucesso.</summary>
    public static void Alterar(Pessoa pessoa, DadosComunsPessoa dados) =>
        Assert.True(pessoa.Alterar(dados, DadosPessoaValidos.Hoje, VerificacoesDoCadastro.SemValoresEmUso).IsSuccess);

    /// <summary>Exclui a pessoa sem clientes vinculados e exige sucesso.</summary>
    public static void Excluir(Pessoa pessoa) =>
        Assert.True(pessoa.Excluir(possuiClientesVinculados: false).IsSuccess);

    /// <summary>Exige a recusa com um único erro, o informado.</summary>
    /// <param name="campo">Campo esperado no erro; null quando o erro não se refere a um campo.</param>
    public static void AssertRecusado(DadosCadastroPessoa dados, string codigo, string mensagem, string? campo)
    {
        Result<Pessoa> resultado = Pessoa.Cadastrar(dados, DadosPessoaValidos.Hoje, VerificacoesDoCadastro.SemValoresEmUso);

        Assert.True(resultado.IsFailure);
        Assert.Equal([new Error(codigo, mensagem, field: campo)], resultado.Errors);
    }

    /// <summary>Exige a recusa da operação com um único erro, o informado.</summary>
    /// <param name="campo">Campo esperado no erro; null quando o erro não se refere a um campo.</param>
    public static void AssertRecusado(Result resultado, string codigo, string mensagem, string? campo)
    {
        Assert.True(resultado.IsFailure);
        Assert.Equal([new Error(codigo, mensagem, field: campo)], resultado.Errors);
    }
}
