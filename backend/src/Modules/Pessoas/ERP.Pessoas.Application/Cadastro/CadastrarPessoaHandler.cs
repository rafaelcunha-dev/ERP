using ERP.Pessoas.Application.Abstractions;
using ERP.Pessoas.Domain;
using ERP.SharedKernel;

namespace ERP.Pessoas.Application.Cadastro;

/// <summary>Cadastra uma pessoa com a data atual de Brasília e a devolve no modelo de resposta, com a versão nova (D16 da atividade 6.1).</summary>
/// <remarks>Antes do domínio, consulta os valores únicos aptos e o vendedor responsável indicado; as recusas são criadas pelo domínio (D18).</remarks>
public sealed class CadastrarPessoaHandler(
    IPessoaRepository pessoaRepository,
    IUnitOfWork unitOfWork,
    IPessoaConsultas pessoaConsultas,
    TimeProvider relogio)
{
    public async Task<Result<PessoaDto>> ExecutarAsync(CadastrarPessoaCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(command.Dados);

        VerificacoesDoCadastro verificacoes = await pessoaConsultas.VerificarUnicidadeAsync(
            Pessoa.ValoresParaVerificar(command.Dados), pessoaIgnoradaId: null, cancellationToken);
        DadosCadastroPessoa dados = command.Dados with
        {
            Cliente = await pessoaConsultas.ComAptidaoDoVendedorAsync(command.Dados.Cliente, cancellationToken),
        };

        DateOnly dataAtual = HorarioDeBrasilia.DataAtual(relogio);
        Result<Pessoa> cadastro = Pessoa.Cadastrar(dados, dataAtual, verificacoes);
        if (cadastro.IsFailure)
        {
            return Result<PessoaDto>.Failure(cadastro.Errors);
        }

        pessoaRepository.Adicionar(cadastro.Value);
        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (ValorUnicoEmUsoException emUso)
        {
            return RecusaPelaGravacaoSimultanea(dados, dataAtual, verificacoes, emUso.Valor);
        }

        // A versão nasce na gravação: a resposta é lida depois dela.
        PessoaDto pessoa = await pessoaConsultas.ObterPorIdAsync(cadastro.Value.Id, cancellationToken)
            ?? throw new InvalidOperationException("A pessoa gravada não foi encontrada pela consulta.");
        return Result<PessoaDto>.Success(pessoa);
    }

    // Outra operação gravou o valor depois da consulta (RNF-03 e CA-449): o domínio cria a mesma recusa de sem a corrida (D22).
    private static Result<PessoaDto> RecusaPelaGravacaoSimultanea(
        DadosCadastroPessoa dados, DateOnly dataAtual, VerificacoesDoCadastro verificacoes, ValorUnico valor)
    {
        Result<Pessoa> recusa = Pessoa.Cadastrar(dados, dataAtual, verificacoes.ComOValorEmUso(valor));
        return recusa.IsFailure
            ? Result<PessoaDto>.Failure(recusa.Errors)
            : throw new InvalidOperationException("O banco recusou um valor único que o domínio não recusa.");
    }
}
