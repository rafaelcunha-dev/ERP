namespace ERP.Pessoas.Application.Abstractions;

/// <summary>Valores únicos na empresa, protegidos por índice único no banco (RN-07, RN-14 e RN-18).</summary>
public enum ValorUnico
{
    Email,
    Documento,
    CodigoVendedor,
}
