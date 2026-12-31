namespace ERP.Pessoas.Domain;

/// <summary>Respostas das consultas de unicidade da Application (RN-07, RN-14 e RN-18) para os <see cref="ValoresUnicos"/>, no cadastro, na alteração (RN-24) e na restauração (RN-27): verdadeiro quando o valor já pertence a outra pessoa da empresa.</summary>
public sealed record VerificacoesDoCadastro(bool EmailEmUso, bool DocumentoEmUso, bool CodigoVendedorEmUso)
{
    /// <summary>Nenhum valor em uso.</summary>
    public static readonly VerificacoesDoCadastro SemValoresEmUso = new(false, false, false);
}
