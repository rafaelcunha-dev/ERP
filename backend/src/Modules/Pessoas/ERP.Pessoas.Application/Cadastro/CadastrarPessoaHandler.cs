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

        Result<Pessoa> cadastro = Pessoa.Cadastrar(dados, HorarioDeBrasilia.DataAtual(relogio), verificacoes);
        if (cadastro.IsFailure)
        {
            return Result<PessoaDto>.Failure(cadastro.Errors);
        }

        pessoaRepository.Adicionar(cadastro.Value);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        // A versão nasce na gravação: a resposta é lida depois dela.
        PessoaDto pessoa = await pessoaConsultas.ObterPorIdAsync(cadastro.Value.Id, cancellationToken)
            ?? throw new InvalidOperationException("A pessoa gravada não foi encontrada pela consulta.");
        return Result<PessoaDto>.Success(pessoa);
    }

    // Um valor nulo não foi informado ou já foi recusado por outra regra do campo, e não é consultado (RN-14 e CA-279).
    private async Task<VerificacoesDoCadastro> VerificarUnicidadeAsync(
        ValoresUnicos valores, CancellationToken cancellationToken) =>
        new(
            EmailEmUso: valores.Email is not null
                && await pessoaConsultas.EmailEmUsoAsync(valores.Email, cancellationToken),
            DocumentoEmUso: valores.Documento is not null
                && await pessoaConsultas.DocumentoEmUsoAsync(valores.Documento, cancellationToken),
            CodigoVendedorEmUso: valores.CodigoVendedor is not null
                && await pessoaConsultas.CodigoVendedorEmUsoAsync(valores.CodigoVendedor, cancellationToken));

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
