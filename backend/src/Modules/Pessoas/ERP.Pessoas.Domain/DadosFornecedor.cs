namespace ERP.Pessoas.Domain;

/// <summary>Dados informados para o papel Fornecedor (RN-17), como chegaram: a validação fica em <see cref="Pessoa.Cadastrar"/>.</summary>
public sealed record DadosFornecedor
{
    /// <summary>Prazo de entrega em dias; não informado (0) é o padrão.</summary>
    public int PrazoEntregaDias { get; init; }

    /// <summary>Pedido mínimo em reais; não informado (0) é o padrão, 0,00.</summary>
    public decimal PedidoMinimo { get; init; }

    /// <summary>Não informado (0) vale o padrão, nenhum.</summary>
    public TipoFrete FretePadrao { get; init; }

    /// <summary>Chave PIX, sem validação de formato.</summary>
    public string? ChavePix { get; init; }
}
