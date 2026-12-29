namespace ERP.Identidade.Application;

/// <summary>Token de acesso emitido e o fim da sua validade, devolvido na resposta do login e da renovação (RF-ID-01).</summary>
public sealed record TokenDeAcesso(string Valor, DateTimeOffset ExpiraEm);
