using ERP.Identidade.Domain;
using ERP.SharedKernel;

namespace ERP.Identidade.Application.Usuarios;

/// <summary>Bloqueia o usuário ativo indicado pelo e-mail, em qualquer situação da empresa (RF-ID-04 e RN-ID-16; D7 da atividade 5.8).</summary>
/// <remarks>Ordem: e-mail obrigatório (D10), usuário encontrado e regra de situação do domínio; nenhuma recusa grava. O token de acesso já emitido vale até expirar (RN-ID-11).</remarks>
public sealed class BloquearUsuarioHandler(IUsuarioRepository usuarioRepository, IUnitOfWork unitOfWork)
{
    public async Task<Result> ExecutarAsync(BloquearUsuarioCommand command, CancellationToken cancellationToken)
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

        Result bloqueio = usuario.Bloquear();
        if (bloqueio.IsFailure)
        {
            return bloqueio;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return bloqueio;
    }
}
