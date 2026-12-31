namespace ERP.Pessoas.Application.Listagem;

/// <summary>Listagem das pessoas da empresa atual (RF-04 a RF-09), com os parâmetros como vieram (D13 da atividade 6.1): o handler confere a página e converte os filtros (D1 da atividade 6.8).</summary>
/// <param name="Pagina">A página pedida, a partir de 1; além da última, vale a última (RF-08).</param>
/// <param name="Situacao">Todas, Ativas, Bloqueadas ou Excluidas, sem diferença de maiúsculas; ausente vale Todas (RF-05).</param>
/// <param name="Papel">Cliente, Fornecedor, Vendedor, Transportadora ou Colaborador, sem diferença de maiúsculas; ausente vale todos os papéis (RF-07).</param>
/// <param name="Busca">O termo da busca, normalizado pelo handler (RF-06); ausente ou vazio vale sem busca.</param>
public sealed record ListarPessoasQuery(int Pagina = 1, string? Situacao = null, string? Papel = null, string? Busca = null);
