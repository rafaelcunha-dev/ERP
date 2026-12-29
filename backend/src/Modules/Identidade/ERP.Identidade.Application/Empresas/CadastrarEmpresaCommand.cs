namespace ERP.Identidade.Application.Empresas;

/// <summary>Pedido de cadastro de empresa com o CNPJ e a razão social como digitados (RF-ID-04); a normalização e a forma são do domínio.</summary>
public sealed record CadastrarEmpresaCommand(string? Cnpj, string? RazaoSocial);
