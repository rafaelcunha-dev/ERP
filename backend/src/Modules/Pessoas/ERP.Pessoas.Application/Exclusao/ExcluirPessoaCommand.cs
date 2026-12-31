namespace ERP.Pessoas.Application.Exclusao;

/// <summary>Pedido de exclusão lógica da pessoa (RN-26), sem versão (D8 da atividade 6.1): a situação é verificada no momento da execução (RNF-03).</summary>
public sealed record ExcluirPessoaCommand(Guid Id);
