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

        VerificacoesDoCadastro verificacoes =
            await VerificarUnicidadeAsync(Pessoa.ValoresParaVerificar(command.Dados), cancellationToken);
        DadosCadastroPessoa dados = await ComAptidaoDoVendedorAsync(command.Dados, cancellationToken);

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
        VerificacoesDoCadastro comOValorEmUso = valor switch
        {
            ValorUnico.Email => verificacoes with { EmailEmUso = true },
            ValorUnico.Documento => verificacoes with { DocumentoEmUso = true },
            ValorUnico.CodigoVendedor => verificacoes with { CodigoVendedorEmUso = true },
            _ => throw new ArgumentOutOfRangeException(nameof(valor), valor, "Valor único desconhecido."),
        };

        Result<Pessoa> recusa = Pessoa.Cadastrar(dados, dataAtual, comOValorEmUso);
        return recusa.IsFailure
            ? Result<PessoaDto>.Failure(recusa.Errors)
            : throw new InvalidOperationException("O banco recusou um valor único que o domínio não recusa.");
    }

    // Um valor nulo não foi informado ou já foi recusado por outra regra do campo, e não é consultado (RN-14 e CA-279).
    private async Task<VerificacoesDoCadastro> VerificarUnicidadeAsync(
        ValoresUnicos valores, CancellationToken cancellationToken) =>
        new(
            EmailEmUso: valores.Email is not null
                && await pessoaConsultas.EmailEmUsoAsync(valores.Email, pessoaIgnoradaId: null, cancellationToken),
            DocumentoEmUso: valores.Documento is not null
                && await pessoaConsultas.DocumentoEmUsoAsync(valores.Documento, pessoaIgnoradaId: null, cancellationToken),
            CodigoVendedorEmUso: valores.CodigoVendedor is not null
                && await pessoaConsultas.CodigoVendedorEmUsoAsync(valores.CodigoVendedor, pessoaIgnoradaId: null, cancellationToken));

    // A aptidão do vendedor é a resposta da consulta, nunca a do pedido (RN-16); sem indicação, não há consulta (CA-94).
    private async Task<DadosCadastroPessoa> ComAptidaoDoVendedorAsync(
        DadosCadastroPessoa dados, CancellationToken cancellationToken)
    {
        if (dados.Cliente is null)
        {
            return dados;
        }

        bool apto = dados.Cliente.VendedorResponsavelId is Guid vendedorId
            && await pessoaConsultas.VendedorAptoAsync(vendedorId, cancellationToken);
        return dados with { Cliente = dados.Cliente with { VendedorResponsavelApto = apto } };
    }
}
