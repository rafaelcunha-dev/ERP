namespace ERP.BuildingBlocks.Infrastructure.Tests;

/// <summary>Valor com construtor privado, guardado como coluna por conversor: reproduz o caso do Documento do Cadastro de Pessoas.</summary>
public sealed record CodigoDeTeste
{
    private CodigoDeTeste(string valor) => Valor = valor;

    public string Valor { get; }

    public static CodigoDeTeste Criar(string valor) => new(valor);
}
