namespace ERP.SharedKernel;

/// <summary>Categoria de uma recusa, que a Api traduz no código HTTP (ADR 0006, seção 2).</summary>
public enum ErrorType
{
    /// <summary>Regra violada, inclusive a unicidade: 400.</summary>
    Validation,

    /// <summary>Registro não encontrado na empresa: 404.</summary>
    NotFound,

    /// <summary>Conflito de edição: 409.</summary>
    Conflict,

    /// <summary>Credenciais ou sessão recusadas: 401.</summary>
    Unauthorized,

    /// <summary>Empresa ou usuário sem acesso: 403.</summary>
    Forbidden,
}
