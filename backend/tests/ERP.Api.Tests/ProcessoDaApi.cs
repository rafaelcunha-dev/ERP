using System.Diagnostics;

namespace ERP.Api.Tests;

/// <summary>
/// Executa a Api como processo real (D11 da atividade 5.8; D4 e D5 da atividade 5.9): `dotnet ERP.Api.dll` a partir da saída deste
/// projeto, no ambiente Production (sem os user-secrets da máquina), com a configuração pelas variáveis de ambiente recebidas.
/// O servidor não iniciado é comprovado pelo processo que termina sozinho: app.Run() só termina se for parado.
/// </summary>
internal static class ProcessoDaApi
{
    private static readonly TimeSpan _prazo = TimeSpan.FromSeconds(60);

    /// <summary>Executa a Api com os argumentos; um valor null no ambiente remove a variável herdada, se houver.</summary>
    internal static async Task<Execucao> ExecutarAsync(
        IReadOnlyDictionary<string, string?> ambiente, IEnumerable<string> argumentos, CancellationToken cancellationToken)
    {
        var inicio = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = AppContext.BaseDirectory,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        inicio.ArgumentList.Add(Path.Combine(AppContext.BaseDirectory, "ERP.Api.dll"));
        foreach (string argumento in argumentos)
        {
            inicio.ArgumentList.Add(argumento);
        }

        inicio.Environment["ASPNETCORE_ENVIRONMENT"] = "Production";
        inicio.Environment["DOTNET_ENVIRONMENT"] = "Production";
        foreach ((string nome, string? valor) in ambiente)
        {
            inicio.Environment[nome] = valor;
        }

        using Process processo = Process.Start(inicio)!;
        processo.StandardInput.Close();
        Task<string> saida = processo.StandardOutput.ReadToEndAsync(cancellationToken);
        Task<string> erros = processo.StandardError.ReadToEndAsync(cancellationToken);

        using var limite = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limite.CancelAfter(_prazo);
        try
        {
            await processo.WaitForExitAsync(limite.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            processo.Kill(entireProcessTree: true);
            Assert.Fail($"O processo não terminou em {_prazo.TotalSeconds} segundos: o servidor HTTP pode ter sido iniciado.");
        }

        return new Execucao(processo.ExitCode, await saida, await erros);
    }

    internal sealed record Execucao(int Codigo, string Saida, string Erros);
}
