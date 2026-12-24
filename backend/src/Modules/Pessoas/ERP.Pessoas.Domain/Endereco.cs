using ERP.SharedKernel;

namespace ERP.Pessoas.Domain;

/// <summary>Endereço da pessoa (RN-21): um local, como a matriz, uma filial ou o local de entrega; entidade filha da Pessoa.</summary>
public sealed class Endereco : Entity
{
    private const int TamanhoCep = 8;
    private const int TamanhoCodigoIbge = 7;

    // As 27 unidades federativas: 26 estados e o Distrito Federal.
    private static readonly HashSet<string> _ufs =
    [
        "AC", "AL", "AP", "AM", "BA", "CE", "DF", "ES", "GO", "MA", "MT", "MS", "MG", "PA",
        "PB", "PR", "PE", "PI", "RJ", "RN", "RS", "RO", "RR", "SC", "SP", "SE", "TO",
    ];

    private Endereco(
        string nomeLocal, string cep, string logradouro, string numero, string bairro, string cidade, string uf)
    {
        NomeLocal = nomeLocal;
        Cep = cep;
        Logradouro = logradouro;
        Numero = numero;
        Bairro = bairro;
        Cidade = cidade;
        Uf = uf;
    }

    /// <summary>Finalidade do endereço, normalizada (RN-02).</summary>
    public string NomeLocal { get; private set; }

    /// <summary>CEP com os oito dígitos, sem o hífen e com os zeros à esquerda.</summary>
    public string Cep { get; private set; }

    public string Logradouro { get; private set; }

    /// <summary>Texto livre, normalizado, como "S/N" ou "KM 12".</summary>
    public string Numero { get; private set; }

    public string? Complemento { get; private set; }

    public string Bairro { get; private set; }

    public string Cidade { get; private set; }

    /// <summary>Sigla da unidade federativa, em maiúsculas.</summary>
    public string Uf { get; private set; }

    /// <summary>Código IBGE do município, com 7 dígitos.</summary>
    public string? CodigoIbge { get; private set; }

    /// <summary>Endereço usado por padrão; só a Pessoa altera a marca, mantendo exatamente um principal (INV-03).</summary>
    public bool Principal { get; internal set; }

    /// <summary>Cria o endereço, ainda secundário: trata e valida todos os dados e devolve o primeiro erro de cada campo, na ordem do formulário.</summary>
    /// <remarks>A marca de principal informada não é lida aqui: quem a aplica é a Pessoa (RN-22).</remarks>
    internal static Result<Endereco> Criar(DadosEndereco dados)
    {
        ArgumentNullException.ThrowIfNull(dados);

        string? nomeLocal = Normalizacao.Normalizar(dados.NomeLocal);
        string? cep = Normalizacao.TirarEspacosDasPontas(dados.Cep);
        string? logradouro = Normalizacao.Normalizar(dados.Logradouro);
        string? numero = Normalizacao.Normalizar(dados.Numero);
        string? complemento = Normalizacao.Normalizar(dados.Complemento);
        string? bairro = Normalizacao.Normalizar(dados.Bairro);
        string? cidade = Normalizacao.Normalizar(dados.Cidade);
        string? uf = Normalizacao.TirarEspacosDasPontas(dados.Uf);
        if (uf != null)
        {
            uf = uf.ToUpperInvariant();
        }

        string? codigoIbge = Normalizacao.TirarEspacosDasPontas(dados.CodigoIbge);
        string? cepSemHifen = TirarHifenDoCep(cep);

        Error?[] verificacoes =
        [
            Obrigatorio(
                nomeLocal, 60, "NomeLocal",
                "O nome do local é obrigatório.", "O nome do local tem no máximo 60 caracteres."),
            ValidarCep(cep, cepSemHifen),
            Obrigatorio(
                logradouro, 150, "Logradouro",
                "O logradouro é obrigatório.", "O logradouro tem no máximo 150 caracteres."),
            Obrigatorio(
                numero, 20, "Numero",
                "O número é obrigatório.", "O número tem no máximo 20 caracteres."),
            Verificacao.TamanhoMaximo(
                complemento, 150,
                "Endereco.Complemento.TamanhoMaximo", "O complemento tem no máximo 150 caracteres."),
            Obrigatorio(
                bairro, 100, "Bairro",
                "O bairro é obrigatório.", "O bairro tem no máximo 100 caracteres."),
            Obrigatorio(
                cidade, 100, "Cidade",
                "A cidade é obrigatória.", "A cidade tem no máximo 100 caracteres."),
            ValidarUf(uf),
            ValidarCodigoIbge(codigoIbge),
        ];

        Error[] erros = verificacoes.OfType<Error>().ToArray();
        if (erros.Length > 0)
        {
            return Result<Endereco>.Failure(erros);
        }

        return Result<Endereco>.Success(
            new Endereco(nomeLocal!, cepSemHifen!, logradouro!, numero!, bairro!, cidade!, uf!)
            {
                Complemento = complemento,
                CodigoIbge = codigoIbge,
            });
    }

