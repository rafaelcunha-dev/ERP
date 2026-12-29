using ERP.Api.Identidade;

namespace ERP.Api.Tests;

/// <summary>
/// Dublê do terminal do comando de administração (D13 da atividade 5.8): as senhas digitadas vêm de uma fila, na ordem, e as
/// perguntas e as duas saídas ficam guardadas para conferência.
/// </summary>
internal sealed class TerminalDeTeste(params string[] senhasDigitadas) : ITerminal
{
    private readonly Queue<string> _senhas = new(senhasDigitadas);
    private readonly List<string> _perguntas = [];
    private readonly List<string> _saida = [];
    private readonly List<string> _erros = [];

    /// <summary>False simula a entrada redirecionada, sem teclado (D13).</summary>
    public bool Interativo { get; init; } = true;

    /// <summary>Perguntas feitas na leitura da senha, na ordem.</summary>
    public IReadOnlyList<string> Perguntas => _perguntas;

    public IReadOnlyList<string> Saida => _saida;

    public IReadOnlyList<string> Erros => _erros;

    /// <summary>Tudo o que apareceu no terminal (perguntas e as duas saídas): a senha nunca pode estar aqui (CA-ID-86 e CA-ID-88).</summary>
    public string TudoQueApareceu => string.Join('\n', [.. _perguntas, .. _saida, .. _erros]);

    public void Escrever(string linha) => _saida.Add(linha);

    public void EscreverErro(string linha) => _erros.Add(linha);

    /// <exception cref="InvalidOperationException">O comando pediu mais senhas do que o teste previu.</exception>
    public string LerSenha(string pergunta)
    {
        _perguntas.Add(pergunta);
        return _senhas.Count > 0
            ? _senhas.Dequeue()
            : throw new InvalidOperationException("O teste não previu esta leitura de senha.");
    }
}
