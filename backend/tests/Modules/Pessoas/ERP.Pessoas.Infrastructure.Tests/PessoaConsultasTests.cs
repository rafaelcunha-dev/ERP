using ERP.Pessoas.Domain;
using ERP.Pessoas.Infrastructure.Persistence;
using ERP.Pessoas.Infrastructure.Persistence.Consultas;
using ERP.SharedKernel;

namespace ERP.Pessoas.Infrastructure.Tests;

/// <summary>Consultas da unicidade e do vendedor responsável no LocalDB (passo 6a da D12; grupos A e B da D4); restauração e vínculos guardados (D5 da atividade 6.6).</summary>
public class PessoaConsultasTests(BancoDeTeste banco)
{
    private static CancellationToken Cancelamento => TestContext.Current.CancellationToken;

    // E-mail (RN-07): outra pessoa não excluída da mesma empresa, sem diferença de caixa.

    [Fact]
    [Trait("CA", "CA-131")]
    public async Task O_email_de_outra_pessoa_esta_em_uso_sem_diferenca_de_caixa()
    {
        Guid empresa = await GravarEmEmpresaNovaAsync(NovaPessoa(email: "ana@empresa.com"));

        Assert.True(await ConsultarAsync(empresa, c => c.EmailEmUsoAsync("Ana@Empresa.com", pessoaIgnoradaId: null, Cancelamento)));
    }

    [Fact]
    [Trait("CA", "CA-67")]
    public async Task O_email_de_outra_empresa_nao_esta_em_uso()
    {
        await GravarEmEmpresaNovaAsync(NovaPessoa(email: "ana@empresa.com"));

        Assert.False(
            await ConsultarAsync(BancoDeTeste.NovaEmpresa(), c => c.EmailEmUsoAsync("ana@empresa.com", pessoaIgnoradaId: null, Cancelamento)));
    }

    [Fact]
    [Trait("CA", "CA-68")]
    public async Task O_email_de_uma_pessoa_excluida_nao_esta_em_uso()
    {
        Pessoa excluida = NovaPessoa(email: "ana@empresa.com");
        Guid empresa = await GravarEmEmpresaNovaAsync(excluida);
        await AlterarAsync(empresa, excluida.Id, p => Assert.True(p.Excluir(possuiClientesVinculados: false).IsSuccess));

        Assert.False(await ConsultarAsync(empresa, c => c.EmailEmUsoAsync("ana@empresa.com", pessoaIgnoradaId: null, Cancelamento)));
    }

    [Fact]
    [Trait("CA", "CA-287")]
    public async Task O_email_de_uma_pessoa_bloqueada_esta_em_uso()
    {
        Guid empresa = await GravarEmEmpresaNovaAsync(
            NovaPessoa(email: "ana@empresa.com", situacao: SituacaoPessoa.Bloqueada));

        Assert.True(await ConsultarAsync(empresa, c => c.EmailEmUsoAsync("ana@empresa.com", pessoaIgnoradaId: null, Cancelamento)));
    }

    [Fact]
    [Trait("CA", "CA-240")]
    public async Task O_email_do_contato_de_outra_pessoa_nao_esta_em_uso()
    {
        Guid empresa = await GravarEmEmpresaNovaAsync(
            NovaPessoa(contato: new DadosContato { Nome = "Financeiro", Email = "financeiro@empresa.com" }));

        Assert.False(await ConsultarAsync(empresa, c => c.EmailEmUsoAsync("financeiro@empresa.com", pessoaIgnoradaId: null, Cancelamento)));
    }

    // Documento (RN-14): outra pessoa não excluída da mesma empresa, só com os dígitos.

    [Fact]
    [Trait("CA", "CA-61")]
    public async Task O_documento_guardado_sem_a_mascara_esta_em_uso()
    {
        Guid empresa = await GravarEmEmpresaNovaAsync(NovaPessoa(cnpj: "12.345.678/0001-90"));

        Assert.True(await ConsultarAsync(empresa, c => c.DocumentoEmUsoAsync("12345678000190", pessoaIgnoradaId: null, Cancelamento)));
    }

    [Fact]
    [Trait("CA", "CA-62")]
    public async Task O_documento_de_outra_empresa_nao_esta_em_uso()
    {
        await GravarEmEmpresaNovaAsync(NovaPessoa(cnpj: "12345678000190"));

        Assert.False(
            await ConsultarAsync(BancoDeTeste.NovaEmpresa(), c => c.DocumentoEmUsoAsync("12345678000190", pessoaIgnoradaId: null, Cancelamento)));
    }

    [Fact]
    [Trait("CA", "CA-63")]
    public async Task O_documento_de_uma_pessoa_excluida_nao_esta_em_uso()
    {
        Pessoa excluida = NovaPessoa(cpf: "12345678909");
        Guid empresa = await GravarEmEmpresaNovaAsync(excluida);
        await AlterarAsync(empresa, excluida.Id, p => Assert.True(p.Excluir(possuiClientesVinculados: false).IsSuccess));

        Assert.False(await ConsultarAsync(empresa, c => c.DocumentoEmUsoAsync("12345678909", pessoaIgnoradaId: null, Cancelamento)));
    }

