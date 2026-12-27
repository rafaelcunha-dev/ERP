using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace ERP.ArchitectureTests;

/// <summary>Exceção da lista permitida: arquivo relativo a backend/ com "/", nome vigiado e justificativa.</summary>
internal sealed record ExcecaoPermitida(string Arquivo, string Nome, string Justificativa);

/// <summary>Uso de um nome vigiado. Sem <see cref="AceitaListaPermitida"/>, nem a lista permitida o libera.</summary>
internal sealed record Ocorrencia(string Arquivo, int Linha, string Nome, string Motivo, bool AceitaListaPermitida)
{
    public override string ToString() => $"{Arquivo}:{Linha} {Nome}: {Motivo}";
}

/// <summary>Ocorrências proibidas e entradas da lista permitida que não liberaram nenhuma ocorrência.</summary>
internal sealed record ResultadoDaVarredura(IReadOnlyList<Ocorrencia> Proibidas, IReadOnlyList<ExcecaoPermitida> SemUso);

/// <summary>ADR 0003, seção 3.5 (TESTE-08): chamadas que escapam do filtro ou do interceptor.</summary>
/// <remarks>
/// Varredura sintática: lê a syntax tree de cada arquivo, então espaços, quebras de linha, comentários e textos
/// entre aspas não interferem. Não compila a solução: acusa qualquer método com um nome vigiado, mesmo fora do EF Core.
/// </remarks>
internal static class VarreduraDeChamadas
{
    private const string IgnoreQueryFilters = "IgnoreQueryFilters";

    private static readonly HashSet<string> _nomesVigiados =
    [
        IgnoreQueryFilters,
        "FromSql", "FromSqlRaw", "FromSqlInterpolated",
        "SqlQuery", "SqlQueryRaw",
        "ExecuteSql", "ExecuteSqlAsync", "ExecuteSqlRaw", "ExecuteSqlRawAsync",
        "ExecuteSqlInterpolated", "ExecuteSqlInterpolatedAsync",
        "ExecuteUpdate", "ExecuteUpdateAsync", "ExecuteDelete", "ExecuteDeleteAsync",
        "Sql", // MigrationBuilder.Sql: SQL bruto numa migration (D6 da atividade 4.7).
    ];

    // Filtros que IgnoreQueryFilters pode desligar sem lista permitida: nunca o de empresa.
    private static readonly HashSet<string> _filtrosLiberados = ["SoftDeleteFilter"];

    public static ResultadoDaVarredura Verificar(
        IEnumerable<(string Arquivo, string Codigo)> arquivos, IReadOnlyCollection<ExcecaoPermitida> permitidas)
    {
        var encontradas = arquivos.SelectMany(a => Varrer(a.Arquivo, a.Codigo)).ToList();
        var proibidas = encontradas.Where(o => !permitidas.Any(p => Libera(p, o))).ToList();
        var semUso = permitidas.Where(p => !encontradas.Any(o => Libera(p, o))).ToList();
        return new(proibidas, semUso);
    }

    private static bool Libera(ExcecaoPermitida permitida, Ocorrencia ocorrencia) =>
        ocorrencia.AceitaListaPermitida
        && string.Equals(permitida.Arquivo, ocorrencia.Arquivo, StringComparison.OrdinalIgnoreCase)
        && permitida.Nome == ocorrencia.Nome;

    private static IEnumerable<Ocorrencia> Varrer(string arquivo, string codigo) =>
        CSharpSyntaxTree.ParseText(codigo).GetRoot().DescendantNodes()
            .OfType<SimpleNameSyntax>()
            .Where(nome => _nomesVigiados.Contains(nome.Identifier.ValueText))
            .Select(nome => Avaliar(arquivo, nome))
            .OfType<Ocorrencia>();

