using ERP.Identidade.Domain;
using ERP.SharedKernel;

namespace ERP.Identidade.Application.Login;

/// <summary>Login pelo e-mail e pela senha, sem empresa no contexto (RF-ID-01 e ADR 0005, seção 2): abre a sessão e devolve os dois tokens.</summary>
/// <remarks>Ordem das verificações: obrigatórios; e-mail e senha (RN-ID-09); situação da empresa; situação do usuário (RN-ID-10). Nenhuma recusa emite token nem grava.</remarks>
public sealed class FazerLoginHandler(
    IUsuarioRepository usuarioRepository,
    IEmpresaRepository empresaRepository,
    ISessaoRepository sessaoRepository,
    IUnitOfWork unitOfWork,
    IHashDeSenha hashDeSenha,
    IEmissorDeTokenDeAcesso emissor,
    IGeradorDeTokenDeRenovacao gerador,
    TimeProvider relogio)
{
    public async Task<Result<AcessoConcedidoDto>> ExecutarAsync(FazerLoginCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        string? email = Usuario.NormalizarEmail(command.Email);
        string? senha = command.Senha;

        // Os dois obrigatórios são a mesma verificação: os dois erros saem juntos (CA-ID-47 e CA-ID-48).
        Error[] obrigatorios =
        [
            .. new[]
            {
                email is null ? ErrosDeAcesso.EmailObrigatorio : null,
                senha is null || senha.All(c => c == ' ') ? ErrosDeAcesso.SenhaObrigatoria : null,
            }.OfType<Error>(),
        ];
        if (obrigatorios.Length > 0)
        {
            return Result<AcessoConcedidoDto>.Failure(obrigatorios);
        }

        Usuario? usuario = await usuarioRepository.ObterPorEmailAsync(email!, cancellationToken);
        if (usuario is null)
        {
            hashDeSenha.SimularConferencia(senha!); // CA-ID-53 (D13).
            return Result<AcessoConcedidoDto>.Failure(ErrosDeAcesso.CredenciaisInvalidas);
        }

        // Antes das situações: com a senha errada, elas não são reveladas (CA-ID-54).
        if (!hashDeSenha.Conferir(senha!, usuario.HashDaSenha))
        {
            return Result<AcessoConcedidoDto>.Failure(ErrosDeAcesso.CredenciaisInvalidas);
        }

        // A FK garante a empresa do usuário (RN-ID-06 · INV-ID-01).
        Empresa empresa = await empresaRepository.ObterPorIdAsync(usuario.EmpresaId, cancellationToken)
            ?? throw new InvalidOperationException($"A empresa {usuario.EmpresaId} do usuário {usuario.Id} não existe.");

        if (ErrosDeAcesso.Impedimento(empresa, usuario) is { } impedimento)
        {
            return Result<AcessoConcedidoDto>.Failure(impedimento);
        }

        DateTimeOffset agora = relogio.GetUtcNow();
        TokenDeAcesso acesso = emissor.Emitir(usuario, agora);
        TokenDeRenovacao renovacao = gerador.Gerar();
        Sessao sessao = Sessao.Abrir(usuario, renovacao.Hash, agora);
        sessaoRepository.Adicionar(sessao);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<AcessoConcedidoDto>.Success(new AcessoConcedidoDto(
            acesso.Valor, acesso.ExpiraEm, renovacao.Valor, sessao.ExpiraEm, usuario.Nome, empresa.RazaoSocial));
    }
}