    [Fact]
    [Trait("CA", "CA-288")]
    public async Task O_documento_de_uma_pessoa_bloqueada_esta_em_uso()
    {
        Guid empresa = await GravarEmEmpresaNovaAsync(NovaPessoa(cpf: "12345678909", situacao: SituacaoPessoa.Bloqueada));

        Assert.True(await ConsultarAsync(empresa, c => c.DocumentoEmUsoAsync("12345678909", pessoaIgnoradaId: null, Cancelamento)));
    }

    [Fact]
    [Trait("CA", "CA-60")]
    public async Task Duas_pessoas_sem_documento_sao_gravadas_na_mesma_empresa()
    {
        Guid empresa = await GravarEmEmpresaNovaAsync(NovaPessoa());

        await GravarAsync(empresa, NovaPessoa());
    }

    // Código de vendedor (RN-18): papel não retirado de pessoa não excluída, sem diferença de caixa, mesmo inativo ou bloqueada.

    [Fact]
    [Trait("CA", "CA-127")]
    public async Task O_codigo_de_outro_vendedor_esta_em_uso_sem_diferenca_de_caixa()
    {
        Guid empresa = await GravarEmEmpresaNovaAsync(NovaPessoa(vendedor: new DadosVendedor { Codigo = "V01" }));

        Assert.True(await ConsultarAsync(empresa, c => c.CodigoVendedorEmUsoAsync("v01", pessoaIgnoradaId: null, Cancelamento)));
    }

    [Fact]
    [Trait("CA", "CA-113")]
    public async Task O_codigo_de_um_vendedor_de_outra_empresa_nao_esta_em_uso()
    {
        await GravarEmEmpresaNovaAsync(NovaPessoa(vendedor: new DadosVendedor { Codigo = "V01" }));

        Assert.False(
            await ConsultarAsync(BancoDeTeste.NovaEmpresa(), c => c.CodigoVendedorEmUsoAsync("V01", pessoaIgnoradaId: null, Cancelamento)));
    }

    [Fact]
    [Trait("CA", "CA-128")]
    public async Task O_codigo_de_uma_pessoa_excluida_nao_esta_em_uso()
    {
        Pessoa excluida = NovaPessoa(vendedor: new DadosVendedor { Codigo = "V01" });
        Guid empresa = await GravarEmEmpresaNovaAsync(excluida);
        await AlterarAsync(empresa, excluida.Id, p => Assert.True(p.Excluir(possuiClientesVinculados: false).IsSuccess));

        Assert.False(await ConsultarAsync(empresa, c => c.CodigoVendedorEmUsoAsync("V01", pessoaIgnoradaId: null, Cancelamento)));
    }

    [Fact]
    [Trait("CA", "CA-130")]
    public async Task O_codigo_de_um_vendedor_inativo_esta_em_uso()
    {
        Guid empresa = await GravarEmEmpresaNovaAsync(
            NovaPessoa(vendedor: new DadosVendedor { Codigo = "V01", Ativo = false }));

        Assert.True(await ConsultarAsync(empresa, c => c.CodigoVendedorEmUsoAsync("V01", pessoaIgnoradaId: null, Cancelamento)));
    }

    [Fact]
    [Trait("CA", "CA-289")]
    public async Task O_codigo_de_uma_pessoa_bloqueada_esta_em_uso()
    {
        Guid empresa = await GravarEmEmpresaNovaAsync(
            NovaPessoa(vendedor: new DadosVendedor { Codigo = "V01" }, situacao: SituacaoPessoa.Bloqueada));

        Assert.True(await ConsultarAsync(empresa, c => c.CodigoVendedorEmUsoAsync("V01", pessoaIgnoradaId: null, Cancelamento)));
    }

    [Fact]
    [Trait("CA", "CA-318")]
    public async Task O_codigo_de_um_papel_vendedor_retirado_nao_esta_em_uso()
    {
        Pessoa retirada = NovaPessoa(vendedor: new DadosVendedor { Codigo = "V01" });
        Guid empresa = await GravarEmEmpresaNovaAsync(retirada);
        await AlterarAsync(
            empresa, retirada.Id, p => Assert.True(p.RetirarVendedor(possuiOutrosClientesVinculados: false).IsSuccess));

        Assert.False(await ConsultarAsync(empresa, c => c.CodigoVendedorEmUsoAsync("V01", pessoaIgnoradaId: null, Cancelamento)));
    }

    [Fact]
    [Trait("CA", "CA-373")]
    public async Task O_codigo_do_papel_retirado_de_uma_pessoa_bloqueada_nao_esta_em_uso()
    {
        Pessoa retirada = NovaPessoa(vendedor: new DadosVendedor { Codigo = "V01" }, situacao: SituacaoPessoa.Bloqueada);
        Guid empresa = await GravarEmEmpresaNovaAsync(retirada);
        await AlterarAsync(
            empresa, retirada.Id, p => Assert.True(p.RetirarVendedor(possuiOutrosClientesVinculados: false).IsSuccess));

        Assert.False(await ConsultarAsync(empresa, c => c.CodigoVendedorEmUsoAsync("V01", pessoaIgnoradaId: null, Cancelamento)));
    }