    /// <summary>Substitui os dados deste endereço pelos de outro, já validado, mantendo o Id e a marca de principal.</summary>
    /// <remarks>Quem decide a marca é a Pessoa (RN-22); manter o mesmo objeto preserva o rastreamento do EF Core (Etapa 04).</remarks>
    internal void CopiarDadosDe(Endereco origem)
    {
        ArgumentNullException.ThrowIfNull(origem);

        NomeLocal = origem.NomeLocal;
        Cep = origem.Cep;
        Logradouro = origem.Logradouro;
        Numero = origem.Numero;
        Complemento = origem.Complemento;
        Bairro = origem.Bairro;
        Cidade = origem.Cidade;
        Uf = origem.Uf;
        CodigoIbge = origem.CodigoIbge;
    }

    // Campo obrigatório com tamanho máximo: não informado (null) é recusado antes do tamanho.
    private static Error? Obrigatorio(
        string? valor, int maximo, string campo, string mensagemObrigatorio, string mensagemTamanhoMaximo)
    {
        return valor is null
            ? new Error($"Endereco.{campo}.Obrigatorio", mensagemObrigatorio)
            : Verificacao.TamanhoMaximo(valor, maximo, $"Endereco.{campo}.TamanhoMaximo", mensagemTamanhoMaximo);
    }

    // Aceita oito dígitos seguidos ou 00000-000; devolve os oito dígitos, ou null fora do formato.
    private static string? TirarHifenDoCep(string? cep)
    {
        if (cep is null)
        {
            return null;
        }

        string digitos = cep.Length == TamanhoCep + 1 && cep[5] == '-' ? cep.Remove(5, 1) : cep;
        return digitos.Length == TamanhoCep && Verificacao.ContemSoDigitos(digitos) ? digitos : null;
    }

    private static Error? ValidarCep(string? cep, string? cepSemHifen)
    {
        if (cep is null)
        {
            return new Error("Endereco.Cep.Obrigatorio", "O CEP é obrigatório.");
        }

        if (cepSemHifen is null)
        {
            return new Error(
                "Endereco.Cep.Invalido", "O CEP é inválido: informe 8 dígitos, com ou sem hífen (00000-000).");
        }

        return null;
    }

    private static Error? ValidarUf(string? uf)
    {
        if (uf is null)
        {
            return new Error("Endereco.Uf.Obrigatorio", "A UF é obrigatória.");
        }

        if (!_ufs.Contains(uf))
        {
            return new Error("Endereco.Uf.Invalido", "A UF é inválida.");
        }

        return null;
    }

    // Opcional: não informado (null) é aceito.
    private static Error? ValidarCodigoIbge(string? codigoIbge)
    {
        return codigoIbge is not null
            && (codigoIbge.Length != TamanhoCodigoIbge || !Verificacao.ContemSoDigitos(codigoIbge))
            ? new Error(
                "Endereco.CodigoIbge.Invalido", "O código IBGE do município é inválido: informe 7 dígitos.")
            : null;
    }
}
