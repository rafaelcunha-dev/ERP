using ERP.Pessoas.Application.Abstractions;
using ERP.Pessoas.Domain;
using ERP.SharedKernel;

namespace ERP.Pessoas.Application.FotoDaPessoa;

/// <summary>Envia ou troca a foto da pessoa (RN-08 e ADR 0007): recusada para a pessoa excluída (D3) e para o conteúdo fora da RN-08; a de outra empresa e a inexistente, não encontradas (D2).</summary>
/// <remarks>A pessoa é lida só para a verificação do domínio (D13) e não muda: a versão dela continua a mesma (D7 da atividade 6.7).</remarks>
public sealed class EnviarFotoHandler(
    IPessoaRepository pessoaRepository,
    IFotoPessoaRepository fotoPessoaRepository,
    IUnitOfWork unitOfWork)
{
    public async Task<Result> ExecutarAsync(EnviarFotoCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        // Criada uma vez: a nova tentativa não copia os bytes de novo. A recusa só sai depois das verificações da pessoa (D20).
        Result<Foto> foto = Foto.Criar(command.Conteudo);

        // Outra operação gravou a foto ou apagou a pessoa entre a leitura e a gravação (D20): de novo, uma vez, com o estado gravado; a pessoa apagada recebe o 404 (D7).
        for (int tentativa = 1; ; tentativa++)
        {
            Pessoa? pessoa = await pessoaRepository.ObterPorIdAsync(command.PessoaId, cancellationToken);
            if (pessoa is null)
            {
                return Result.Failure(ErrosDaPessoa.NaoEncontrada);
            }

            // A pessoa excluída recebe só essa recusa, como na alteração.
            Result verificacao = pessoa.VerificarMudancaDeFoto();
            if (verificacao.IsFailure)
            {
                return verificacao;
            }

            if (foto.IsFailure)
            {
                return Result.Failure([.. foto.Errors]);
            }

            FotoPessoa? atual = await fotoPessoaRepository.ObterAsync(pessoa.Id, cancellationToken);
            if (atual is null)
            {
                fotoPessoaRepository.Adicionar(FotoPessoa.Criar(pessoa.Id, foto.Value));
            }
            else
            {
                atual.Trocar(foto.Value);
            }

            try
            {
                await unitOfWork.SaveChangesAsync(cancellationToken);
                return Result.Success();
            }
            catch (ConflitoDeEdicaoException) when (tentativa == 1)
            {
                continue;
            }
            catch (ConflitoDeEdicaoException)
            {
                return Result.Failure(ErrosDaPessoa.ConflitoDeEdicao);
            }
        }
    }
}
