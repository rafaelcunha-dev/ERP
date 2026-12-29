using ERP.Identidade.Domain;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ERP.Identidade.Infrastructure.Tests;

/// <summary>
/// Empresa e usuário no banco (D3 da atividade 5.5): gravação sem perda e recusas do índice único e da FK. As mensagens dos
/// critérios saem do comando de cadastro, na 5.8, que consulta antes de gravar e tem o índice como última garantia.
/// </summary>
public class EmpresasEUsuariosTests(BancoDeTeste banco)
{
    private const int IndiceUnicoViolado = 2601;
    private const int ChaveEstrangeiraViolada = 547;

    private static CancellationToken Cancelamento => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Empresa_e_usuario_sao_gravados_e_lidos_sem_perda()
    {
        string cnpj = BancoDeTeste.NovoCnpj();
        string email = BancoDeTeste.NovoEmail();
        Empresa empresa = NovaEmpresa(ComMascara(cnpj));
        Assert.True(empresa.Suspender().IsSuccess);
        Usuario usuario = NovoUsuario(empresa, email);
        Assert.True(usuario.Bloquear().IsSuccess);
        await GravarAsync(empresa, usuario);

        await using var contexto = banco.CriarContexto();
        Empresa empresaLida = await contexto.Empresas.SingleAsync(e => e.Id == empresa.Id, Cancelamento);
        Usuario usuarioLido = await contexto.Usuarios.SingleAsync(u => u.Id == usuario.Id, Cancelamento);

        Assert.Equal(cnpj, empresaLida.Cnpj.Numero);
        Assert.Equal("Empresa de Teste", empresaLida.RazaoSocial);
        Assert.Equal(SituacaoEmpresa.Suspensa, empresaLida.Situacao);
        Assert.Equal(empresa.Id, usuarioLido.EmpresaId);
        Assert.Equal("Usuário de Teste", usuarioLido.Nome);
        Assert.Equal(email, usuarioLido.Email);
        Assert.Equal("hash-da-senha", usuarioLido.HashDaSenha);
        Assert.Equal(SituacaoUsuario.Bloqueado, usuarioLido.Situacao);
    }

    [Fact]
    [Trait("CA", "CA-ID-09")]
    public async Task O_CNPJ_repetido_com_mascara_e_recusado_pelo_indice_unico()
    {
        string cnpj = BancoDeTeste.NovoCnpj();
        await GravarAsync(NovaEmpresa(cnpj));

        await AssertRecusadoAsync(IndiceUnicoViolado, NovaEmpresa(ComMascara(cnpj)));
    }

    [Fact]
    [Trait("CA", "CA-ID-10")]
    public async Task O_CNPJ_de_uma_empresa_cancelada_tambem_e_recusado()
    {
        string cnpj = BancoDeTeste.NovoCnpj();
        Empresa cancelada = NovaEmpresa(cnpj);
        Assert.True(cancelada.Cancelar().IsSuccess);
        await GravarAsync(cancelada);

        await AssertRecusadoAsync(IndiceUnicoViolado, NovaEmpresa(cnpj));
    }

    [Fact]
    [Trait("CA", "CA-ID-31")]
    public async Task O_e_mail_repetido_na_mesma_empresa_e_recusado()
    {
        string email = BancoDeTeste.NovoEmail();
        Empresa empresa = NovaEmpresa(BancoDeTeste.NovoCnpj());
        await GravarAsync(empresa, NovoUsuario(empresa, email));

        await AssertRecusadoAsync(IndiceUnicoViolado, NovoUsuario(empresa, email));
    }

    [Fact]
    [Trait("CA", "CA-ID-32")]
    public async Task O_e_mail_com_outra_caixa_em_outra_empresa_e_recusado()
    {
        string email = BancoDeTeste.NovoEmail();
        Empresa empresaA = NovaEmpresa(BancoDeTeste.NovoCnpj());
        Empresa empresaB = NovaEmpresa(BancoDeTeste.NovoCnpj());
        await GravarAsync(empresaA, empresaB, NovoUsuario(empresaA, email));

        await AssertRecusadoAsync(IndiceUnicoViolado, NovoUsuario(empresaB, email.ToUpperInvariant()));
    }

    [Fact]
    [Trait("CA", "CA-ID-33")]
    public async Task O_e_mail_de_um_usuario_bloqueado_tambem_e_recusado()
    {
        string email = BancoDeTeste.NovoEmail();
        Empresa empresa = NovaEmpresa(BancoDeTeste.NovoCnpj());
        Usuario bloqueado = NovoUsuario(empresa, email);
        Assert.True(bloqueado.Bloquear().IsSuccess);
        await GravarAsync(empresa, bloqueado);

        await AssertRecusadoAsync(IndiceUnicoViolado, NovoUsuario(empresa, email));
    }

    [Fact]
    [Trait("CA", "CA-ID-35")]
    public async Task O_usuario_de_uma_empresa_que_nao_existe_no_banco_e_recusado_pela_FK()
    {
        Empresa nuncaGravada = NovaEmpresa(BancoDeTeste.NovoCnpj());

        await AssertRecusadoAsync(ChaveEstrangeiraViolada, NovoUsuario(nuncaGravada, BancoDeTeste.NovoEmail()));
    }

    private static Empresa NovaEmpresa(string cnpj) => Empresa.Cadastrar(cnpj, "Empresa de Teste").Value;

    private static Usuario NovoUsuario(Empresa empresa, string email) =>
        Usuario.Cadastrar(empresa, "Usuário de Teste", email, "hash-da-senha").Value;

    // "12345678000195" -> "12.345.678/0001-95"
    private static string ComMascara(string cnpj) => $"{cnpj[..2]}.{cnpj[2..5]}.{cnpj[5..8]}/{cnpj[8..12]}-{cnpj[12..]}";

    private async Task GravarAsync(params object[] entidades)
    {
        await using var contexto = banco.CriarContexto();
        contexto.AddRange(entidades);
        await contexto.SaveChangesAsync(Cancelamento);
    }

    private async Task AssertRecusadoAsync(int erroDoSqlServer, object entidade)
    {
        DbUpdateException recusa = await Assert.ThrowsAsync<DbUpdateException>(() => GravarAsync(entidade));
        Assert.Equal(erroDoSqlServer, Assert.IsType<SqlException>(recusa.InnerException).Number);
    }
}
