using ERP.Identidade.Domain;
using ERP.SharedKernel;

namespace ERP.Identidade.Application.Usuarios;

/// <summary>Desbloqueia o usuário bloqueado indicado pelo e-mail, em qualquer situação da empresa (RF-ID-04 e RN-ID-16; D7 da atividade 5.8).</summary>
/// <remarks>Ordem: e-mail obrigatório (D10), usuário encontrado e regra de situação do domínio; nenhuma recusa grava.</remarks>
public sealed class DesbloquearUsuarioHandler(IUsuarioRepository usuarioRepository, IUnitOfWork unitOfWork)
{
    public async Task<Result> ExecutarAsync(DesbloquearUsuarioCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        string? email = Usuario.NormalizarEmail(command.Email);
        if (email is null)
        {
            return Result.Failure(ErrosDeCadastro.EmailObrigatorio);
        }

        Usuario? usuario = await usuarioRepository.ObterPorEmailAsync(email, cancellationToken);
        if (usuario is null)
        {
            return Result.Failure(ErrosDeCadastro.UsuarioNaoEncontrado);
        }

        Result desbloqueio = usuario.Desbloquear();
        if (desbloqueio.IsFailure)
        {
            return desbloqueio;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return desbloqueio;
    }
}
