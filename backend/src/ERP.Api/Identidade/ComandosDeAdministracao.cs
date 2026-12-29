using ERP.Identidade.Application.Empresas;
using ERP.Identidade.Application.Usuarios;
using ERP.SharedKernel;
using Microsoft.Extensions.Options;

namespace ERP.Api.Identidade;

/// <summary>
/// Comandos de administração da Identidade, executados pela própria Api sem o servidor HTTP (RF-ID-04 e RN-ID-14; D9 da atividade
/// 5.1 e D11 a D14 da atividade 5.8). Ordem: configuração, argumentos, senha, caso de uso. Nenhuma mensagem mostra o valor de um
/// argumento, só o nome, para que uma senha digitada no lugar errado não apareça na saída.
/// </summary>
internal static class ComandosDeAdministracao
{
    public const int Sucesso = 0;

    /// <summary>Recusa do argumento ou da regra: o administrador corrige o comando.</summary>
    public const int Recusa = 1;

    /// <summary>Configuração inválida ou erro inesperado: não depende do comando digitado.</summary>
    public const int Erro = 2;

    private const string Grupo = "identidade";
    private const string ArgumentoDaSenha = "--senha";
    private const string Cnpj = "--cnpj";
    private const string Email = "--email";

    private static readonly Comando[] _comandos =
    [
        new("cadastrar-empresa", [Cnpj, "--razao-social"], PedeSenha: false, async (servicos, valores, _, cancellationToken) =>
        {
            Result<Guid> resultado = await servicos.GetRequiredService<CadastrarEmpresaHandler>().ExecutarAsync(
                new CadastrarEmpresaCommand(valores.GetValueOrDefault(Cnpj), valores.GetValueOrDefault("--razao-social")),
                cancellationToken);
            return new Resposta(resultado, resultado.IsSuccess ? $"Empresa cadastrada. Id: {resultado.Value}." : null);
        }),
        new("suspender-empresa", [Cnpj], PedeSenha: false, async (servicos, valores, _, cancellationToken) => new Resposta(
            await servicos.GetRequiredService<SuspenderEmpresaHandler>().ExecutarAsync(
                new SuspenderEmpresaCommand(valores.GetValueOrDefault(Cnpj)), cancellationToken),
            "Empresa suspensa.")),
        new("reativar-empresa", [Cnpj], PedeSenha: false, async (servicos, valores, _, cancellationToken) => new Resposta(
            await servicos.GetRequiredService<ReativarEmpresaHandler>().ExecutarAsync(
                new ReativarEmpresaCommand(valores.GetValueOrDefault(Cnpj)), cancellationToken),
            "Empresa reativada.")),
        new("cancelar-empresa", [Cnpj], PedeSenha: false, async (servicos, valores, _, cancellationToken) => new Resposta(
            await servicos.GetRequiredService<CancelarEmpresaHandler>().ExecutarAsync(
                new CancelarEmpresaCommand(valores.GetValueOrDefault(Cnpj)), cancellationToken),
            "Empresa cancelada.")),
        new("cadastrar-usuario", [Cnpj, "--nome", Email], PedeSenha: true, async (servicos, valores, senha, cancellationToken) => new Resposta(
            await servicos.GetRequiredService<CadastrarUsuarioHandler>().ExecutarAsync(
                new CadastrarUsuarioCommand(
                    valores.GetValueOrDefault(Cnpj), valores.GetValueOrDefault("--nome"), valores.GetValueOrDefault(Email), senha),
                cancellationToken),
            "Usuário cadastrado.")),
        new("bloquear-usuario", [Email], PedeSenha: false, async (servicos, valores, _, cancellationToken) => new Resposta(
            await servicos.GetRequiredService<BloquearUsuarioHandler>().ExecutarAsync(
                new BloquearUsuarioCommand(valores.GetValueOrDefault(Email)), cancellationToken),
            "Usuário bloqueado.")),
        new("desbloquear-usuario", [Email], PedeSenha: false, async (servicos, valores, _, cancellationToken) => new Resposta(
            await servicos.GetRequiredService<DesbloquearUsuarioHandler>().ExecutarAsync(
                new DesbloquearUsuarioCommand(valores.GetValueOrDefault(Email)), cancellationToken),
            "Usuário desbloqueado.")),
        new("redefinir-senha", [Email], PedeSenha: true, async (servicos, valores, senha, cancellationToken) => new Resposta(
            await servicos.GetRequiredService<RedefinirSenhaHandler>().ExecutarAsync(
                new RedefinirSenhaCommand(valores.GetValueOrDefault(Email), senha), cancellationToken),
            "Senha redefinida. As sessões do usuário foram encerradas.")),
    ];

    /// <summary>
    /// Modo comando quando o primeiro argumento não começa com hífen nem com barra e não tem "=" (D12; D7 da atividade 5.9): essas
    /// são as formas da configuração pela linha de comando (--chave, /chave e chave=valor), usadas pelo servidor e pelo
    /// WebApplicationFactory, e um erro de digitação no grupo é recusado como comando desconhecido, em vez de abrir o servidor.
    /// </summary>
    public static bool Reconhece(string[] args)
    {
        ArgumentNullException.ThrowIfNull(args);

        return args is [[not ('-' or '/'), ..] primeiro, ..] && !primeiro.Contains('=', StringComparison.Ordinal);
    }

