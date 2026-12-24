namespace ERP.Pessoas.Domain.Tests;

/// <summary>Cadastro válido de base ("com os demais dados válidos"), ajustado em cada teste com <c>with</c>.</summary>
internal static class DadosPessoaValidos
{
    /// <summary>Data atual usada nos testes.</summary>
    public static readonly DateOnly Hoje = new(2026, 12, 23);

    public static DadosCadastroPessoa Criar() => new()
    {
        Tipo = TipoPessoa.Fisica,
        Nome = "Maria Silva",
        Email = "maria@empresa.com",
    };

    /// <summary>Alteração válida de base, com os mesmos dados comuns de <see cref="Criar"/>, ajustada em cada teste com <c>with</c>.</summary>
    public static DadosComunsPessoa CriarComuns() => new()
    {
        Tipo = TipoPessoa.Fisica,
        Nome = "Maria Silva",
        Email = "maria@empresa.com",
    };
}
