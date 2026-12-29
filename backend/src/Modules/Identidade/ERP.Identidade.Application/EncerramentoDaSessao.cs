using ERP.Identidade.Domain;

namespace ERP.Identidade.Application;

/// <summary>
/// Grava o encerramento da sessão do token de renovação, com nova leitura num conflito (RN-ID-12 e RF-ID-03; D6 da atividade 5.9).
/// </summary>
/// <remarks>
/// Um conflito quer dizer que outra operação, como uma renovação simultânea, gravou a sessão depois da leitura; a unidade de
/// trabalho descarta as alterações, e a sessão é lida de novo pelo mesmo hash, que continua a achá-la como vigente ou trocado.
/// Depois de <see cref="Gravacoes"/> conflitos seguidos, o último sobe como erro inesperado: um sucesso com a sessão aberta seria pior.
/// </remarks>
internal static class EncerramentoDaSessao
{
    internal const int Gravacoes = 3;

    /// <summary>Lê a sessão em vigor pelo hash, encerra e grava; sem sessão em vigor, não muda nada.</summary>
    internal static async Task EncerrarAsync(
        ISessaoRepository sessaoRepository, IUnitOfWork unitOfWork, string hash, DateTimeOffset agora, CancellationToken cancellationToken)
    {
        Sessao? sessao = await sessaoRepository.ObterEmVigorPeloHashAsync(hash, agora, cancellationToken);
        if (sessao is null)
        {
            return;
        }

        sessao.Encerrar();
        await GravarAsync(sessaoRepository, unitOfWork, hash, agora, cancellationToken);
    }

    /// <summary>Grava a sessão já encerrada por quem chama; num conflito, lê de novo pelo hash e encerra outra vez.</summary>
    internal static async Task GravarAsync(
        ISessaoRepository sessaoRepository, IUnitOfWork unitOfWork, string hash, DateTimeOffset agora, CancellationToken cancellationToken)
    {
        for (int gravacao = 1; ; gravacao++)
        {
            try
            {
                await unitOfWork.SaveChangesAsync(cancellationToken);
                return;
            }
            catch (ConflitoDeGravacaoException) when (gravacao < Gravacoes)
            {
                // Já encerrada ou vencida pela outra operação: nada a gravar.
                Sessao? sessao = await sessaoRepository.ObterEmVigorPeloHashAsync(hash, agora, cancellationToken);
                if (sessao is null)
                {
                    return;
                }

                sessao.Encerrar();
            }
        }
    }
}