    /// <summary>Executa o comando e devolve o código de saída: Sucesso, Recusa ou Erro.</summary>
    public static async Task<int> ExecutarAsync(
        IServiceProvider servicos, string[] args, ITerminal terminal, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(servicos);
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(terminal);

        try
        {
            // D11: a mesma conferência que o servidor faz ao iniciar, inclusive a da chave do token (ADR 0005, seção 5).
            servicos.GetRequiredService<IStartupValidator>().Validate();

            return await ExecutarComandoAsync(servicos, args, terminal, cancellationToken);
        }
        catch (OptionsValidationException excecao)
        {
            // As mensagens da validação dão o nome da configuração, sem o valor (CA-E05-12).
            foreach (string falha in excecao.Failures)
            {
                terminal.EscreverErro(falha);
            }

            return Erro;
        }
        catch (Exception excecao)
        {
            // D14: por exemplo, a recusa do índice único numa corrida (D6) ou o conflito de gravação na redefinição (D9). Cada caso
            // de uso grava uma vez só, então nada fica pela metade.
            terminal.EscreverErro($"Erro inesperado: {excecao.GetBaseException().Message}");
            return Erro;
        }
    }

    private static async Task<int> ExecutarComandoAsync(
        IServiceProvider servicos, string[] args, ITerminal terminal, CancellationToken cancellationToken)
    {
        Comando? comando = args is [Grupo, string nome, ..] ? Array.Find(_comandos, comando => comando.Nome == nome) : null;
        if (comando is null)
        {
            terminal.EscreverErro("Comando não reconhecido.");
            terminal.EscreverErro("Comandos disponíveis:");
            foreach (Comando disponivel in _comandos)
            {
                terminal.EscreverErro($"  {Grupo} {disponivel.Uso}");
            }

            return Recusa;
        }

        var valores = new Dictionary<string, string>(StringComparer.Ordinal);
        if (LerArgumentos(args[2..], comando.Argumentos, valores) is string recusa)
        {
            terminal.EscreverErro(recusa);
            return Recusa;
        }

        string? senha = null;
        if (comando.PedeSenha)
        {
            // D13: a senha só passa pelo teclado (RN-ID-14).
            if (!terminal.Interativo)
            {
                terminal.EscreverErro("A senha precisa ser digitada num terminal.");
                return Recusa;
            }

            senha = terminal.LerSenha("Senha: ");
            if (senha != terminal.LerSenha("Confirme a senha: "))
            {
                terminal.EscreverErro("As senhas não conferem."); // CA-ID-87
                return Recusa;
            }
        }

        await using AsyncServiceScope escopo = servicos.CreateAsyncScope();
        Resposta resposta = await comando.ExecutarAsync(escopo.ServiceProvider, valores, senha, cancellationToken);
        if (resposta.Resultado.IsFailure)
        {
            foreach (Error erro in resposta.Resultado.Errors)
            {
                terminal.EscreverErro(erro.Message);
            }

            return Recusa;
        }

        terminal.Escrever(resposta.MensagemDeSucesso!);
        return Sucesso;
    }

    /// <summary>
    /// Lê "--nome valor" e "--nome=valor" (D12); devolve a mensagem da primeira recusa, ou null. Um argumento ausente fica fora de
    /// valores e chega como null ao caso de uso, que dá a mensagem da regra.
    /// </summary>
    private static string? LerArgumentos(string[] args, string[] aceitos, Dictionary<string, string> valores)
    {
        for (int i = 0; i < args.Length; i++)
        {
            string atual = args[i];
            if (!atual.StartsWith("--", StringComparison.Ordinal))
            {
                return "Há um valor sem argumento.";
            }

            int igual = atual.IndexOf('=', StringComparison.Ordinal);
            string nome = igual < 0 ? atual : atual[..igual];
            if (nome == ArgumentoDaSenha)
            {
                return "A senha não é aceita como argumento; ela é pedida no terminal."; // CA-ID-88
            }

            if (!aceitos.Contains(nome))
            {
                return $"Argumento não reconhecido: {nome}.";
            }

            string? valor = igual >= 0
                ? atual[(igual + 1)..]
                : i + 1 < args.Length && !args[i + 1].StartsWith("--", StringComparison.Ordinal) ? args[++i] : null;
            if (valor is null)
            {
                return $"O argumento {nome} precisa de um valor.";
            }

            if (!valores.TryAdd(nome, valor))
            {
                return $"O argumento {nome} foi informado mais de uma vez.";
            }
        }

        return null;
    }

    private delegate Task<Resposta> Execucao(
        IServiceProvider servicos, IReadOnlyDictionary<string, string> valores, string? senha, CancellationToken cancellationToken);

    /// <summary>Um comando: nome, argumentos aceitos, se pede a senha no terminal e o caso de uso que executa.</summary>
    private sealed record Comando(string Nome, string[] Argumentos, bool PedeSenha, Execucao ExecutarAsync)
    {
        public string Uso =>
            $"{Nome} {string.Join(' ', Argumentos.Select(argumento => $"{argumento} <{argumento[2..]}>"))}"
            + (PedeSenha ? " (senha pedida no terminal)" : string.Empty);
    }

    /// <summary>Resultado do caso de uso e a mensagem exibida quando ele é aceito.</summary>
    private sealed record Resposta(Result Resultado, string? MensagemDeSucesso);
}