    [Fact]
    [Trait("CA", "CA-124")]
    public async Task Dois_vendedores_sem_codigo_sao_gravados_na_mesma_empresa()
    {
        Guid empresa = await GravarEmEmpresaNovaAsync(NovaPessoa(vendedor: new DadosVendedor { Codigo = "   " }));

        await GravarAsync(empresa, NovaPessoa(vendedor: new DadosVendedor()));
    }

    // Alteração (RN-24): a própria pessoa é ignorada, e as demais continuam contando.

    [Fact]
    [Trait("CA", "CA-64")]
    public async Task A_propria_pessoa_nao_reserva_o_documento()
    {
        Pessoa pessoa = NovaPessoa(cpf: "12345678909");
        Guid empresa = await GravarEmEmpresaNovaAsync(pessoa);

        Assert.False(await ConsultarAsync(empresa, c => c.DocumentoEmUsoAsync("12345678909", pessoa.Id, Cancelamento)));
    }

    [Fact]
    [Trait("CA", "CA-69")]
    public async Task A_propria_pessoa_nao_reserva_o_email()
    {
        Pessoa pessoa = NovaPessoa(email: "ana@empresa.com");
        Guid empresa = await GravarEmEmpresaNovaAsync(pessoa);

        Assert.False(await ConsultarAsync(empresa, c => c.EmailEmUsoAsync("ana@empresa.com", pessoa.Id, Cancelamento)));
    }

    [Fact]
    [Trait("CA", "CA-133")]
    public async Task A_propria_pessoa_nao_reserva_o_email_em_outra_caixa()
    {
        Pessoa pessoa = NovaPessoa(email: "ana@empresa.com");
        Guid empresa = await GravarEmEmpresaNovaAsync(pessoa);

        Assert.False(await ConsultarAsync(empresa, c => c.EmailEmUsoAsync("ANA@empresa.com", pessoa.Id, Cancelamento)));
    }

    [Fact]
    [Trait("CA", "CA-129")]
    public async Task O_proprio_vendedor_nao_reserva_o_codigo()
    {
        Pessoa vendedora = NovaPessoa(vendedor: new DadosVendedor { Codigo = "V01" });
        Guid empresa = await GravarEmEmpresaNovaAsync(vendedora);

        Assert.False(await ConsultarAsync(empresa, c => c.CodigoVendedorEmUsoAsync("V01", vendedora.Id, Cancelamento)));
    }

    [Fact]
    [Trait("CA", "CA-252")]
    public async Task O_email_de_outra_pessoa_continua_em_uso_na_alteracao()
    {
        Guid empresa = await GravarEmEmpresaNovaAsync(NovaPessoa(email: "ana@empresa.com"));
        Pessoa outra = NovaPessoa();
        await GravarAsync(empresa, outra);

        Assert.True(await ConsultarAsync(empresa, c => c.EmailEmUsoAsync("ana@empresa.com", outra.Id, Cancelamento)));
    }

    [Fact]
    [Trait("CA", "CA-253")]
    public async Task O_documento_de_outra_pessoa_continua_em_uso_na_alteracao()
    {
        Guid empresa = await GravarEmEmpresaNovaAsync(NovaPessoa(cpf: "12345678909"));
        Pessoa outra = NovaPessoa();
        await GravarAsync(empresa, outra);

        Assert.True(await ConsultarAsync(empresa, c => c.DocumentoEmUsoAsync("12345678909", outra.Id, Cancelamento)));
    }

    [Fact]
    [Trait("CA", "CA-254")]
    public async Task O_codigo_de_outro_vendedor_continua_em_uso_na_alteracao()
    {
        Guid empresa = await GravarEmEmpresaNovaAsync(NovaPessoa(vendedor: new DadosVendedor { Codigo = "V01" }));
        Pessoa outro = NovaPessoa(vendedor: new DadosVendedor());
        await GravarAsync(empresa, outro);

        Assert.True(await ConsultarAsync(empresa, c => c.CodigoVendedorEmUsoAsync("V01", outro.Id, Cancelamento)));
    }

    [Fact]
    [Trait("CA", "CA-319")]
    public async Task O_codigo_do_papel_retirado_continua_livre_na_reinclusao()
    {
        Pessoa retirada = NovaPessoa(vendedor: new DadosVendedor { Codigo = "V01" });
        Guid empresa = await GravarEmEmpresaNovaAsync(retirada);
        await AlterarAsync(
            empresa, retirada.Id, p => Assert.True(p.RetirarVendedor(possuiOutrosClientesVinculados: false).IsSuccess));

        Assert.False(await ConsultarAsync(empresa, c => c.CodigoVendedorEmUsoAsync("V01", retirada.Id, Cancelamento)));
    }