    private static Ocorrencia? Avaliar(string arquivo, SimpleNameSyntax nome)
    {
        var linha = nome.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
        var texto = nome.Identifier.ValueText;
        Ocorrencia Acusar(string motivo, bool aceitaLista = true) => new(arquivo, linha, texto, motivo, aceitaLista);

        if (texto != IgnoreQueryFilters)
        {
            return Acusar("SQL bruto ou operação em lote fora da lista permitida");
        }

        return ArgumentosDosFiltros(nome) switch
        {
            null => Acusar("usado fora de uma chamada (method group)"),
            [] => Acusar("sem argumentos, desliga todos os filtros", aceitaLista: false),
            var argumentos when argumentos.Any(CitaFiltroDeEmpresa) => Acusar("desliga o filtro de empresa", aceitaLista: false),
            var argumentos when argumentos.Any(CitaTextoLiteral) =>
                Acusar("cita um filtro por texto, que pode ser o de empresa", aceitaLista: false),
            [{ Expression: CollectionExpressionSyntax { Elements: [_, ..] } colecao }]
                when colecao.Elements.All(EhFiltroLiberado) => null,
            _ => Acusar("só com uma coleção dos filtros liberados, escritos no próprio código"),
        };
    }

    // Argumentos que indicam os filtros. Na forma estática, EntityFrameworkQueryableExtensions.IgnoreQueryFilters(q, ...)
    // ou a chamada sem receptor (using static), o primeiro argumento é a consulta e fica de fora (D4 da atividade 4.7).
    private static List<ArgumentSyntax>? ArgumentosDosFiltros(SimpleNameSyntax nome)
    {
        if (ArgumentosDaChamada(nome) is not { } lista)
        {
            return null;
        }

        var formaEstatica = nome.Parent switch
        {
            MemberAccessExpressionSyntax acesso => NomeFinal(acesso.Expression) == "EntityFrameworkQueryableExtensions",
            MemberBindingExpressionSyntax => false,
            _ => true,
        };
        return [.. lista.Arguments.Skip(formaEstatica ? 1 : 0)];
    }

    private static string? NomeFinal(ExpressionSyntax expressao) => expressao switch
    {
        SimpleNameSyntax simples => simples.Identifier.ValueText,
        MemberAccessExpressionSyntax acesso => acesso.Name.Identifier.ValueText,
        AliasQualifiedNameSyntax alias => alias.Name.Identifier.ValueText,
        _ => null,
    };

    // Argumentos quando o nome é o método chamado: x.Metodo(...), x?.Metodo(...) ou Metodo(...).
    private static ArgumentListSyntax? ArgumentosDaChamada(SimpleNameSyntax nome)
    {
        ExpressionSyntax chamado = nome.Parent switch
        {
            MemberAccessExpressionSyntax acesso when acesso.Name == nome => acesso,
            MemberBindingExpressionSyntax ligacao => ligacao,
            _ => nome,
        };
        return chamado.Parent is InvocationExpressionSyntax chamada && chamada.Expression == chamado
            ? chamada.ArgumentList
            : null;
    }

    private static bool CitaFiltroDeEmpresa(ArgumentSyntax argumento) =>
        argumento.DescendantNodes().OfType<SimpleNameSyntax>().Any(n => n.Identifier.ValueText == "TenantFilter");

    // Texto entre aspas ou interpolado: o valor pode ser o do filtro de empresa, e a varredura sintática não o resolve.
    private static bool CitaTextoLiteral(ArgumentSyntax argumento) =>
        argumento.DescendantNodesAndSelf()
            .Any(n => n is LiteralExpressionSyntax { Token.Value: string } or InterpolatedStringExpressionSyntax);

    private static bool EhFiltroLiberado(CollectionElementSyntax elemento) =>
        elemento is ExpressionElementSyntax { Expression: var expressao }
        && expressao switch
        {
            MemberAccessExpressionSyntax acesso => _filtrosLiberados.Contains(acesso.Name.Identifier.ValueText),
            IdentifierNameSyntax nome => _filtrosLiberados.Contains(nome.Identifier.ValueText),
            _ => false,
        };
}
