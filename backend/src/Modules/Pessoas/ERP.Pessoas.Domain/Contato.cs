using ERP.SharedKernel;

namespace ERP.Pessoas.Domain;

/// <summary>Contato da pessoa (RN-23): alguém com quem a empresa conversa dentro dela, como o comprador ou o financeiro; entidade filha da Pessoa, sem contato principal.</summary>
public sealed class Contato : Entity, ITenantOwned
{
    private Contato(string nome)
    {
        Nome = nome;
    }

    /// <summary>Nome, normalizado (RN-02); independente do contato responsável da transportadora (RN-19).</summary>
    public string Nome { get; private set; }

    public string? Departamento { get; private set; }

    /// <summary>Guardado como informado, após a normalização; não é único.</summary>
    public string? Email { get; private set; }

    /// <summary>Celular sem a máscara (parênteses, hífen, pontos e espaços).</summary>
    public string? Celular { get; private set; }

    /// <summary>Telefone sem a máscara (parênteses, hífen, pontos e espaços).</summary>
    public string? Telefone { get; private set; }

    /// <summary>Cria o contato: trata e valida todos os dados e devolve o primeiro erro de cada campo, na ordem do formulário.</summary>
    internal static Result<Contato> Criar(DadosContato dados)
    {
        ArgumentNullException.ThrowIfNull(dados);

        string? nome = Normalizacao.Normalizar(dados.Nome);
        string? departamento = Normalizacao.Normalizar(dados.Departamento);
        string? email = Normalizacao.Normalizar(dados.Email);
        string? celular = Normalizacao.Normalizar(dados.Celular);
        string? telefone = Normalizacao.Normalizar(dados.Telefone);

        Error?[] verificacoes =
        [
            ValidarNome(nome),
            Verificacao.TamanhoMaximo(
                departamento, 50, nameof(DadosContato.Departamento),
                "Contato.Departamento.TamanhoMaximo", "O departamento tem no máximo 50 caracteres."),
            ValidarEmail(email),
            Verificacao.TamanhoMaximo(
                celular, 15, nameof(DadosContato.Celular),
                "Contato.Celular.TamanhoMaximo", "O celular do contato tem no máximo 15 caracteres."),
            Verificacao.TamanhoMaximo(
                telefone, 20, nameof(DadosContato.Telefone),
                "Contato.Telefone.TamanhoMaximo", "O telefone do contato tem no máximo 20 caracteres."),
        ];

        Error[] erros = [.. verificacoes.OfType<Error>()];
        if (erros.Length > 0)
        {
            return Result<Contato>.Failure(erros);
        }

        // O tamanho é contado depois da normalização e antes de tirar a máscara (RN-07, CA-462).
        return Result<Contato>.Success(
            new Contato(nome!)
            {
                Departamento = departamento,
                Email = email,
                Celular = Normalizacao.TirarMascaraTelefone(celular),
                Telefone = Normalizacao.TirarMascaraTelefone(telefone),
            });
    }

    /// <summary>Substitui os dados deste contato pelos de outro, já validado, mantendo o Id.</summary>
    /// <remarks>Manter o mesmo objeto preserva o rastreamento do EF Core (Etapa 04).</remarks>
    internal void CopiarDadosDe(Contato origem)
    {
        ArgumentNullException.ThrowIfNull(origem);

        Nome = origem.Nome;
        Departamento = origem.Departamento;
        Email = origem.Email;
        Celular = origem.Celular;
        Telefone = origem.Telefone;
    }

    private static Error? ValidarNome(string? nome) => nome switch
    {
        null => new Error(
            "Contato.Nome.Obrigatorio", "O nome do contato é obrigatório.", field: nameof(DadosContato.Nome)),
        { Length: > 100 } => new Error(
            "Contato.Nome.TamanhoMaximo", "O nome do contato tem no máximo 100 caracteres.",
            field: nameof(DadosContato.Nome)),
        _ => null,
    };

    // Opcional: não informado (null) é aceito; o formato só é conferido dentro do tamanho.
    private static Error? ValidarEmail(string? email) => email switch
    {
        null => null,
        { Length: > 100 } => new Error(
            "Contato.Email.TamanhoMaximo", "O e-mail do contato tem no máximo 100 caracteres.",
            field: nameof(DadosContato.Email)),
        { } texto when !FormatoEmail.EhValido(texto) => new Error(
            "Contato.Email.FormatoInvalido", "O e-mail do contato não está num formato válido.",
            field: nameof(DadosContato.Email)),
        _ => null,
    };
}
