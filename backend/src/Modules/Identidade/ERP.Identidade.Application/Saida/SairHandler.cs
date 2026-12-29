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

        // Num conflito com uma renovação, o hash passa a ser um dos trocados, e a sessão é lida de novo e encerrada mesmo
        // assim (D17 da atividade 5.6; D6 da atividade 5.9).
        string hash = gerador.CalcularHash(command.TokenDeRenovacao);
        await EncerramentoDaSessao.EncerrarAsync(sessaoRepository, unitOfWork, hash, relogio.GetUtcNow(), cancellationToken);

        return Result.Success();
    }
}
