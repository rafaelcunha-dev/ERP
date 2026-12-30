using ERP.Pessoas.Domain;
using ERP.Pessoas.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ERP.Pessoas.Infrastructure.Tests;

/// <summary>Conflito de edição pela versão da pessoa (CA-E04-08, RNF-03, D5 da Etapa 04): qualquer parte alterada muda a versão.</summary>
public class ConflitoDeEdicaoTests(BancoDeTeste banco)
{
    private const string NomeAlterado = "Nome Alterado";

    private static CancellationToken Cancelamento => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Depois_de_uma_parte_incluida_a_gravacao_sobre_a_leitura_antiga_e_recusada_sem_gravar_nada()
    {
        (Guid empresa, Pessoa pessoa) = await GravarAsync();
        await using PessoasDbContext primeiro = banco.CriarContexto(empresa);
        await using PessoasDbContext segundo = banco.CriarContexto(empresa);
        Pessoa noPrimeiro = await PessoasDeTeste.CarregarAsync(primeiro, pessoa.Id);
        Pessoa noSegundo = await PessoasDeTeste.CarregarAsync(segundo, pessoa.Id);

        Assert.True(noPrimeiro.IncluirEndereco(Endereco()).IsSuccess);
        await primeiro.SaveChangesAsync(Cancelamento);

        AlterarNome(noSegundo);
        Assert.True(noSegundo.IncluirContato(new DadosContato { Nome = "Contato do Segundo" }).IsSuccess);
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => segundo.SaveChangesAsync(Cancelamento));

        Pessoa gravada = await LerAsync(empresa, pessoa.Id);
        Assert.Equal(pessoa.Nome, gravada.Nome);
        Assert.Single(gravada.Enderecos);
        Assert.Empty(gravada.Contatos);
    }

    [Fact]
    public async Task Depois_da_pessoa_alterada_a_inclusao_de_uma_parte_sobre_a_leitura_antiga_e_recusada_sem_gravar_nada()
    {
        (Guid empresa, Pessoa pessoa) = await GravarAsync();
        await using PessoasDbContext primeiro = banco.CriarContexto(empresa);
        await using PessoasDbContext segundo = banco.CriarContexto(empresa);
        Pessoa noPrimeiro = await PessoasDeTeste.CarregarAsync(primeiro, pessoa.Id);
        Pessoa noSegundo = await PessoasDeTeste.CarregarAsync(segundo, pessoa.Id);

        AlterarNome(noPrimeiro);
        await primeiro.SaveChangesAsync(Cancelamento);

        // Sem a versão, o UPDATE da pessoa marcada pela D5 regravaria o nome antigo lido pelo segundo contexto.
        Assert.True(noSegundo.IncluirEndereco(Endereco()).IsSuccess);
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => segundo.SaveChangesAsync(Cancelamento));

        Pessoa gravada = await LerAsync(empresa, pessoa.Id);
        Assert.Equal(NomeAlterado, gravada.Nome);
        Assert.Empty(gravada.Enderecos);
    }

    private async Task<(Guid Empresa, Pessoa Pessoa)> GravarAsync()
    {
        Guid empresa = BancoDeTeste.NovaEmpresa();
        Pessoa pessoa = PessoasDeTeste.ComNome("Nome Original");
        await using PessoasDbContext contexto = banco.CriarContexto(empresa);
        contexto.Pessoas.Add(pessoa);
        await contexto.SaveChangesAsync(Cancelamento);
        return (empresa, pessoa);
    }

    private async Task<Pessoa> LerAsync(Guid empresa, Guid pessoaId)
    {
        await using PessoasDbContext contexto = banco.CriarContexto(empresa);
        return await PessoasDeTeste.CarregarAsync(contexto, pessoaId);
    }

    private static void AlterarNome(Pessoa pessoa) =>
        Assert.True(pessoa.Alterar(
            new DadosComunsPessoa { Tipo = pessoa.Tipo, Nome = NomeAlterado, Email = pessoa.Email },
            PessoasDeTeste.Hoje, VerificacoesDoCadastro.SemValoresEmUso).IsSuccess);

    private static DadosEndereco Endereco() => new()
    {
        NomeLocal = "Matriz",
        Cep = "01001-000",
        Logradouro = "Praça da Sé",
        Numero = "100",
        Bairro = "Sé",
        Cidade = "São Paulo",
        Uf = "SP",
    };
}
