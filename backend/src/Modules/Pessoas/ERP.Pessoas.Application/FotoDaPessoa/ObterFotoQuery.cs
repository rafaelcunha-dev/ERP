namespace ERP.Pessoas.Application.FotoDaPessoa;

/// <summary>Pedido de leitura da foto da pessoa (ADR 0007, seção 4), também da pessoa excluída (D3 da atividade 6.7).</summary>
public sealed record ObterFotoQuery(Guid PessoaId);
