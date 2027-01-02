using ERP.Identidade.Domain;
using ERP.SharedKernel;

namespace ERP.Identidade.Application.Renovacao;

/// <summary>Troca o token de renovação por tokens novos dentro das 12 horas da sessão (RF-ID-02, RN-ID-11 a RN-ID-13).</summary>
/// <remarks>
/// Ordem das verificações: o token (vigente, trocado ou desconhecido); a situação da empresa; a do usuário. O token de
/// acesso só é emitido depois da gravação, para que nenhuma recusa devolva token (D16 da atividade 5.6).
/// </remarks>
public sealed class RenovarSessaoHandler(
    ISessaoRepository sessaoRepository,
    IUsuarioRepository usuarioRepository,
    IEmpresaRepository empresaRepository,
    IUnitOfWork unitOfWork,
    IEmissorDeTokenDeAcesso emissor,
    IGeradorDeTokenDeRenovacao gerador,
    TimeProvider relogio)
{
    public async Task<Result<AcessoConcedidoDto>> ExecutarAsync(RenovarSessaoCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (string.IsNullOrWhiteSpace(command.TokenDeRenovacao))
        {
            return Result<AcessoConcedidoDto>.Failure(Sessao.ErroEncerrada);
        }

        DateTimeOffset agora = relogio.GetUtcNow();
        string hash = gerador.CalcularHash(command.TokenDeRenovacao);

        // Sem sessão: token nunca emitido, sessão vencida ou encerrada (CA-ID-66, CA-ID-73 e CA-ID-77).
        Sessao? sessao = await sessaoRepository.ObterEmVigorPeloHashAsync(hash, agora, cancellationToken);
        if (sessao is null)
        {
            return Result<AcessoConcedidoDto>.Failure(Sessao.ErroEncerrada);
        }

        // Token já trocado: o Renovar encerra a sessão, e o encerramento é gravado mesmo com a recusa, também depois de um
        // conflito com outra renovação (RN-ID-12; D6 da atividade 5.9).
        if (hash != sessao.HashDoTokenVigente)
        {
            Result reuso = sessao.Renovar(hash, gerador.Gerar().Hash, agora);
            await EncerramentoDaSessao.GravarAsync(sessaoRepository, unitOfWork, hash, agora, cancellationToken);
            return Result<AcessoConcedidoDto>.Failure(reuso.Errors);
        }

        // As FKs garantem o usuário e a empresa dele (RN-ID-06 · INV-ID-01).
        Usuario usuario = await usuarioRepository.ObterPorIdAsync(sessao.UsuarioId, cancellationToken)
            ?? throw new InvalidOperationException($"O usuário {sessao.UsuarioId} da sessão {sessao.Id} não existe.");
        Empresa empresa = await empresaRepository.ObterPorIdAsync(usuario.EmpresaId, cancellationToken)
            ?? throw new InvalidOperationException($"A empresa {usuario.EmpresaId} do usuário {usuario.Id} não existe.");

        // Antes da troca: com o acesso impedido, o token vigente não muda e nada é gravado (CA-ID-74 a CA-ID-76).
        if (ErrosDeAcesso.Impedimento(empresa, usuario) is { } impedimento)
        {
            return Result<AcessoConcedidoDto>.Failure(impedimento);
        }

        TokenDeRenovacao renovacao = gerador.Gerar();
        Result troca = sessao.Renovar(hash, renovacao.Hash, agora);
        if (troca.IsFailure)
        {
            return Result<AcessoConcedidoDto>.Failure(troca.Errors);
        }

        // Outra renovação com o mesmo token gravou antes: esta perde, e a sessão continua (D16).
        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (ConflitoDeGravacaoException)
        {
            return Result<AcessoConcedidoDto>.Failure(Sessao.ErroEncerrada);
        }

        TokenDeAcesso acesso = emissor.Emitir(usuario, agora);
        return Result<AcessoConcedidoDto>.Success(new AcessoConcedidoDto(
            acesso.Valor, acesso.ExpiraEm, renovacao.Valor, sessao.ExpiraEm, usuario.Nome, empresa.RazaoSocial));
    }
}
