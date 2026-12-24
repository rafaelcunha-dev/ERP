namespace ERP.Pessoas.Domain.Tests;

/// <summary>Contato válido de base (CA-222): só o nome, ajustado em cada teste com <c>with</c>.</summary>
internal static class DadosContatoValidos
{
    public static DadosContato Criar() => new() { Nome = "Carlos Silva" };
}
