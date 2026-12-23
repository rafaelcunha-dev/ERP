namespace ERP.Pessoas.Domain;

/// <summary>Frete padrão do fornecedor (RN-17). Sem membro 0: o valor 0 significa "não informado" e vale o padrão, nenhum.</summary>
public enum TipoFrete
{
    Nenhum = 1,

    /// <summary>Frete por conta do fornecedor, que entrega na empresa.</summary>
    Cif = 2,

    /// <summary>Frete por conta da empresa, que retira ou contrata o transporte.</summary>
    Fob = 3,
}
