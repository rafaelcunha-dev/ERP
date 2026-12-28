using ERP.SharedKernel;

namespace ERP.Identidade.Domain;

/// <summary>Usuário do ERP: pertence a uma única empresa, que nunca muda (RN-ID-06 · INV-ID-01); tabela de plataforma, fora do isolamento, sem ITenantOwned (ADR 0005, seção 2).</summary>
public sealed class Usuario : Entity
{
    private const int TamanhoMinimoNome = 3;
    private const int TamanhoMaximoNome = 150;
    private const int TamanhoMaximoEmail = 80;

    private static readonly Error _empresaCancelada =
        new("Usuario.Empresa.Cancelada", "A empresa está cancelada e não recebe usuários novos.");

    private static readonly Error _jaBloqueado = new("Usuario.Situacao.JaBloqueado", "O usuário já está bloqueado.");

    private static readonly Error _jaAtivo = new("Usuario.Situacao.JaAtivo", "O usuário já está ativo.");

    private Usuario(Guid empresaId, string nome, string email, string hashDaSenha)
    {
        EmpresaId = empresaId;
        Nome = nome;
        Email = email;
        HashDaSenha = hashDaSenha;
        Situacao = SituacaoUsuario.Ativo;
    }

    /// <summary>Id da empresa do usuário, o TenantId do token; definido no cadastro e nunca alterado (INV-ID-01).</summary>
    public Guid EmpresaId { get; }

    public string Nome { get; }

    /// <summary>E-mail de login, guardado como informado após a normalização (RN-ID-05); a unicidade, sem diferença de caixa, é verificada fora do domínio.</summary>
    public string Email { get; }

    /// <summary>Hash da senha, gerado pela Application a partir de uma Senha válida (D4 da atividade 5.4); a senha não é guardada.</summary>
    public string HashDaSenha { get; private set; }

    public SituacaoUsuario Situacao { get; private set; }

    /// <summary>Cadastra o usuário ativo na empresa (RN-ID-04 a RN-ID-08 e RN-ID-15), com o primeiro erro de cada campo, na ordem empresa, nome e e-mail.</summary>
    /// <param name="empresa">Empresa já carregada pela Application (D5 da atividade 5.4).</param>
    /// <param name="nome">Nome do usuário.</param>
    /// <param name="email">E-mail de login.</param>
    /// <param name="hashDaSenha">Hash de uma Senha válida.</param>
    /// <exception cref="ArgumentNullException">Empresa nula.</exception>
    /// <exception cref="ArgumentException">Hash vazio ou só de espaços.</exception>
    public static Result<Usuario> Cadastrar(Empresa empresa, string? nome, string? email, string hashDaSenha)
    {
        ArgumentNullException.ThrowIfNull(empresa);
        ArgumentException.ThrowIfNullOrWhiteSpace(hashDaSenha);

        string? nomeNormalizado = Normalizacao.Normalizar(nome);
        string? emailNormalizado = Normalizacao.Normalizar(email);

        Error[] erros =
        [
            .. new[]
            {
                empresa.Situacao == SituacaoEmpresa.Cancelada ? _empresaCancelada : null,
                ValidarNome(nomeNormalizado),
                ValidarEmail(emailNormalizado),
            }.OfType<Error>(),
        ];

        return erros.Length > 0
            ? Result<Usuario>.Failure(erros)
            : Result<Usuario>.Success(new Usuario(empresa.Id, nomeNormalizado!, emailNormalizado!, hashDaSenha));
    }

    /// <summary>Normaliza o e-mail como no cadastro (RN-ID-05), para a busca do login; null quando não informado.</summary>
    /// <remarks>A diferença entre maiúsculas e minúsculas é ignorada pela collation da coluna, e não aqui (D3 da atividade 5.5).</remarks>
    public static string? NormalizarEmail(string? email) => Normalizacao.Normalizar(email);

    /// <summary>Bloqueia o usuário ativo, em qualquer situação da empresa (RN-ID-16).</summary>
    public Result Bloquear()
    {
        if (Situacao == SituacaoUsuario.Bloqueado)
        {
            return Result.Failure(_jaBloqueado);
        }

        Situacao = SituacaoUsuario.Bloqueado;
        return Result.Success();
    }

    /// <summary>Desbloqueia o usuário bloqueado, em qualquer situação da empresa (RN-ID-16).</summary>
    public Result Desbloquear()
    {
        if (Situacao == SituacaoUsuario.Ativo)
        {
            return Result.Failure(_jaAtivo);
        }

        Situacao = SituacaoUsuario.Ativo;
        return Result.Success();
    }

    /// <summary>Troca o hash da senha e mantém a situação (RN-ID-17); o encerramento das sessões é feito pela Application em cada sessão.</summary>
    /// <param name="hashDaSenha">Hash de uma Senha válida.</param>
    /// <exception cref="ArgumentException">Hash vazio ou só de espaços.</exception>
    public void RedefinirSenha(string hashDaSenha)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(hashDaSenha);

        HashDaSenha = hashDaSenha;
    }

    // Tamanho contado após a normalização da RN-02 (RN-ID-04).
    private static Error? ValidarNome(string? nome) => nome switch
    {
        null => new Error("Usuario.Nome.Obrigatorio", "O nome é obrigatório."),
        { Length: < TamanhoMinimoNome } => new Error(
            "Usuario.Nome.TamanhoMinimo", $"O nome tem no mínimo {TamanhoMinimoNome} caracteres."),
        { Length: > TamanhoMaximoNome } => new Error(
            "Usuario.Nome.TamanhoMaximo", $"O nome tem no máximo {TamanhoMaximoNome} caracteres."),
        _ => null,
    };

    // Ordem da RN-07 dos requisitos do Cadastro de Pessoas: obrigatório, tamanho e formato (RN-ID-05).
    private static Error? ValidarEmail(string? email) => email switch
    {
        null => new Error("Usuario.Email.Obrigatorio", "O e-mail é obrigatório."),
        { Length: > TamanhoMaximoEmail } => new Error(
            "Usuario.Email.TamanhoMaximo", $"O e-mail tem no máximo {TamanhoMaximoEmail} caracteres."),
        { } texto when !FormatoEmail.EhValido(texto) => new Error(
            "Usuario.Email.FormatoInvalido", "O e-mail não está num formato válido."),
        _ => null,
    };
}
