namespace ERP.Identidade.Application.Empresas;

/// <summary>Pedido de cancelamento, definitivo, da empresa indicada pelo CNPJ como digitado (RF-ID-04 e RN-ID-15).</summary>
public sealed record CancelarEmpresaCommand(string? Cnpj);