    [Theory]
    [Trait("CA", "CA-320")]
    [Trait("CA", "CA-323")]
    [InlineData("V01")]
    [InlineData("v01")]
    public async Task O_codigo_recebido_por_outro_vendedor_esta_em_uso_na_reinclusao(string codigoDoOutro)
    {
        Pessoa retirada = NovaPessoa(vendedor: new DadosVendedor { Codigo = "V01" });
        Guid empresa = await GravarEmEmpresaNovaAsync(retirada);
        await AlterarAsync(
            empresa, retirada.Id, p => Assert.True(p.RetirarVendedor(possuiOutrosClientesVinculados: false).IsSuccess));
        await GravarAsync(empresa, NovaPessoa(vendedor: new DadosVendedor { Codigo = codigoDoOutro }));

        Assert.True(await ConsultarAsync(empresa, c => c.CodigoVendedorEmUsoAsync("V01", retirada.Id, Cancelamento)));
    }

    // Vendedor responsável (RN-16): pessoa ativa, não excluída, da mesma empresa, com o papel Vendedor ativo e não retirado.

    [Fact]
    [Trait("CA", "CA-91")]
    public async Task A_pessoa_ativa_com_o_papel_vendedor_ativo_e_apta()
    {
        Pessoa vendedora = NovaPessoa(vendedor: new DadosVendedor());
        Guid empresa = await GravarEmEmpresaNovaAsync(vendedora);

        Assert.True(await ConsultarAsync(empresa, c => c.VendedorAptoAsync(vendedora.Id, Cancelamento)));
    }

    [Fact]
    [Trait("CA", "CA-92")]
    public async Task A_pessoa_sem_o_papel_vendedor_nao_e_apta()
    {
        Pessoa pessoa = NovaPessoa();
        Guid empresa = await GravarEmEmpresaNovaAsync(pessoa);

        Assert.False(await ConsultarAsync(empresa, c => c.VendedorAptoAsync(pessoa.Id, Cancelamento)));
    }

    [Fact]
    [Trait("CA", "CA-93")]
    public async Task O_vendedor_de_outra_empresa_nao_e_apto()
    {
        Pessoa vendedora = NovaPessoa(vendedor: new DadosVendedor());
        await GravarEmEmpresaNovaAsync(vendedora);

        Assert.False(
            await ConsultarAsync(BancoDeTeste.NovaEmpresa(), c => c.VendedorAptoAsync(vendedora.Id, Cancelamento)));
    }

    [Fact]
    [Trait("CA", "CA-336")]
    public async Task O_vendedor_com_o_papel_retirado_nao_e_apto()
    {
        Pessoa vendedora = NovaPessoa(vendedor: new DadosVendedor());
        Guid empresa = await GravarEmEmpresaNovaAsync(vendedora);
        await AlterarAsync(
            empresa, vendedora.Id, p => Assert.True(p.RetirarVendedor(possuiOutrosClientesVinculados: false).IsSuccess));

        Assert.False(await ConsultarAsync(empresa, c => c.VendedorAptoAsync(vendedora.Id, Cancelamento)));
    }

    [Fact]
    [Trait("CA", "CA-337")]
    public async Task O_vendedor_excluido_nao_e_apto()
    {
        Pessoa vendedora = NovaPessoa(vendedor: new DadosVendedor());
        Guid empresa = await GravarEmEmpresaNovaAsync(vendedora);
        await AlterarAsync(empresa, vendedora.Id, p => Assert.True(p.Excluir(possuiClientesVinculados: false).IsSuccess));

        Assert.False(await ConsultarAsync(empresa, c => c.VendedorAptoAsync(vendedora.Id, Cancelamento)));
    }

    // Os critérios destes dois cenários são de alteração (CA-338 e CA-339, atividade 6.5); a regra da consulta é a mesma.

    [Fact]
    public async Task O_vendedor_inativo_nao_e_apto()
    {
        Pessoa vendedora = NovaPessoa(vendedor: new DadosVendedor { Ativo = false });
        Guid empresa = await GravarEmEmpresaNovaAsync(vendedora);

        Assert.False(await ConsultarAsync(empresa, c => c.VendedorAptoAsync(vendedora.Id, Cancelamento)));
    }

    [Fact]
    public async Task A_pessoa_bloqueada_com_o_papel_vendedor_ativo_nao_e_apta()
    {
        Pessoa vendedora = NovaPessoa(vendedor: new DadosVendedor(), situacao: SituacaoPessoa.Bloqueada);
        Guid empresa = await GravarEmEmpresaNovaAsync(vendedora);

        Assert.False(await ConsultarAsync(empresa, c => c.VendedorAptoAsync(vendedora.Id, Cancelamento)));
    }

    // Clientes vinculados ao vendedor (RN-16): outra pessoa não excluída, com o papel Cliente exercido, que tem o vendedor como responsável.

    [Theory]
    [Trait("CA", "CA-350")]
    [InlineData(SituacaoPessoa.Ativa)]
    [InlineData(SituacaoPessoa.Bloqueada)]
    public async Task O_cliente_vinculado_ativo_ou_bloqueado_conta(SituacaoPessoa situacaoDoCliente)
    {
        Pessoa vendedora = NovaPessoa(vendedor: new DadosVendedor());
        Guid empresa = await GravarEmEmpresaNovaAsync(vendedora);
        await GravarAsync(empresa, ClienteDe(vendedora.Id, situacaoDoCliente));

        Assert.True(await ConsultarAsync(empresa, c => c.PossuiOutrosClientesVinculadosAsync(vendedora.Id, Cancelamento)));
    }

