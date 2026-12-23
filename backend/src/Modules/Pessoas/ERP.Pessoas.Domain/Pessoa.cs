using ERP.SharedKernel;

namespace ERP.Pessoas.Domain;

/// <summary>Pessoa física ou jurídica com a qual a empresa se relaciona; raiz do agregado.</summary>
public sealed class Pessoa : Entity
{
    private const string Isento = "ISENTO";
    private static readonly DateOnly _dataMinima = new(1800, 1, 1);

    private Pessoa(TipoPessoa tipo, string nome)
    {
        Tipo = tipo;
        Nome = nome;
    }

    public TipoPessoa Tipo { get; }

    /// <summary>Nome (pessoa física) ou razão social (pessoa jurídica), normalizado.</summary>
    public string Nome { get; }

    /// <summary>Nome fantasia (pessoa jurídica) ou apelido (pessoa física).</summary>
    public string? NomeFantasia { get; private init; }

    /// <summary>RG (pessoa física) ou inscrição estadual (pessoa jurídica); "ISENTO" quando há isenção.</summary>
    public string? RgInscricaoEstadual { get; private init; }

    public bool IsentoInscricaoEstadual { get; private init; }

    /// <summary>Data de nascimento (pessoa física) ou de fundação (pessoa jurídica).</summary>
    public DateOnly? DataNascimentoFundacao { get; private init; }

    /// <summary>CPF (pessoa física) ou CNPJ (pessoa jurídica).</summary>
    public Documento? Documento { get; private init; }

    /// <summary>Cadastra uma pessoa: normaliza e valida todos os dados e devolve o primeiro erro de cada campo, na ordem dos requisitos.</summary>
    /// <param name="dataAtual">Data atual no horário de Brasília (RN-06), calculada por quem chama.</param>
    public static Result<Pessoa> Cadastrar(DadosCadastroPessoa dados, DateOnly dataAtual)
    {
        ArgumentNullException.ThrowIfNull(dados);

        string? nome = Normalizacao.Normalizar(dados.Nome);
        string? nomeFantasia = Normalizacao.Normalizar(dados.NomeFantasia);
        string? rgInscricaoEstadual = dados.IsentoInscricaoEstadual
            ? Isento
            : Normalizacao.Normalizar(dados.RgInscricaoEstadual);
        (Documento? documento, Error? erroDocumento) = CriarDocumento(dados.Tipo, dados.Documento);

        Error?[] verificacoes =
        [
            ValidarTipo(dados.Tipo),
            ValidarNome(nome),
            ValidarTamanhoMaximo(
                nomeFantasia, 150,
                "Pessoa.NomeFantasia.TamanhoMaximo", "O nome fantasia ou apelido tem no máximo 150 caracteres."),
            dados.IsentoInscricaoEstadual
                ? null
                : ValidarTamanhoMaximo(
                    rgInscricaoEstadual, 25,
                    "Pessoa.RgInscricaoEstadual.TamanhoMaximo", "O RG ou inscrição estadual tem no máximo 25 caracteres."),
            ValidarDataNascimentoFundacao(dados.DataNascimentoFundacao, dataAtual),
            erroDocumento,
        ];

        Error[] erros = [.. verificacoes.OfType<Error>()];
        if (erros.Length > 0)
        {
            return Result<Pessoa>.Failure(erros);
        }

        return Result<Pessoa>.Success(new Pessoa(dados.Tipo, nome!)
        {
            NomeFantasia = nomeFantasia,
            RgInscricaoEstadual = rgInscricaoEstadual,
            IsentoInscricaoEstadual = dados.IsentoInscricaoEstadual,
            DataNascimentoFundacao = dados.DataNascimentoFundacao,
            Documento = documento,
        });
    }

    private static Error? ValidarTipo(TipoPessoa tipo) => tipo switch
    {
        _ when tipo == 0 => new Error("Pessoa.Tipo.Obrigatorio", "O tipo de pessoa é obrigatório."),
        _ when !Enum.IsDefined(tipo) => new Error("Pessoa.Tipo.Invalido", "O tipo de pessoa é inválido."),
        _ => null,
    };

    private static Error? ValidarNome(string? nome) => nome switch
    {
        null => new Error("Pessoa.Nome.Obrigatorio", "O nome ou razão social é obrigatório."),
        { Length: < 3 } => new Error("Pessoa.Nome.TamanhoMinimo", "O nome ou razão social tem no mínimo 3 caracteres."),
        { Length: > 150 } => new Error("Pessoa.Nome.TamanhoMaximo", "O nome ou razão social tem no máximo 150 caracteres."),
        _ => null,
    };

    private static Error? ValidarTamanhoMaximo(string? valor, int maximo, string codigo, string mensagem) =>
        valor?.Length > maximo ? new Error(codigo, mensagem) : null;

    // Data não informada (null) não entra nas comparações: ambas resultam em false.
    private static Error? ValidarDataNascimentoFundacao(DateOnly? data, DateOnly dataAtual) =>
        data < _dataMinima || data > dataAtual
            ? new Error(
                "Pessoa.DataNascimentoFundacao.ForaDoIntervalo",
                "A data de nascimento ou fundação deve estar entre 01/01/1800 e a data atual.")
            : null;

    // Sem tipo válido não se sabe se o documento é CPF ou CNPJ: só o erro do tipo é informado.
    private static (Documento? Documento, Error? Erro) CriarDocumento(TipoPessoa tipo, string? texto)
    {
        if (!Enum.IsDefined(tipo) || Documento.EstaVazio(texto))
        {
            return (null, null);
        }

        Result<Documento> resultado = tipo == TipoPessoa.Fisica
            ? Documento.CriarCpf(texto!)
            : Documento.CriarCnpj(texto!);

        return resultado.IsSuccess ? (resultado.Value, null) : (null, resultado.Errors[0]);
    }
}
