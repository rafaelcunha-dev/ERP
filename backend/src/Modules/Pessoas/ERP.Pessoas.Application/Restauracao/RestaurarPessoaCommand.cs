namespace ERP.Pessoas.Application.Restauracao;

/// <summary>Pedido de restauração da pessoa excluída (RN-27), sem versão (D8 da atividade 6.1): a situação é verificada no momento da execução (RNF-03).</summary>
public sealed record RestaurarPessoaCommand(Guid Id);
