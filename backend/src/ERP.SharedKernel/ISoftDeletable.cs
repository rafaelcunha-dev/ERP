namespace ERP.SharedKernel;

/// <summary>Marca uma entidade com exclusão lógica: o registro excluído continua guardado e sai das consultas pelo filtro de exclusão. Só o domínio altera a marca.</summary>
public interface ISoftDeletable
{
    /// <summary>Indica se o registro está excluído logicamente.</summary>
    bool Excluida { get; }
}
