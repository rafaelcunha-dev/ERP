namespace ERP.Pessoas.Domain.Tests;

/// <summary>Endereço válido de base (CA-153), ajustado em cada teste com <c>with</c>.</summary>
internal static class DadosEnderecoValidos
{
    public static DadosEndereco Criar() => new()
    {
        NomeLocal = "Matriz",
        Cep = "01001-000",
        Logradouro = "Praça da Sé",
        Numero = "100",
        Bairro = "Sé",
        Cidade = "São Paulo",
        Uf = "SP",
    };
}
