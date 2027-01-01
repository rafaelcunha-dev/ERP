namespace ERP.Pessoas.Application.ExclusaoDefinitiva;

/// <summary>Pedido de exclusão definitiva da pessoa excluída (RN-28), sem versão (D8 da atividade 6.1): a situação é verificada no momento da execução (RNF-03).</summary>
public sealed record ExcluirPessoaDefinitivamenteCommand(Guid Id);
