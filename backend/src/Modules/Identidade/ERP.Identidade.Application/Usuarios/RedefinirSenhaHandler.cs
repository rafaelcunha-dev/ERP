using ERP.Identidade.Domain;
using ERP.SharedKernel;

namespace ERP.Identidade.Application.Usuarios;

/// <summary>Redefine a senha do usuário indicado pelo e-mail e encerra cada sessão em vigor dele, numa única gravação (RF-ID-04 e RN-ID-17; D7, D8 e D10 da atividade 5.8).</summary>
/// <remarks>
/// Ordem: e-mail obrigatório, usuário encontrado e senha nova válida (RN-ID-07); nenhuma recusa grava. A situação do usuário é
/// mantida (CA-ID-106), e o token de acesso já emitido vale até expirar (RN-ID-11). Uma renovação simultânea que grave a mesma
/// sessão faz a gravação inteira falhar, sem tratamento próprio (D9).
/// </remarks>
public sealed class RedefinirSenhaHandler(
    IUsuarioRepository usuarioRepository,
    ISessaoRepository sessaoRepository,
    IUnitOfWork unitOfWork,
    IHashDeSenha hashDeSenha,
    TimeProvider relogio)
{
    public async Task<Result> ExecutarAsync(RedefinirSenhaCommand command, CancellationToken cancellationToken)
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

        Result<Senha> senha = Senha.Criar(command.Senha);
        if (senha.IsFailure)
        {
            return Result.Failure(senha.Errors);
        }

        usuario.RedefinirSenha(hashDeSenha.Gerar(senha.Value));

        // D8: cada sessão em vigor é encerrada pelo domínio, na mesma gravação da senha (CA-ID-104).
        foreach (Sessao sessao in await sessaoRepository.ListarEmVigorDoUsuarioAsync(usuario.Id, relogio.GetUtcNow(), cancellationToken))
        {
            sessao.Encerrar();
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
