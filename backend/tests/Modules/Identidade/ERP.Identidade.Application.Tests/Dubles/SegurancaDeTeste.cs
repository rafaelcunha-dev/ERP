using ERP.Identidade.Domain;

namespace ERP.Identidade.Application.Tests.Dubles;

/// <summary>Hash previsível ("hash:" mais a senha), com a contagem das conferências reais e das simuladas.</summary>
internal sealed class HashDeSenhaDeTeste : IHashDeSenha
{
    public static string HashDe(string senha) => $"hash:{senha}";

    public List<string> Conferidas { get; } = [];

    public List<string> Simuladas { get; } = [];

    public string Gerar(Senha senha) => HashDe(senha.Texto);

    public bool Conferir(string senhaDigitada, string hash)
    {
        Conferidas.Add(senhaDigitada);
        return hash == HashDe(senhaDigitada);
    }

    public void SimularConferencia(string senhaDigitada) => Simuladas.Add(senhaDigitada);
}

/// <summary>Emite A1, A2, e assim por diante, com 15 minutos de prazo, e guarda para quem e quando emitiu.</summary>
internal sealed class EmissorDeTeste : IEmissorDeTokenDeAcesso
{
    public List<(Usuario Usuario, DateTimeOffset Agora)> Emitidos { get; } = [];

    public TokenDeAcesso Emitir(Usuario usuario, DateTimeOffset agora)
    {
        Emitidos.Add((usuario, agora));
        return new TokenDeAcesso($"A{Emitidos.Count}", agora.AddMinutes(15));
    }
}

/// <summary>Gera R1, R2, e assim por diante, com o hash "hash-de-" mais o valor.</summary>
internal sealed class GeradorDeTeste : IGeradorDeTokenDeRenovacao
{
    public int Gerados { get; private set; }

    public TokenDeRenovacao Gerar()
    {
        Gerados++;
        string valor = $"R{Gerados}";
        return new TokenDeRenovacao(valor, CalcularHash(valor));
    }

    public string CalcularHash(string valor) => $"hash-de-{valor}";
}
