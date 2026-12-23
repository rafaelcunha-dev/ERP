namespace ERP.Pessoas.Domain;

/// <summary>Dados informados para o papel Cliente (RN-16), como chegaram: a validação fica em <see cref="Pessoa.Cadastrar"/>.</summary>
public sealed record DadosCliente
{
    /// <summary>Limite de crédito em reais; não informado (0) é o padrão, 0,00.</summary>
    public decimal LimiteCredito { get; init; }

    /// <summary>Desconto fixo em porcentagem; não informado (0) é o padrão, 0,00.</summary>
    public decimal DescontoFixo { get; init; }

    /// <summary>Condição de pagamento do módulo de Vendas; não informada (null) significa livre, escolhida na venda.</summary>
    public Guid? CondicaoPagamentoId { get; init; }

    public bool BloqueioAutomaticoAtraso { get; init; }

    /// <summary>Id da pessoa indicada como vendedor responsável; null quando não há indicação.</summary>
    public Guid? VendedorResponsavelId { get; init; }

    /// <summary>Resultado da verificação da RN-16, feita pela Application; sem verificação (false), a indicação é recusada.</summary>
    public bool VendedorResponsavelApto { get; init; }
}
