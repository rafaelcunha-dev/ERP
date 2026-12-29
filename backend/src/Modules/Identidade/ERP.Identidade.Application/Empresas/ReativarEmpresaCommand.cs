namespace ERP.Identidade.Application.Empresas;

/// <summary>Pedido de reativação da empresa indicada pelo CNPJ como digitado (RF-ID-04 e RN-ID-15).</summary>
public sealed record ReativarEmpresaCommand(string? Cnpj);
