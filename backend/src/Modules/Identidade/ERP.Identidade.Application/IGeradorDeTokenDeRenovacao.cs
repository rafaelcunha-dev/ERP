namespace ERP.Identidade.Application;

/// <summary>Geração do token de renovação e cálculo do hash de um valor apresentado pelo cliente (D8 e D9 da atividade 5.6).</summary>
public interface IGeradorDeTokenDeRenovacao
{
    /// <summary>Gera um valor novo e imprevisível, com o seu hash.</summary>
    TokenDeRenovacao Gerar();

    /// <summary>Calcula o hash de um valor; o mesmo valor sempre dá o mesmo hash, para a busca da sessão.</summary>
    string CalcularHash(string valor);
}
