using System.Text;

namespace ERP.Api.Identidade;

/// <summary>
/// Terminal real do comando de administração (RN-ID-14; D13 da atividade 5.8): a senha é lida tecla a tecla, sem eco e sem
/// caractere no lugar das teclas. As perguntas vão para a saída de erro, para que a saída padrão traga só o resultado.
/// </summary>
internal sealed class TerminalDoConsole : ITerminal
{
    public bool Interativo => !Console.IsInputRedirected;

    public void Escrever(string linha) => Console.Out.WriteLine(linha);

    public void EscreverErro(string linha) => Console.Error.WriteLine(linha);

    public string LerSenha(string pergunta)
    {
        Console.Error.Write(pergunta);
        var senha = new StringBuilder();
        while (true)
        {
            ConsoleKeyInfo tecla = Console.ReadKey(intercept: true);
            if (tecla.Key == ConsoleKey.Enter)
            {
                Console.Error.WriteLine();
                return senha.ToString();
            }

            if (tecla.Key == ConsoleKey.Backspace)
            {
                if (senha.Length > 0)
                {
                    senha.Length--;
                }
            }
            else if (!char.IsControl(tecla.KeyChar))
            {
                senha.Append(tecla.KeyChar);
            }
        }
    }
}