    [Fact]
    [Trait("CA", "CA-351")]
    public async Task O_cliente_de_um_vendedor_inativo_conta()
    {
        Pessoa vendedora = NovaPessoa(vendedor: new DadosVendedor { Ativo = false });
        Guid empresa = await GravarEmEmpresaNovaAsync(vendedora);
        await GravarAsync(empresa, ClienteDe(vendedora.Id));

        Assert.True(await ConsultarAsync(empresa, c => c.PossuiOutrosClientesVinculadosAsync(vendedora.Id, Cancelamento)));
    }

    [Theory]
    [Trait("CA", "CA-352")]
    [InlineData(true)]
    [InlineData(false)]
    public async Task O_cliente_com_o_responsavel_substituido_ou_removido_nao_conta(bool substituido)
    {
        Pessoa vendedora = NovaPessoa(vendedor: new DadosVendedor());
        Guid empresa = await GravarEmEmpresaNovaAsync(vendedora);
        Pessoa outraVendedora = NovaPessoa(vendedor: new DadosVendedor());
        await GravarAsync(empresa, outraVendedora);
        Pessoa cliente = ClienteDe(vendedora.Id);
        await GravarAsync(empresa, cliente);

        DadosCliente novoCliente = substituido
            ? new DadosCliente { VendedorResponsavelId = outraVendedora.Id, VendedorResponsavelApto = true }
            : new DadosCliente();
        await AlterarAsync(empresa, cliente.Id, p => Assert.True(p.AlterarCliente(novoCliente).IsSuccess));

        Assert.False(await ConsultarAsync(empresa, c => c.PossuiOutrosClientesVinculadosAsync(vendedora.Id, Cancelamento)));
    }

    [Theory]
    [Trait("CA", "CA-360")]
    [InlineData(true)]
    [InlineData(false)]
    public async Task O_cliente_excluido_ou_com_o_papel_retirado_nao_conta(bool excluido)
    {
        Pessoa vendedora = NovaPessoa(vendedor: new DadosVendedor());
        Guid empresa = await GravarEmEmpresaNovaAsync(vendedora);
        Pessoa cliente = ClienteDe(vendedora.Id);
        await GravarAsync(empresa, cliente);

        await AlterarAsync(empresa, cliente.Id, p => Assert.True(
            (excluido ? p.Excluir(possuiClientesVinculados: false) : p.RetirarCliente()).IsSuccess));

        Assert.False(await ConsultarAsync(empresa, c => c.PossuiOutrosClientesVinculadosAsync(vendedora.Id, Cancelamento)));
        await using PessoasDbContext contexto = banco.CriarContexto(empresa);
        Pessoa guardado = await PessoasDeTeste.CarregarAsync(contexto, cliente.Id);
        Assert.Equal(vendedora.Id, guardado.Cliente?.VendedorResponsavelId);
    }

    [Fact]
    public async Task A_propria_pessoa_nao_conta_como_cliente_vinculado()
    {
        Pessoa vendedora = NovaPessoa(vendedor: new DadosVendedor());
        Assert.True(vendedora.IncluirCliente(new DadosCliente { VendedorResponsavelId = vendedora.Id }).IsSuccess);
        Guid empresa = await GravarEmEmpresaNovaAsync(vendedora);

        Assert.False(await ConsultarAsync(empresa, c => c.PossuiOutrosClientesVinculadosAsync(vendedora.Id, Cancelamento)));
    }

    [Fact]
    public async Task O_cliente_de_outra_empresa_nao_conta()
    {
        Pessoa vendedora = NovaPessoa(vendedor: new DadosVendedor());
        Guid empresa = await GravarEmEmpresaNovaAsync(vendedora);
        await GravarAsync(empresa, ClienteDe(vendedora.Id));

        Assert.False(await ConsultarAsync(
            BancoDeTeste.NovaEmpresa(), c => c.PossuiOutrosClientesVinculadosAsync(vendedora.Id, Cancelamento)));
    }

    // Restauração (RN-27): a pessoa A, excluída, e a pessoa B, cadastrada depois com o mesmo valor; a resposta da consulta para os valores de A.

