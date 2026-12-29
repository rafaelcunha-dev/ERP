using ERP.Identidade.Application;
using ERP.Identidade.Domain;
using ERP.Identidade.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;

namespace ERP.Identidade.Infrastructure.Tests;

/// <summary>Repositórios no banco de teste (proposta 4 da atividade 5.6 e D5, D7 e D8 da atividade 5.8): e-mail sem diferença de caixa pela collation (parte de banco do CA-ID-46), empresa pelo Id e pelo CNPJ, sessões em vigor do usuário, e empresa, usuário e sessão gravados pela unidade de trabalho. Testes técnicos, sem Trait.</summary>
public class RepositoriosTests(BancoDeTeste banco)
{
    private static CancellationToken Cancelamento => TestContext.Current.CancellationToken;

    [Fact]
    public async Task O_usuario_e_achado_pelo_email_sem_diferenca_de_maiusculas()
    {
        (_, Usuario usuario) = await GravarAsync();

        await using var contexto = banco.CriarContexto();
        Usuario? achado = await new UsuarioRepository(contexto).ObterPorEmailAsync(usuario.Email.ToUpperInvariant(), Cancelamento);

        Assert.Equal(usuario.Id, achado?.Id);
    }

    [Fact]
    public async Task O_email_inexistente_nao_acha_usuario()
    {
        await using var contexto = banco.CriarContexto();

        Assert.Null(await new UsuarioRepository(contexto).ObterPorEmailAsync(BancoDeTeste.NovoEmail(), Cancelamento));
    }

    [Fact]
    public async Task O_usuario_e_achado_pelo_id()
    {
        (_, Usuario usuario) = await GravarAsync();

        await using var contexto = banco.CriarContexto();
        Usuario? achado = await new UsuarioRepository(contexto).ObterPorIdAsync(usuario.Id, Cancelamento);

        Assert.Equal(usuario.Email, achado?.Email);
    }

    [Fact]
    public async Task O_usuario_adicionado_e_gravado_pela_unidade_de_trabalho()
    {
        (Empresa empresa, _) = await GravarAsync();
        Usuario usuario = Usuario.Cadastrar(empresa, "Usuário Novo", BancoDeTeste.NovoEmail(), "hash-da-senha").Value;
        await using (var contexto = banco.CriarContexto())
        {
            new UsuarioRepository(contexto).Adicionar(usuario);
            await ((IUnitOfWork)contexto).SaveChangesAsync(Cancelamento);
        }

        await using var releitura = banco.CriarContexto();

        Assert.Equal(empresa.Id, (await releitura.Usuarios.SingleAsync(u => u.Id == usuario.Id, Cancelamento)).EmpresaId);
    }

    // D8: só as sessões que ainda renovam; a de 12 horas exatas já venceu (RN-ID-11).
    [Fact]
    public async Task As_sessoes_em_vigor_do_usuario_nao_incluem_as_encerradas_as_vencidas_nem_as_de_outro_usuario()
    {
        (Empresa empresa, Usuario usuario) = await GravarAsync();
        Usuario outro = Usuario.Cadastrar(empresa, "Outro Usuário", BancoDeTeste.NovoEmail(), "hash-da-senha").Value;
        DateTimeOffset agora = DateTimeOffset.UtcNow;
        Sessao emVigor = Sessao.Abrir(usuario, NovoHash(), agora.AddHours(-11));
        Sessao vencida = Sessao.Abrir(usuario, NovoHash(), agora.AddHours(-12));
        Sessao encerrada = Sessao.Abrir(usuario, NovoHash(), agora);
        encerrada.Encerrar();
        Sessao deOutro = Sessao.Abrir(outro, NovoHash(), agora);
        await using (var contexto = banco.CriarContexto())
        {
            contexto.AddRange(outro, emVigor, vencida, encerrada, deOutro);
            await contexto.SaveChangesAsync(Cancelamento);
        }

        await using var leitura = banco.CriarContexto();
        IReadOnlyList<Sessao> sessoes =
            await new SessaoRepository(leitura).ListarEmVigorDoUsuarioAsync(usuario.Id, agora, Cancelamento);

        Assert.Equal(emVigor.Id, Assert.Single(sessoes).Id);
    }

    [Fact]
    public async Task A_empresa_e_achada_pelo_id()
    {
        (Empresa empresa, _) = await GravarAsync();

        await using var contexto = banco.CriarContexto();
        Empresa? achada = await new EmpresaRepository(contexto).ObterPorIdAsync(empresa.Id, Cancelamento);

        Assert.Equal(empresa.RazaoSocial, achada?.RazaoSocial);
    }

