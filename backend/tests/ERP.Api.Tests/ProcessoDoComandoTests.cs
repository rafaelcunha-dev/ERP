using System.Diagnostics;
using System.Security.Cryptography;
using ERP.Identidade.Application;
using ERP.Identidade.Domain;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Api.Tests;

/// <summary>
/// Comando de administração pela Api como processo real (CA-E05-14 e CA-E05-15; D11 e D12 da atividade 5.8): `dotnet ERP.Api.dll`
/// a partir da saída deste projeto, no ambiente Production (sem os user-secrets da máquina), sobre o banco de teste da ApiDeTeste.
/// O servidor não iniciado é comprovado pelo processo que termina sozinho: app.Run() só termina se for parado.
/// </summary>
public class ProcessoDoComandoTests(ApiDeTeste api)
{
    private static readonly TimeSpan _prazo = TimeSpan.FromSeconds(60);

    private static CancellationToken Cancelamento => TestContext.Current.CancellationToken;

    // CA-E05-14.
    [Fact]
    public async Task O_cadastro_de_empresa_grava_encerra_com_0_e_nao_inicia_o_servidor()
    {
        string cnpj = NovoCnpj();

        Execucao execucao = await ExecutarAsync(
            api.Chave, "identidade", "cadastrar-empresa", "--cnpj", cnpj, "--razao-social", "Empresa do Processo Ltda");

        Empresa empresa = Assert.IsType<Empresa>(await EmpresaAsync(cnpj));
        Assert.Equal(0, execucao.Codigo);
        Assert.Equal($"Empresa cadastrada. Id: {empresa.Id}.", execucao.Saida.Trim());
        Assert.Equal(string.Empty, execucao.Erros.Trim());
        AssertSemServidor(execucao);
        Assert.DoesNotContain("Executed DbCommand", execucao.Saida, StringComparison.Ordinal); // D12: logs a partir de Warning.
    }

    // CA-E05-15.
    [Theory]
    [InlineData("comando desconhecido", "Comando não reconhecido.")]
    [InlineData("argumento desconhecido", "Argumento não reconhecido: --x.")]
    [InlineData("razão social sem valor", "O argumento --razao-social precisa de um valor.")]
    [InlineData("razão social ausente", "A razão social é obrigatória.")]
    public async Task O_comando_com_argumentos_invalidos_ou_desconhecidos_encerra_com_falha_sem_gravar(string caso, string motivo)
    {
        string cnpj = NovoCnpj();
        string[] argumentos = caso switch
        {
            "comando desconhecido" => ["identidade", "inexistente", "--cnpj", cnpj, "--razao-social", "Empresa Ltda"],
            "argumento desconhecido" => ["identidade", "cadastrar-empresa", "--cnpj", cnpj, "--razao-social", "Empresa Ltda", "--x", "1"],
            "razão social sem valor" => ["identidade", "cadastrar-empresa", "--cnpj", cnpj, "--razao-social"],
            _ => ["identidade", "cadastrar-empresa", "--cnpj", cnpj],
        };

        Execucao execucao = await ExecutarAsync(api.Chave, argumentos);

        Assert.NotEqual(0, execucao.Codigo);
        Assert.Contains(motivo, execucao.Erros, StringComparison.Ordinal);
        Assert.Null(await EmpresaAsync(cnpj));
        AssertSemServidor(execucao);
    }

    // D11: o comando confere a mesma configuração do servidor (ADR 0005, seção 5; CA-E05-12).
    [Fact]
    public async Task Sem_a_chave_o_comando_encerra_com_2_sem_gravar()
    {
        string cnpj = NovoCnpj();

        Execucao execucao = await ExecutarAsync(
            chave: null, "identidade", "cadastrar-empresa", "--cnpj", cnpj, "--razao-social", "Empresa Ltda");

        Assert.Equal(2, execucao.Codigo);
        Assert.Contains("A configuração Identidade:Token:Chave está ausente.", execucao.Erros, StringComparison.Ordinal);
        Assert.Null(await EmpresaAsync(cnpj));
        AssertSemServidor(execucao);
    }

    /// <summary>Executa a Api com os argumentos; chave null deixa a configuração sem a chave do token.</summary>
    private async Task<Execucao> ExecutarAsync(string? chave, params string[] argumentos)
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
        inicio.Environment["ConnectionStrings__Erp"] = api.Services.GetRequiredService<IConfiguration>().GetConnectionString("Erp");
        inicio.Environment["Identidade__Token__Emissor"] = ApiDeTeste.Emissor;
        inicio.Environment["Identidade__Token__Publico"] = ApiDeTeste.Publico;
        inicio.Environment["Identidade__Token__Chave"] = chave; // null remove a variável herdada, se houver.

        using Process processo = Process.Start(inicio)!;
        processo.StandardInput.Close();
        Task<string> saida = processo.StandardOutput.ReadToEndAsync(Cancelamento);
        Task<string> erros = processo.StandardError.ReadToEndAsync(Cancelamento);

        using var limite = CancellationTokenSource.CreateLinkedTokenSource(Cancelamento);
        limite.CancelAfter(_prazo);
        try
        {
            await processo.WaitForExitAsync(limite.Token);
        }
        catch (OperationCanceledException) when (!Cancelamento.IsCancellationRequested)
        {
            processo.Kill(entireProcessTree: true);
            Assert.Fail($"O processo não terminou em {_prazo.TotalSeconds} segundos: o servidor HTTP pode ter sido iniciado.");
        }

        return new Execucao(processo.ExitCode, await saida, await erros);
    }

    private static void AssertSemServidor(Execucao execucao)
    {
        // A prova principal é o processo ter terminado sozinho (ExecutarAsync); esta é a conferência da saída.
        Assert.DoesNotContain("Now listening on", execucao.Saida + execucao.Erros, StringComparison.Ordinal);
    }

    // Leitura num escopo novo: o resultado vem do banco gravado pelo outro processo.
    private async Task<Empresa?> EmpresaAsync(string cnpj)
    {
        await using AsyncServiceScope escopo = api.Services.CreateAsyncScope();
        return await escopo.ServiceProvider.GetRequiredService<IEmpresaRepository>()
            .ObterPorCnpjAsync(Cnpj.Criar(cnpj).Value, Cancelamento);
    }

    private static string NovoCnpj() => RandomNumberGenerator.GetString("0123456789", 14);

    private sealed record Execucao(int Codigo, string Saida, string Erros);
}
