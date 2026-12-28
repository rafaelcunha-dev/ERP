using ERP.Identidade.Domain;
using ERP.SharedKernel;

namespace ERP.Identidade.Application.Saida;

/// <summary>Encerra a sessão do token de renovação, vigente ou já trocado (RF-ID-03; D17 da atividade 5.6); a resposta é sempre de sucesso.</summary>
/// <remarks>Token desconhecido, vencido ou de sessão encerrada não muda nada (CA-ID-79); as outras sessões do usuário não mudam (CA-ID-78).</remarks>
public sealed class SairHandler(
    ISessaoRepository sessaoRepository,
    IUnitOfWork unitOfWork,
    IGeradorDeTokenDeRenovacao gerador,
    TimeProvider relogio)
{
    public async Task<Result> ExecutarAsync(SairCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (string.IsNullOrWhiteSpace(command.TokenDeRenovacao))
        {
            return Result.Success();
        }

        string hash = gerador.CalcularHash(command.TokenDeRenovacao);
        try
        {
            await EncerrarAsync(hash, cancellationToken);
        }
        catch (ConflitoDeGravacaoException)
        {
            // Uma renovação gravou antes: o hash agora é um dos trocados, e a sessão é encerrada mesmo assim, uma vez (D17).
            await EncerrarAsync(hash, cancellationToken);
        }

        return Result.Success();
    }

    private async Task EncerrarAsync(string hash, CancellationToken cancellationToken)
    {
        Sessao? sessao = await sessaoRepository.ObterEmVigorPeloHashAsync(hash, relogio.GetUtcNow(), cancellationToken);
        if (sessao is null)
        {
            return;
        }

        sessao.Encerrar();
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