    [Fact]
    public async Task A_empresa_e_achada_pelo_cnpj()
    {
        (Empresa empresa, _) = await GravarAsync();

        await using var contexto = banco.CriarContexto();
        Empresa? achada = await new EmpresaRepository(contexto).ObterPorCnpjAsync(empresa.Cnpj, Cancelamento);

        Assert.Equal(empresa.Id, achada?.Id);
    }

    [Fact]
    public async Task O_cnpj_nao_cadastrado_nao_acha_empresa()
    {
        Cnpj cnpj = Cnpj.Criar(BancoDeTeste.NovoCnpj()).Value;
        await using var contexto = banco.CriarContexto();

        Assert.Null(await new EmpresaRepository(contexto).ObterPorCnpjAsync(cnpj, Cancelamento));
    }

    [Fact]
    public async Task A_empresa_adicionada_e_gravada_pela_unidade_de_trabalho()
    {
        Empresa empresa = Empresa.Cadastrar(BancoDeTeste.NovoCnpj(), "Empresa de Teste").Value;
        await using (var contexto = banco.CriarContexto())
        {
            new EmpresaRepository(contexto).Adicionar(empresa);
            await ((IUnitOfWork)contexto).SaveChangesAsync(Cancelamento);
        }

        await using var releitura = banco.CriarContexto();

        Assert.Equal(empresa.Cnpj, (await releitura.Empresas.SingleAsync(e => e.Id == empresa.Id, Cancelamento)).Cnpj);
    }

    [Fact]
    public async Task A_sessao_adicionada_e_gravada_pela_unidade_de_trabalho()
    {
        (_, Usuario usuario) = await GravarAsync();
        Sessao sessao = Sessao.Abrir(usuario, "hash-do-token", DateTimeOffset.UtcNow);
        await using (var contexto = banco.CriarContexto())
        {
            new SessaoRepository(contexto).Adicionar(sessao);
            await ((IUnitOfWork)contexto).SaveChangesAsync(Cancelamento);
        }

        await using var releitura = banco.CriarContexto();

        Assert.Equal("hash-do-token", (await releitura.Sessoes.SingleAsync(s => s.Id == sessao.Id, Cancelamento)).HashDoTokenVigente);
    }

    // D16: a unidade de trabalho troca a exceção do EF Core pela da Application, com a original dentro.
    [Fact]
    public async Task A_gravacao_de_uma_sessao_alterada_por_outro_contexto_lanca_o_conflito_da_Application()
    {
        (_, Usuario usuario) = await GravarAsync();
        Sessao sessao = Sessao.Abrir(usuario, Guid.CreateVersion7().ToString("N"), DateTimeOffset.UtcNow);
        await using (var contexto = banco.CriarContexto())
        {
            contexto.Add(sessao);
            await contexto.SaveChangesAsync(Cancelamento);
        }

        await using var primeiro = banco.CriarContexto();
        await using var segundo = banco.CriarContexto();
        (await primeiro.Sessoes.SingleAsync(s => s.Id == sessao.Id, Cancelamento)).Encerrar();
        (await segundo.Sessoes.SingleAsync(s => s.Id == sessao.Id, Cancelamento)).Encerrar();
        await primeiro.SaveChangesAsync(Cancelamento);

        ConflitoDeGravacaoException conflito = await Assert.ThrowsAsync<ConflitoDeGravacaoException>(
            () => ((IUnitOfWork)segundo).SaveChangesAsync(Cancelamento));

        Assert.IsType<DbUpdateConcurrencyException>(conflito.InnerException);
        Assert.Empty(segundo.ChangeTracker.Entries());
    }

    private async Task<(Empresa, Usuario)> GravarAsync()
    {
        Empresa empresa = Empresa.Cadastrar(BancoDeTeste.NovoCnpj(), "Empresa de Teste").Value;
        Usuario usuario = Usuario.Cadastrar(empresa, "Usuário de Teste", BancoDeTeste.NovoEmail(), "hash-da-senha").Value;
        await using var contexto = banco.CriarContexto();
        contexto.AddRange(empresa, usuario);
        await contexto.SaveChangesAsync(Cancelamento);
        return (empresa, usuario);
    }

    private static string NovoHash() => Guid.CreateVersion7().ToString("N");
}
