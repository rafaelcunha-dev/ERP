using ERP.Pessoas.Application.Abstractions;
using ERP.Pessoas.Domain;
using ERP.SharedKernel;

namespace ERP.Pessoas.Application.Cadastro;

/// <summary>Cadastra uma pessoa com a data atual de Brasília e a devolve no modelo de resposta, com a versão nova (D16 da atividade 6.1).</summary>
/// <remarks>Ainda sem as regras do banco: as consultas de unicidade e do vendedor responsável entram no passo 4b da D12.</remarks>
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

        // A aptidão do vendedor é resultado da verificação da Application, nunca do pedido (RN-16).
        DadosCadastroPessoa dados = command.Dados.Cliente is null
            ? command.Dados
            : command.Dados with { Cliente = command.Dados.Cliente with { VendedorResponsavelApto = false } };

        Result<Pessoa> cadastro =
            Pessoa.Cadastrar(dados, HorarioDeBrasilia.DataAtual(relogio), VerificacoesDoCadastro.SemValoresEmUso);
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
}
