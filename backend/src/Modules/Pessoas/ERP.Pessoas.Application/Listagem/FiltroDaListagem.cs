using ERP.Pessoas.Domain;

namespace ERP.Pessoas.Application.Listagem;

/// <summary>O que a listagem procura, já convertido pelo handler (D1 e D3 da atividade 6.8); a porta de leitura aplica tudo junto (RF-06 e RF-07, "Combinação").</summary>
/// <param name="Situacao">O filtro de situação, com o padrão Todas já aplicado (RF-05).</param>
/// <param name="Papel">O papel exercido, ou null para todos os papéis, inclusive as pessoas sem papel (RF-07).</param>
/// <param name="Termo">O termo da busca, ou null quando não há busca (RF-06).</param>
public sealed record FiltroDaListagem(SituacaoDaListagem Situacao, PapelDaListagem? Papel, TermoDeBusca? Termo);
