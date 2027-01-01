namespace ERP.Pessoas.Application.Restauracao;

/// <summary>Resposta da restauração (D10 da atividade 6.1): a lista de avisos, vazia quando não há aviso.</summary>
public sealed record RestauracaoDto(IReadOnlyList<AvisoDto> Avisos);
