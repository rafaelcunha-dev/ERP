using ERP.BuildingBlocks.Application;
using ERP.Pessoas.Application.Abstractions;
using ERP.Pessoas.Domain;
using ERP.SharedKernel;

namespace ERP.Pessoas.Application.Listagem;

/// <summary>
/// Lista as pessoas da empresa atual (RF-04 a RF-09): confere os parâmetros (D1 e D8 da atividade 6.8), pergunta à porta de leitura
/// com o mesmo filtro e aplica a regra da página (D2 da atividade 6.8; D13 e D14 da atividade 6.1).
/// </summary>
public sealed class ListarPessoasHandler(IPessoaConsultas pessoaConsultas)
{
    /// <summary>Tamanho fixo da página (RF-08 e D14 da atividade 6.1): o cliente não o escolhe, e por isso não há limite técnico (PENDÊNCIA-05).</summary>
    public const int TamanhoDaPagina = 10;

    public async Task<Result<PagedResult<PessoaDaListagemDto>>> ExecutarAsync(
        ListarPessoasQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        // Todos os motivos, um por campo, na ordem dos campos (QUESTÃO-12); nenhuma consulta com parâmetro recusado.
        List<Error> erros = [];
        if (query.Pagina < 1)
        {
            erros.Add(ErrosDaPessoa.PaginaInvalida);
        }

        if (!TentarOpcao(query.Situacao, out SituacaoDaListagem? situacao))
        {
            erros.Add(ErrosDaPessoa.SituacaoDaListagemInvalida);
        }

        if (!TentarOpcao(query.Papel, out PapelDaListagem? papel))
        {
            erros.Add(ErrosDaPessoa.PapelDaListagemInvalido);
        }

        if (erros.Count > 0)
        {
            return Result<PagedResult<PessoaDaListagemDto>>.Failure(erros);
        }

        FiltroDaListagem filtro = new(situacao ?? SituacaoDaListagem.Todas, papel, TermoDeBusca.Criar(query.Busca));

        // Sem resultado: página 1, sem páginas e sem ler a fatia (D13 da atividade 6.1).
        int totalItens = await pessoaConsultas.ContarAsync(filtro, cancellationToken);
        if (totalItens == 0)
        {
            return Result<PagedResult<PessoaDaListagemDto>>.Success(new([], Pagina: 1, TotalPaginas: 0, TotalItens: 0));
        }

        // A página além da última vale a última (RF-08), limitada antes da conta da fatia.
        int totalPaginas = (totalItens + TamanhoDaPagina - 1) / TamanhoDaPagina;
        int pagina = Math.Min(query.Pagina, totalPaginas);
        IReadOnlyList<PessoaDaListagemDto> itens = await pessoaConsultas.ListarAsync(
            filtro, (pagina - 1) * TamanhoDaPagina, TamanhoDaPagina, cancellationToken);

        return Result<PagedResult<PessoaDaListagemDto>>.Success(new(itens, pagina, totalPaginas, totalItens));
    }

    // Só o nome de uma opção, sem diferença de maiúsculas (D1): ao contrário do Enum.TryParse, recusa número e combinação.
    // Ausente ou vazio é aceito, sem opção, e o chamador aplica o padrão.
    private static bool TentarOpcao<TOpcao>(string? texto, out TOpcao? opcao)
        where TOpcao : struct, Enum
    {
        opcao = null;
        if (string.IsNullOrEmpty(texto))
        {
            return true;
        }

        foreach (TOpcao valor in Enum.GetValues<TOpcao>())
        {
            if (string.Equals(valor.ToString(), texto, StringComparison.OrdinalIgnoreCase))
            {
                opcao = valor;
                return true;
            }
        }

        return false;
    }
}