    [Theory]
    [Trait("CA", "CA-304")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Na_restauracao_o_email_alterado_ou_de_pessoa_excluida_nao_esta_em_uso(bool bExcluida)
    {
        Pessoa a = NovaPessoa(email: "ana@empresa.com");
        Pessoa b = NovaPessoa(email: "ana@empresa.com");
        Guid empresa = await GravarAExcluidaEBAsync(a, b);

        await AlterarAsync(empresa, b.Id, p => Assert.True(
            (bExcluida ? p.Excluir(possuiClientesVinculados: false) : AlterarDadosComuns(p, "bia@empresa.com", cpf: null)).IsSuccess));

        Assert.False(await ConsultarAsync(empresa, c => c.EmailEmUsoAsync("ana@empresa.com", a.Id, Cancelamento)));
    }

    [Fact]
    [Trait("CA", "CA-327")]
    public async Task Na_restauracao_o_email_de_outra_pessoa_em_outra_caixa_esta_em_uso()
    {
        Pessoa a = NovaPessoa(email: "ana@empresa.com");
        Guid empresa = await GravarAExcluidaEBAsync(a, NovaPessoa(email: "Ana@Empresa.com"));

        Assert.True(await ConsultarAsync(empresa, c => c.EmailEmUsoAsync("ana@empresa.com", a.Id, Cancelamento)));
    }

    [Theory]
    [Trait("CA", "CA-305")]
    [InlineData("alterado")]
    [InlineData("removido")]
    [InlineData("excluida")]
    public async Task Na_restauracao_o_cpf_alterado_removido_ou_de_pessoa_excluida_nao_esta_em_uso(string mudanca)
    {
        Pessoa a = NovaPessoa(cpf: "12345678909");
        Pessoa b = NovaPessoa(email: "bia@empresa.com", cpf: "12345678909");
        Guid empresa = await GravarAExcluidaEBAsync(a, b);

        await AlterarAsync(empresa, b.Id, p => Assert.True((mudanca switch
        {
            "alterado" => AlterarDadosComuns(p, "bia@empresa.com", "529.982.247-25"),
            "removido" => AlterarDadosComuns(p, "bia@empresa.com", cpf: null),
            _ => p.Excluir(possuiClientesVinculados: false),
        }).IsSuccess));

        Assert.False(await ConsultarAsync(empresa, c => c.DocumentoEmUsoAsync("12345678909", a.Id, Cancelamento)));
    }

    [Theory]
    [Trait("CA", "CA-306")]
    [InlineData("alterado")]
    [InlineData("removido")]
    [InlineData("excluida")]
    public async Task Na_restauracao_o_codigo_alterado_removido_ou_de_pessoa_excluida_nao_esta_em_uso(string mudanca)
    {
        Pessoa a = NovaPessoa(vendedor: new DadosVendedor { Codigo = "V01" });
        Pessoa b = NovaPessoa(vendedor: new DadosVendedor { Codigo = "V01" });
        Guid empresa = await GravarAExcluidaEBAsync(a, b);

        await AlterarAsync(empresa, b.Id, p => Assert.True((mudanca switch
        {
            "alterado" => p.AlterarVendedor(new DadosVendedor { Codigo = "V02" }, PessoasDeTeste.Hoje, codigoEmUso: false),
            "removido" => p.AlterarVendedor(new DadosVendedor(), PessoasDeTeste.Hoje, codigoEmUso: false),
            _ => p.Excluir(possuiClientesVinculados: false),
        }).IsSuccess));

        Assert.False(await ConsultarAsync(empresa, c => c.CodigoVendedorEmUsoAsync("V01", a.Id, Cancelamento)));
    }

    [Fact]
    [Trait("CA", "CA-324")]
    public async Task Na_restauracao_o_codigo_do_papel_vendedor_retirado_de_outra_pessoa_nao_esta_em_uso()
    {
        Pessoa a = NovaPessoa(vendedor: new DadosVendedor { Codigo = "V01" });
        Pessoa b = NovaPessoa(vendedor: new DadosVendedor { Codigo = "V01" });
        Guid empresa = await GravarAExcluidaEBAsync(a, b);

        await AlterarAsync(empresa, b.Id, p => Assert.True(p.RetirarVendedor(possuiOutrosClientesVinculados: false).IsSuccess));

        Assert.False(await ConsultarAsync(empresa, c => c.CodigoVendedorEmUsoAsync("V01", a.Id, Cancelamento)));
    }

    [Fact]
    [Trait("CA", "CA-326")]
    public async Task Na_restauracao_o_codigo_de_outro_vendedor_em_outra_caixa_esta_em_uso()
    {
        Pessoa a = NovaPessoa(vendedor: new DadosVendedor { Codigo = "V01" });
        Guid empresa = await GravarAExcluidaEBAsync(a, NovaPessoa(vendedor: new DadosVendedor { Codigo = "v01" }));

        Assert.True(await ConsultarAsync(empresa, c => c.CodigoVendedorEmUsoAsync("V01", a.Id, Cancelamento)));
    }

    // Vendedor responsável na restauração (RN-27): a pessoa não excluída que exerce o papel Vendedor, em qualquer situação.

    [Fact]
    public async Task O_vendedor_ativo_exerce_o_papel()
    {
        Pessoa vendedora = NovaPessoa(vendedor: new DadosVendedor());
        Guid empresa = await GravarEmEmpresaNovaAsync(vendedora);

        Assert.True(await ConsultarAsync(empresa, c => c.VendedorExercePapelAsync(vendedora.Id, Cancelamento)));
    }

    [Theory]
    [Trait("CA", "CA-363")]
    [InlineData(false, SituacaoPessoa.Ativa)]
    [InlineData(true, SituacaoPessoa.Bloqueada)]
    public async Task O_vendedor_inativo_ou_da_pessoa_bloqueada_exerce_o_papel(bool vendedorAtivo, SituacaoPessoa situacao)
    {
        Pessoa vendedora = NovaPessoa(vendedor: new DadosVendedor { Ativo = vendedorAtivo }, situacao: situacao);
        Guid empresa = await GravarEmEmpresaNovaAsync(vendedora);

        Assert.True(await ConsultarAsync(empresa, c => c.VendedorExercePapelAsync(vendedora.Id, Cancelamento)));
    }

    [Theory]
    [Trait("CA", "CA-362")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task O_vendedor_com_o_papel_retirado_ou_excluido_nao_exerce_o_papel(bool excluida)
    {
        Pessoa vendedora = NovaPessoa(vendedor: new DadosVendedor());
        Guid empresa = await GravarEmEmpresaNovaAsync(vendedora);

        await AlterarAsync(empresa, vendedora.Id, p => Assert.True((excluida
            ? p.Excluir(possuiClientesVinculados: false)
            : p.RetirarVendedor(possuiOutrosClientesVinculados: false)).IsSuccess));

        Assert.False(await ConsultarAsync(empresa, c => c.VendedorExercePapelAsync(vendedora.Id, Cancelamento)));
    }

    [Theory]
    [Trait("CA", "CA-366")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task O_vendedor_reincluido_ou_restaurado_volta_a_exercer_o_papel(bool restaurada)
    {
        Pessoa vendedora = NovaPessoa(vendedor: new DadosVendedor());
        Guid empresa = await GravarEmEmpresaNovaAsync(vendedora);

        await AlterarAsync(empresa, vendedora.Id, p => Assert.True((restaurada
            ? p.Excluir(possuiClientesVinculados: false)
            : p.RetirarVendedor(possuiOutrosClientesVinculados: false)).IsSuccess));
        await AlterarAsync(empresa, vendedora.Id, p => Assert.True((restaurada
            ? p.Restaurar(VerificacoesDoCadastro.SemValoresEmUso, vendedorResponsavelExercePapel: false)
            : p.IncluirVendedor(new DadosVendedor(), PessoasDeTeste.Hoje, codigoEmUso: false)).IsSuccess));

        Assert.True(await ConsultarAsync(empresa, c => c.VendedorExercePapelAsync(vendedora.Id, Cancelamento)));
    }

    [Fact]
    public async Task A_pessoa_sem_o_papel_vendedor_nao_exerce_o_papel()
    {
        Pessoa pessoa = NovaPessoa();
        Guid empresa = await GravarEmEmpresaNovaAsync(pessoa);

        Assert.False(await ConsultarAsync(empresa, c => c.VendedorExercePapelAsync(pessoa.Id, Cancelamento)));
    }

    [Fact]
    public async Task O_vendedor_de_outra_empresa_nao_exerce_o_papel()
    {
        Pessoa vendedora = NovaPessoa(vendedor: new DadosVendedor());
        await GravarEmEmpresaNovaAsync(vendedora);

        Assert.False(
            await ConsultarAsync(BancoDeTeste.NovaEmpresa(), c => c.VendedorExercePapelAsync(vendedora.Id, Cancelamento)));
    }

    // Vínculos guardados (RN-28): outra pessoa, excluída ou com o papel Cliente retirado, que guarda o vendedor como responsável.

    [Theory]
    [Trait("CA", "CA-368")]
    [InlineData(true)]
    [InlineData(false)]
    public async Task O_cliente_excluido_ou_com_o_papel_retirado_guarda_o_vinculo(bool excluido)
    {
        Pessoa vendedora = NovaPessoa(vendedor: new DadosVendedor());
        Guid empresa = await GravarEmEmpresaNovaAsync(vendedora);
        Pessoa cliente = ClienteDe(vendedora.Id);
        await GravarAsync(empresa, cliente);

        await AlterarAsync(empresa, cliente.Id, p => Assert.True(
            (excluido ? p.Excluir(possuiClientesVinculados: false) : p.RetirarCliente()).IsSuccess));
        await AlterarAsync(empresa, vendedora.Id, p => Assert.True(p.Excluir(possuiClientesVinculados: false).IsSuccess));

        Assert.True(await ConsultarAsync(empresa, c => c.PossuiClientesComVinculoGuardadoAsync(vendedora.Id, Cancelamento)));
    }

    [Fact]
    [Trait("CA", "CA-369")]
    public async Task Sem_cliente_com_vinculo_nao_ha_vinculo_guardado()
    {
        Pessoa vendedora = NovaPessoa(vendedor: new DadosVendedor());
        Guid empresa = await GravarEmEmpresaNovaAsync(vendedora);
        await AlterarAsync(empresa, vendedora.Id, p => Assert.True(p.Excluir(possuiClientesVinculados: false).IsSuccess));

        Assert.False(await ConsultarAsync(empresa, c => c.PossuiClientesComVinculoGuardadoAsync(vendedora.Id, Cancelamento)));
    }

    [Fact]
    public async Task O_cliente_em_atividade_nao_e_vinculo_guardado()
    {
        Pessoa vendedora = NovaPessoa(vendedor: new DadosVendedor());
        Guid empresa = await GravarEmEmpresaNovaAsync(vendedora);
        await GravarAsync(empresa, ClienteDe(vendedora.Id));

        Assert.False(await ConsultarAsync(empresa, c => c.PossuiClientesComVinculoGuardadoAsync(vendedora.Id, Cancelamento)));
    }

    [Fact]
    public async Task A_propria_pessoa_nao_conta_como_vinculo_guardado()
    {
        Pessoa vendedora = NovaPessoa(vendedor: new DadosVendedor());
        Assert.True(vendedora.IncluirCliente(new DadosCliente { VendedorResponsavelId = vendedora.Id }).IsSuccess);
        Guid empresa = await GravarEmEmpresaNovaAsync(vendedora);
        await AlterarAsync(empresa, vendedora.Id, p => Assert.True(p.Excluir(possuiClientesVinculados: false).IsSuccess));

        Assert.False(await ConsultarAsync(empresa, c => c.PossuiClientesComVinculoGuardadoAsync(vendedora.Id, Cancelamento)));
    }

    [Fact]
    public async Task O_vinculo_guardado_de_outra_empresa_nao_conta()
    {
        Pessoa vendedora = NovaPessoa(vendedor: new DadosVendedor());
        Guid empresa = await GravarEmEmpresaNovaAsync(vendedora);
        Pessoa cliente = ClienteDe(vendedora.Id);
        await GravarAsync(empresa, cliente);
        await AlterarAsync(empresa, cliente.Id, p => Assert.True(p.Excluir(possuiClientesVinculados: false).IsSuccess));

        Assert.False(await ConsultarAsync(
            BancoDeTeste.NovaEmpresa(), c => c.PossuiClientesComVinculoGuardadoAsync(vendedora.Id, Cancelamento)));
    }

    // Grava A, exclui A e só então grava B: com A excluída, o valor fica livre para B (RN-26).
    private async Task<Guid> GravarAExcluidaEBAsync(Pessoa a, Pessoa b)
    {
        Guid empresa = await GravarEmEmpresaNovaAsync(a);
        await AlterarAsync(empresa, a.Id, p => Assert.True(p.Excluir(possuiClientesVinculados: false).IsSuccess));
        await GravarAsync(empresa, b);
        return empresa;
    }

    // Os dados comuns de NovaPessoa, com o e-mail e o CPF informados (RN-24: a alteração substitui todos os dados comuns).
    private static Result AlterarDadosComuns(Pessoa pessoa, string email, string? cpf) =>
        pessoa.Alterar(
            new DadosComunsPessoa { Tipo = TipoPessoa.Fisica, Nome = "Pessoa da Consulta", Email = email, Documento = cpf },
            PessoasDeTeste.Hoje,
            VerificacoesDoCadastro.SemValoresEmUso);

    // O cliente com a pessoa vendedora como responsável, já apta: a aptidão é verificada pela Application, não aqui.
    private static Pessoa ClienteDe(Guid vendedorId, SituacaoPessoa situacao = SituacaoPessoa.Ativa) =>
        PessoasDeTeste.Cadastrar(new DadosCadastroPessoa
        {
            Tipo = TipoPessoa.Fisica,
            Nome = "Cliente Vinculado",
            Email = $"{Guid.CreateVersion7():N}@teste.com",
            Situacao = situacao,
            Cliente = new DadosCliente { VendedorResponsavelId = vendedorId, VendedorResponsavelApto = true },
        });

    // Pessoa física ou jurídica, conforme o documento; sem e-mail informado, um e-mail único, para não esbarrar no índice do e-mail.
    private static Pessoa NovaPessoa(
        string? email = null,
        string? cpf = null,
        string? cnpj = null,
        DadosVendedor? vendedor = null,
        DadosContato? contato = null,
        SituacaoPessoa situacao = SituacaoPessoa.Ativa) =>
        PessoasDeTeste.Cadastrar(new DadosCadastroPessoa
        {
            Tipo = cnpj is null ? TipoPessoa.Fisica : TipoPessoa.Juridica,
            Nome = "Pessoa da Consulta",
            Email = email ?? $"{Guid.CreateVersion7():N}@teste.com",
            Documento = cnpj ?? cpf,
            Situacao = situacao,
            Vendedor = vendedor,
            Contatos = contato is null ? null : [contato],
        });

    private async Task<bool> ConsultarAsync(Guid empresa, Func<PessoaConsultas, Task<bool>> consulta)
    {
        await using PessoasDbContext contexto = banco.CriarContexto(empresa);
        return await consulta(new PessoaConsultas(contexto));
    }

    private async Task<Guid> GravarEmEmpresaNovaAsync(Pessoa pessoa)
    {
        Guid empresa = BancoDeTeste.NovaEmpresa();
        await GravarAsync(empresa, pessoa);
        return empresa;
    }

    private async Task GravarAsync(Guid empresa, Pessoa pessoa)
    {
        await using PessoasDbContext contexto = banco.CriarContexto(empresa);
        contexto.Pessoas.Add(pessoa);
        await contexto.SaveChangesAsync(Cancelamento);
    }

    // Como na operação real: a pessoa é carregada com as partes, alterada pelo domínio e gravada.
    private async Task AlterarAsync(Guid empresa, Guid pessoaId, Action<Pessoa> operacao)
    {
        await using PessoasDbContext contexto = banco.CriarContexto(empresa);
        operacao(await PessoasDeTeste.CarregarAsync(contexto, pessoaId));
        await contexto.SaveChangesAsync(Cancelamento);
    }
}
