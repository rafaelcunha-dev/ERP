using ERP.Identidade.Domain;
using ERP.SharedKernel;

namespace ERP.Identidade.Application.Usuarios;

/// <summary>Cadastra o usuário ativo na empresa indicada pelo CNPJ e devolve o Id dele (RF-ID-04, RN-ID-04 a RN-ID-08 e RN-ID-15; D7 da atividade 5.8).</summary>
/// <remarks>
/// Etapas, cada uma parando na primeira recusa: empresa (obrigatória, forma do CNPJ e encontrada), senha (RN-ID-07), dados do
/// usuário pelo domínio e unicidade do e-mail. O índice único do e-mail é a última garantia, sem tradução própria (D6).
/// </remarks>
public sealed class CadastrarUsuarioHandler(
    IEmpresaRepository empresaRepository,
    IUsuarioRepository usuarioRepository,
    IUnitOfWork unitOfWork,
    IHashDeSenha hashDeSenha)
{
    public async Task<Result<Guid>> ExecutarAsync(CadastrarUsuarioCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        // CA-ID-34: sem o CNPJ, a empresa não foi informada.
        if (string.IsNullOrWhiteSpace(command.Cnpj))
        {
            return Result<Guid>.Failure(ErrosDeCadastro.EmpresaObrigatoria);
        }

        Result<Cnpj> cnpj = Cnpj.Criar(command.Cnpj);
        if (cnpj.IsFailure)
        {
            return Result<Guid>.Failure(cnpj.Errors);
        }

        Empresa? empresa = await empresaRepository.ObterPorCnpjAsync(cnpj.Value, cancellationToken);
        if (empresa is null)
        {
            return Result<Guid>.Failure(ErrosDeCadastro.EmpresaNaoEncontrada);
        }

        Result<Senha> senha = Senha.Criar(command.Senha);
        if (senha.IsFailure)
        {
            return Result<Guid>.Failure(senha.Errors);
        }

        Result<Usuario> cadastro = Usuario.Cadastrar(empresa, command.Nome, command.Email, hashDeSenha.Gerar(senha.Value));
        if (cadastro.IsFailure)
        {
            return Result<Guid>.Failure(cadastro.Errors);
        }

        Usuario usuario = cadastro.Value;
        if (await usuarioRepository.ObterPorEmailAsync(usuario.Email, cancellationToken) is not null)
        {
            return Result<Guid>.Failure(ErrosDeCadastro.EmailJaCadastrado);
        }

        usuarioRepository.Adicionar(usuario);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<Guid>.Success(usuario.Id);
    }
}
