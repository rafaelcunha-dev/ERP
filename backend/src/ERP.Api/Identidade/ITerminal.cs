namespace ERP.Api.Identidade;

/// <summary>
/// Entrada e saída do comando de administração (RN-ID-14; D13 da atividade 5.8). O console real fica no TerminalDoConsole, e os
/// testes usam um dublê, porque não conseguem digitar num console.
/// </summary>
internal interface ITerminal
{
    /// <summary>False quando a entrada vem redirecionada (arquivo ou pipe): sem teclado, a senha não é pedida (D13).</summary>
    bool Interativo { get; }

    /// <summary>Uma linha na saída padrão: o resultado do comando aceito.</summary>
    void Escrever(string linha);

    /// <summary>Uma linha na saída de erro: a recusa ou o erro inesperado.</summary>
    void EscreverErro(string linha);

    /// <summary>Exibe a pergunta e lê a senha sem mostrar o que é digitado; só é chamado com o terminal interativo.</summary>
    string LerSenha(string pergunta);
}
