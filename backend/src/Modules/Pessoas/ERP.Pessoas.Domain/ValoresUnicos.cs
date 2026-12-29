namespace ERP.Pessoas.Domain;

/// <summary>Valores do cadastro que a Application consulta na unicidade (RN-07, RN-14 e RN-18), normalizados como são guardados; null quando não informado ou recusado por uma regra anterior à unicidade (CA-279).</summary>
public sealed record ValoresUnicos(string? Email, string? Documento, string? CodigoVendedor);
