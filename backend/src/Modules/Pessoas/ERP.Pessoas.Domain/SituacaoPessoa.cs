namespace ERP.Pessoas.Domain;

/// <summary>Situação da pessoa (RN-25); "bloqueada" equivale a "inativa". Sem membro 0: o valor 0 significa "não informado" e vale o padrão, ativa.</summary>
public enum SituacaoPessoa
{
    Ativa = 1,
    Bloqueada = 2,
}
