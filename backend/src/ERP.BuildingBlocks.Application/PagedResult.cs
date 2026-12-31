namespace ERP.BuildingBlocks.Application;

/// <summary>Uma página de resultados de uma listagem (D13 da atividade 6.1): os itens da página, o número dela, o total de páginas e o total de itens.</summary>
/// <remarks>Só carrega os dados: a regra da página (tamanho, última página, sem resultados) fica no handler de cada listagem.</remarks>
public sealed record PagedResult<T>(IReadOnlyList<T> Itens, int Pagina, int TotalPaginas, int TotalItens);
