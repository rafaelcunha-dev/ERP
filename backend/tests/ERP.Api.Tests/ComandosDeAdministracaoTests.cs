using System.Security.Cryptography;
using ERP.Api.Identidade;
using ERP.Identidade.Application;
using ERP.Identidade.Domain;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Api.Tests;

/// <summary>
/// Comando de administração em memória, pelo DI real da Api (RF-ID-04 e RN-ID-14; D11 a D14 da atividade 5.8). Pela D2, comprova
/// que cada comando chega ao seu caso de uso e leva a mensagem ao terminal; as regras já estão testadas na Application. Os testes
/// técnicos, sem Trait, cobrem a leitura dos argumentos, a senha sem terminal e o erro inesperado.
/// </summary>
public class ComandosDeAdministracaoTests(ApiDeTeste api)
{
    private const string SenhaNova = "ponte azul janela verde";
    private const string SenhaComoArgumento = "segredo como argumento";

    private static CancellationToken Cancelamento => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("CA", "CA-ID-81")]
    public async Task O_cadastro_de_empresa_grava_a_empresa_ativa_e_exibe_o_id()
    {
        string cnpj = NovoCnpj();
        var terminal = new TerminalDeTeste();

        int codigo = await ExecutarAsync(terminal, "identidade", "cadastrar-empresa", "--cnpj", cnpj, "--razao-social", "Empresa Nova Ltda");

        Empresa empresa = Assert.IsType<Empresa>(await EmpresaAsync(cnpj));
        Assert.Equal(ComandosDeAdministracao.Sucesso, codigo);
        Assert.Equal(SituacaoEmpresa.Ativa, empresa.Situacao);
        Assert.Equal([$"Empresa cadastrada. Id: {empresa.Id}."], terminal.Saida);
        Assert.Empty(terminal.Erros);
    }

    [Fact]
    [Trait("CA", "CA-ID-82")]
    public async Task O_cadastro_de_empresa_com_o_CNPJ_ja_cadastrado_com_mascara_e_recusado_sem_gravar()
    {
        (Empresa existente, _) = await api.CadastrarAsync(cancellationToken: Cancelamento);
        var terminal = new TerminalDeTeste();

        int codigo = await ExecutarAsync(
            terminal, "identidade", "cadastrar-empresa", "--cnpj", ComMascara(existente.Cnpj.Numero), "--razao-social", "Outra Razão Ltda");

        AssertRecusado(codigo, terminal, "O CNPJ já está cadastrado.");
        Assert.Equal(existente.RazaoSocial, (await EmpresaAsync(existente.Cnpj.Numero))!.RazaoSocial);
    }

    [Fact]
    [Trait("CA", "CA-ID-84")]
    public async Task O_cadastro_de_usuario_com_empresa_inexistente_e_recusado_sem_gravar()
    {
        string email = NovoEmail();
        var terminal = new TerminalDeTeste(SenhaNova, SenhaNova);

        int codigo = await ExecutarAsync(
            terminal, "identidade", "cadastrar-usuario", "--cnpj", NovoCnpj(), "--nome", "Ana Souza", "--email", email);

        AssertRecusado(codigo, terminal, "A empresa não foi encontrada.");
        Assert.Null(await UsuarioAsync(email));
    }

    [Theory]
    [Trait("CA", "CA-ID-85")]
    [InlineData("bloquear-usuario")]
    [InlineData("desbloquear-usuario")]
    [InlineData("redefinir-senha")]
    public async Task O_comando_com_usuario_inexistente_e_recusado(string comando)
    {
        var terminal = new TerminalDeTeste(SenhaNova, SenhaNova);

        int codigo = await ExecutarAsync(terminal, "identidade", comando, "--email", NovoEmail());

        AssertRecusado(codigo, terminal, "O usuário não foi encontrado.");
    }

    [Fact]
    [Trait("CA", "CA-ID-86")]
    public async Task O_cadastro_de_usuario_com_a_senha_confirmada_grava_o_usuario_sem_mostrar_a_senha()
    {
        (Empresa empresa, _) = await api.CadastrarAsync(cancellationToken: Cancelamento);
        string email = NovoEmail();
        var terminal = new TerminalDeTeste(SenhaNova, SenhaNova);

        int codigo = await ExecutarAsync(
            terminal, "identidade", "cadastrar-usuario", "--cnpj", empresa.Cnpj.Numero, "--nome", "Ana Souza", "--email", email);

        Usuario usuario = Assert.IsType<Usuario>(await UsuarioAsync(email));
        Assert.Equal(ComandosDeAdministracao.Sucesso, codigo);
        Assert.Equal(empresa.Id, usuario.EmpresaId);
        Assert.Equal(SituacaoUsuario.Ativo, usuario.Situacao);
        Assert.Equal(["Senha: ", "Confirme a senha: "], terminal.Perguntas);
        Assert.Equal(["Usuário cadastrado."], terminal.Saida);
        Assert.DoesNotContain(SenhaNova, terminal.TudoQueApareceu, StringComparison.Ordinal);
    }

    [Fact]
    [Trait("CA", "CA-ID-87")]
    public async Task O_cadastro_de_usuario_com_a_confirmacao_diferente_e_recusado_sem_gravar()
    {
        (Empresa empresa, _) = await api.CadastrarAsync(cancellationToken: Cancelamento);
        string email = NovoEmail();
        var terminal = new TerminalDeTeste(SenhaNova, "ponte azul janela verdi");

        int codigo = await ExecutarAsync(
            terminal, "identidade", "cadastrar-usuario", "--cnpj", empresa.Cnpj.Numero, "--nome", "Ana Souza", "--email", email);

        AssertRecusado(codigo, terminal, "As senhas não conferem.");
        Assert.Null(await UsuarioAsync(email));
    }

    [Theory]
    [Trait("CA", "CA-ID-88")]
    [InlineData("cadastrar-usuario", false)]
    [InlineData("cadastrar-usuario", true)]
    [InlineData("redefinir-senha", false)]
    [InlineData("redefinir-senha", true)]
    public async Task A_senha_como_argumento_e_recusada_sem_gravar_e_sem_aparecer(string comando, bool comIgual)
    {
        (Empresa empresa, Usuario existente) = await api.CadastrarAsync(cancellationToken: Cancelamento);
        string email = comando == "cadastrar-usuario" ? NovoEmail() : existente.Email;
        string[] senha = comIgual ? [$"--senha={SenhaComoArgumento}"] : ["--senha", SenhaComoArgumento];
        string[] dados = comando == "cadastrar-usuario"
            ? ["--cnpj", empresa.Cnpj.Numero, "--nome", "Ana Souza", "--email", email]
            : ["--email", email];
        var terminal = new TerminalDeTeste(SenhaNova, SenhaNova);

        int codigo = await ExecutarAsync(terminal, ["identidade", comando, .. dados, .. senha]);

        AssertRecusado(codigo, terminal, "A senha não é aceita como argumento; ela é pedida no terminal.");
        Assert.Empty(terminal.Perguntas);
        Assert.DoesNotContain(SenhaComoArgumento, terminal.TudoQueApareceu, StringComparison.Ordinal);
        Usuario? gravado = await UsuarioAsync(email);
        if (comando == "cadastrar-usuario")
        {
            Assert.Null(gravado);
        }
        else
        {
            Assert.Equal(existente.HashDaSenha, gravado!.HashDaSenha);
        }
    }

    [Fact]
    public async Task Suspensao_reativacao_e_cancelamento_chegam_aos_casos_de_uso()
    {
        (Empresa empresa, _) = await api.CadastrarAsync(cancellationToken: Cancelamento);
        string cnpj = empresa.Cnpj.Numero;

        await AssertAceitoAsync("Empresa suspensa.", "identidade", "suspender-empresa", "--cnpj", cnpj);
        Assert.Equal(SituacaoEmpresa.Suspensa, (await EmpresaAsync(cnpj))!.Situacao);

        await AssertAceitoAsync("Empresa reativada.", "identidade", "reativar-empresa", "--cnpj", cnpj);
        Assert.Equal(SituacaoEmpresa.Ativa, (await EmpresaAsync(cnpj))!.Situacao);

        await AssertAceitoAsync("Empresa cancelada.", "identidade", "cancelar-empresa", "--cnpj", cnpj);
        Assert.Equal(SituacaoEmpresa.Cancelada, (await EmpresaAsync(cnpj))!.Situacao);
    }

    [Fact]
    public async Task Bloqueio_e_desbloqueio_chegam_aos_casos_de_uso()
    {
        (_, Usuario usuario) = await api.CadastrarAsync(cancellationToken: Cancelamento);

        await AssertAceitoAsync("Usuário bloqueado.", "identidade", "bloquear-usuario", "--email", usuario.Email);
        Assert.Equal(SituacaoUsuario.Bloqueado, (await UsuarioAsync(usuario.Email))!.Situacao);

        await AssertAceitoAsync("Usuário desbloqueado.", "identidade", "desbloquear-usuario", "--email", usuario.Email);
        Assert.Equal(SituacaoUsuario.Ativo, (await UsuarioAsync(usuario.Email))!.Situacao);
    }

    [Fact]
    public async Task A_redefinicao_de_senha_chega_ao_caso_de_uso_sem_mostrar_a_senha()
    {
        (_, Usuario usuario) = await api.CadastrarAsync(cancellationToken: Cancelamento);
        var terminal = new TerminalDeTeste(SenhaNova, SenhaNova);

        int codigo = await ExecutarAsync(terminal, "identidade", "redefinir-senha", "--email", usuario.Email);

        Assert.Equal(ComandosDeAdministracao.Sucesso, codigo);
        Assert.Equal(["Senha redefinida. As sessões do usuário foram encerradas."], terminal.Saida);
        Assert.NotEqual(usuario.HashDaSenha, (await UsuarioAsync(usuario.Email))!.HashDaSenha);
        Assert.DoesNotContain(SenhaNova, terminal.TudoQueApareceu, StringComparison.Ordinal);
    }

    // D7 da atividade 5.9: a configuração pela linha de comando (chave=valor, /chave e --chave) abre o servidor; um primeiro
    // argumento sem hífen, sem barra e sem "=" é comando, também com erro de digitação no grupo (D12 da atividade 5.8).
    [Theory]
    [InlineData(false, "urls=http://localhost:5000")]
    [InlineData(false, "/urls=http://localhost:5000")]
    [InlineData(false, "/urls", "http://localhost:5000")]
    [InlineData(false, "--urls=http://localhost:5000")]
    [InlineData(false, "--urls", "http://localhost:5000")]
    [InlineData(false)]
    [InlineData(true, "identidade", "cadastrar-empresa")]
    [InlineData(true, "identidad", "cadastrar-empresa")]
    public void O_modo_comando_nao_confunde_a_configuracao_da_linha_de_comando(bool comando, params string[] argumentos) =>
        Assert.Equal(comando, ComandosDeAdministracao.Reconhece(argumentos));

    [Theory]
    [InlineData("identidade")]
    [InlineData("identidade", "inexistente")]
    [InlineData("identidad", "cadastrar-empresa")]
    public async Task Comando_desconhecido_e_recusado(params string[] argumentos)
    {
        var terminal = new TerminalDeTeste();

        int codigo = await ExecutarAsync(terminal, argumentos);

        Assert.Equal(ComandosDeAdministracao.Recusa, codigo);
        Assert.Equal("Comando não reconhecido.", terminal.Erros[0]);
        Assert.Empty(terminal.Saida);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Argumento_desconhecido_e_recusado_sem_mostrar_o_valor(bool comIgual)
    {
        string cnpj = NovoCnpj();
        string[] desconhecido = comIgual ? ["--x=valor-secreto"] : ["--x", "valor-secreto"];
        var terminal = new TerminalDeTeste();

        int codigo = await ExecutarAsync(
            terminal, ["identidade", "cadastrar-empresa", "--cnpj", cnpj, "--razao-social", "Empresa Ltda", .. desconhecido]);

        AssertRecusado(codigo, terminal, "Argumento não reconhecido: --x.");
        Assert.DoesNotContain("valor-secreto", terminal.TudoQueApareceu, StringComparison.Ordinal);
        Assert.Null(await EmpresaAsync(cnpj));
    }

    [Fact]
    public async Task Argumento_sem_valor_e_recusado()
    {
        var terminal = new TerminalDeTeste();

        int codigo = await ExecutarAsync(terminal, "identidade", "suspender-empresa", "--cnpj");

        AssertRecusado(codigo, terminal, "O argumento --cnpj precisa de um valor.");
    }

    [Fact]
    public async Task Argumento_repetido_e_recusado_sem_mostrar_os_valores()
    {
        var terminal = new TerminalDeTeste();

        int codigo = await ExecutarAsync(
            terminal, "identidade", "suspender-empresa", "--cnpj", "11111111111111", "--cnpj=22222222222222");

        AssertRecusado(codigo, terminal, "O argumento --cnpj foi informado mais de uma vez.");
        Assert.DoesNotContain("1111", terminal.TudoQueApareceu, StringComparison.Ordinal);
        Assert.DoesNotContain("2222", terminal.TudoQueApareceu, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Valor_solto_e_recusado_sem_ser_mostrado()
    {
        var terminal = new TerminalDeTeste();

        int codigo = await ExecutarAsync(terminal, "identidade", "bloquear-usuario", "--email", NovoEmail(), "valor-solto");

        AssertRecusado(codigo, terminal, "Há um valor sem argumento.");
        Assert.DoesNotContain("valor-solto", terminal.TudoQueApareceu, StringComparison.Ordinal);
    }

    // D12: o argumento ausente vai como null ao caso de uso, que dá a mensagem da regra.
    [Fact]
    public async Task Argumento_obrigatorio_ausente_recebe_a_mensagem_da_regra()
    {
        var terminal = new TerminalDeTeste();

        int codigo = await ExecutarAsync(terminal, "identidade", "suspender-empresa");

        AssertRecusado(codigo, terminal, "O CNPJ é obrigatório.");
    }

    [Theory]
    [InlineData("cadastrar-usuario")]
    [InlineData("redefinir-senha")]
    public async Task Sem_terminal_interativo_a_senha_nao_e_pedida_e_nada_e_gravado(string comando)
    {
        (Empresa empresa, Usuario existente) = await api.CadastrarAsync(cancellationToken: Cancelamento);
        string email = comando == "cadastrar-usuario" ? NovoEmail() : existente.Email;
        string[] dados = comando == "cadastrar-usuario"
            ? ["--cnpj", empresa.Cnpj.Numero, "--nome", "Ana Souza", "--email", email]
            : ["--email", email];
        var terminal = new TerminalDeTeste(SenhaNova, SenhaNova) { Interativo = false };

        int codigo = await ExecutarAsync(terminal, ["identidade", comando, .. dados]);

        AssertRecusado(codigo, terminal, "A senha precisa ser digitada num terminal.");
        Assert.Empty(terminal.Perguntas);
        Usuario? gravado = await UsuarioAsync(email);
        if (comando == "cadastrar-usuario")
        {
            Assert.Null(gravado);
        }
        else
        {
            Assert.Equal(existente.HashDaSenha, gravado!.HashDaSenha);
        }
    }

    // D14: a exceção é capturada, com a mensagem de origem e o código 2.
    [Fact]
    public async Task Erro_inesperado_exibe_a_mensagem_de_origem_com_o_codigo_2()
    {
        await using var apiComFalha = api.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.AddScoped<IEmpresaRepository, EmpresaRepositoryQueFalha>()));
        var terminal = new TerminalDeTeste();

        int codigo = await ComandosDeAdministracao.ExecutarAsync(
            apiComFalha.Services,
            ["identidade", "cadastrar-empresa", "--cnpj", NovoCnpj(), "--razao-social", "Empresa Ltda"],
            terminal,
            Cancelamento);

        Assert.Equal(ComandosDeAdministracao.Erro, codigo);
        Assert.Equal([$"Erro inesperado: {EmpresaRepositoryQueFalha.Mensagem}"], terminal.Erros);
        Assert.Empty(terminal.Saida);
    }

    private Task<int> ExecutarAsync(TerminalDeTeste terminal, params string[] argumentos) =>
        ComandosDeAdministracao.ExecutarAsync(api.Services, argumentos, terminal, Cancelamento);

    private async Task AssertAceitoAsync(string mensagem, params string[] argumentos)
    {
        var terminal = new TerminalDeTeste();

        int codigo = await ExecutarAsync(terminal, argumentos);

        Assert.Equal(ComandosDeAdministracao.Sucesso, codigo);
        Assert.Equal([mensagem], terminal.Saida);
        Assert.Empty(terminal.Erros);
    }

    private static void AssertRecusado(int codigo, TerminalDeTeste terminal, string mensagem)
    {
        Assert.Equal(ComandosDeAdministracao.Recusa, codigo);
        Assert.Equal([mensagem], terminal.Erros);
        Assert.Empty(terminal.Saida);
    }

    // Leitura num escopo novo: o resultado vem do banco, e não de uma entidade já rastreada.
    private async Task<T> LerAsync<T>(Func<IServiceProvider, Task<T>> leitura)
    {
        await using AsyncServiceScope escopo = api.Services.CreateAsyncScope();
        return await leitura(escopo.ServiceProvider);
    }

    private Task<Empresa?> EmpresaAsync(string cnpj) => LerAsync(servicos =>
        servicos.GetRequiredService<IEmpresaRepository>().ObterPorCnpjAsync(Cnpj.Criar(cnpj).Value, Cancelamento));

    private Task<Usuario?> UsuarioAsync(string email) => LerAsync(servicos =>
        servicos.GetRequiredService<IUsuarioRepository>().ObterPorEmailAsync(Usuario.NormalizarEmail(email)!, Cancelamento));

    // CNPJ e e-mail novos: o banco de teste é compartilhado pelas classes de teste da Api.
    private static string NovoCnpj() => RandomNumberGenerator.GetString("0123456789", 14);

    private static string NovoEmail() => $"{Guid.CreateVersion7():N}@teste.com";

    private static string ComMascara(string cnpj) => $"{cnpj[..2]}.{cnpj[2..5]}.{cnpj[5..8]}/{cnpj[8..12]}-{cnpj[12..]}";

    /// <summary>Repositório que falha em toda chamada, para o erro inesperado (D14).</summary>
    private sealed class EmpresaRepositoryQueFalha : IEmpresaRepository
    {
        public const string Mensagem = "Falha simulada no banco.";

        public Task<Empresa?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken) => throw new InvalidOperationException(Mensagem);

        public Task<Empresa?> ObterPorCnpjAsync(Cnpj cnpj, CancellationToken cancellationToken) =>
            throw new InvalidOperationException(Mensagem);

        public void Adicionar(Empresa empresa) => throw new InvalidOperationException(Mensagem);
    }
}
