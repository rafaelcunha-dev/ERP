namespace ERP.Pessoas.Application.Restauracao;

/// <summary>Informação sobre uma operação aceita, com código e mensagem, como os erros (ADR 0006).</summary>
public sealed record AvisoDto(string Codigo, string Mensagem);
