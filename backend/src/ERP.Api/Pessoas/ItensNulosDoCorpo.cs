using ERP.SharedKernel;

namespace ERP.Api.Pessoas;

/// <summary>
/// Item nulo nas listas do corpo (D4 da atividade 6.11): o System.Text.Json aceita null em qualquer item de tipo de referência, e
/// a anotação de nulidade não vale para os itens de uma lista. A recusa é a do valor que o tipo não representa (ADR 0006, seção
/// 4), um erro por item nulo, na ordem das listas, antes de chamar o caso de uso; a lista nula continua valendo "nenhum item".
/// </summary>
internal static class ItensNulosDoCorpo
{
    public static IReadOnlyList<Error> Recusas(params (string Campo, IEnumerable<object?>? Itens)[] listas) =>
    [
        .. listas.SelectMany(lista => (lista.Itens ?? [])
            .Select((item, posicao) => (Item: item, Posicao: posicao))
            .Where(p => p.Item is null)
            .Select(p => RespostasDeErro.ValorInvalido($"{lista.Campo}[{p.Posicao}]"))),
    ];
}
