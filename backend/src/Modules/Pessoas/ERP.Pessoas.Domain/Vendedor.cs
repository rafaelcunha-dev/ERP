using ERP.SharedKernel;

namespace ERP.Pessoas.Domain;

/// <summary>Papel Vendedor (RN-18): quem representa a empresa comercialmente; entidade filha da Pessoa, com situação própria.</summary>
public sealed class Vendedor : Papel
{
    private static readonly Error _codigoJaCadastrado = new(
        "Vendedor.Codigo.JaCadastrado", "O código de vendedor já pertence a outro vendedor.",
        field: nameof(DadosVendedor.Codigo));

    private Vendedor()
    {
    }

    /// <summary>Código sem os espaços das pontas, guardado como informado.</summary>
    public string? Codigo { get; private set; }

    /// <summary>Nome de exibição, normalizado (RN-02).</summary>
    public string? NomeExibicao { get; private set; }

    /// <summary>Comissão padrão em porcentagem.</summary>
    public decimal ComissaoPadrao { get; private set; }

    /// <summary>Meta mensal em reais.</summary>
    public decimal MetaMensal { get; private set; }

    /// <summary>Situação do vendedor; independente da data de inativação e da situação da Pessoa.</summary>
    public bool Ativo { get; private set; }

    public DateOnly? DataAdmissao { get; private set; }

    public DateOnly? DataInativacao { get; private set; }

    /// <summary>Cria o papel: trata e valida todos os dados e devolve o primeiro erro de cada campo, na ordem dos requisitos.</summary>
    /// <param name="dataAtual">Data atual no horário de Brasília, calculada por quem chama.</param>
    /// <param name="codigoEmUso">Resultado da consulta de unicidade da Application (RN-18); ignorado sem código.</param>
    internal static Result<Vendedor> Criar(DadosVendedor dados, DateOnly dataAtual, bool codigoEmUso)
    {
        ArgumentNullException.ThrowIfNull(dados);

        string? codigo = Normalizacao.TirarEspacosDasPontas(dados.Codigo);
        string? nomeExibicao = Normalizacao.Normalizar(dados.NomeExibicao);

        Error?[] verificacoes =
        [
            // A unicidade é a última regra do código, só para o código informado e válido.
            ValidarCodigo(codigo) ?? (codigo is not null && codigoEmUso ? _codigoJaCadastrado : null),
            Verificacao.TamanhoMaximo(
                nomeExibicao, 120, nameof(DadosVendedor.NomeExibicao),
                "Vendedor.NomeExibicao.TamanhoMaximo", "O nome de exibição tem no máximo 120 caracteres."),
            Verificacao.Valor(
                dados.ComissaoPadrao, 100m,
                new Error(
                    "Vendedor.ComissaoPadrao.ForaDoIntervalo", "A comissão padrão deve estar entre 0,00 e 100,00.",
                    field: nameof(DadosVendedor.ComissaoPadrao)),
                new Error(
                    "Vendedor.ComissaoPadrao.CasasDecimais", "A comissão padrão tem no máximo 2 casas decimais.",
                    field: nameof(DadosVendedor.ComissaoPadrao))),
            Verificacao.Valor(
                dados.MetaMensal, Verificacao.ValorMaximoEmReais,
                new Error(
                    "Vendedor.MetaMensal.ForaDoIntervalo", "A meta mensal deve estar entre 0,00 e 9.999.999.999.999,99.",
                    field: nameof(DadosVendedor.MetaMensal)),
                new Error(
                    "Vendedor.MetaMensal.CasasDecimais", "A meta mensal tem no máximo 2 casas decimais.",
                    field: nameof(DadosVendedor.MetaMensal))),
            Verificacao.DataDoPapel(
                dados.DataAdmissao, dataAtual,
                new Error(
                    "Vendedor.DataAdmissao.ForaDoIntervalo",
                    "A data de admissão do vendedor deve estar entre 01/01/1900 e 31/12 do ano seguinte ao atual.",
                    field: nameof(DadosVendedor.DataAdmissao))),
            ValidarDataInativacao(dados.DataInativacao, dados.DataAdmissao, dataAtual),
        ];

        Error[] erros = [.. verificacoes.OfType<Error>()];
        if (erros.Length > 0)
        {
            return Result<Vendedor>.Failure(erros);
        }

        return Result<Vendedor>.Success(new Vendedor
        {
            Codigo = codigo,
            NomeExibicao = nomeExibicao,
            ComissaoPadrao = dados.ComissaoPadrao,
            MetaMensal = dados.MetaMensal,
            Ativo = dados.Ativo ?? true,
            DataAdmissao = dados.DataAdmissao,
            DataInativacao = dados.DataInativacao,
        });
    }

    /// <summary>Substitui os dados deste papel pelos de outro, já validado, mantendo o Id e a marca de retirado.</summary>
    /// <remarks>Manter o mesmo objeto preserva o rastreamento do EF Core (Etapa 04).</remarks>
    internal void CopiarDadosDe(Vendedor origem)
    {
        ArgumentNullException.ThrowIfNull(origem);

        Codigo = origem.Codigo;
        NomeExibicao = origem.NomeExibicao;
        ComissaoPadrao = origem.ComissaoPadrao;
        MetaMensal = origem.MetaMensal;
        Ativo = origem.Ativo;
        DataAdmissao = origem.DataAdmissao;
        DataInativacao = origem.DataInativacao;
    }

    /// <summary>O código sem os espaços das pontas, se informado e válido pelas regras anteriores à unicidade.</summary>
    internal static string? CodigoParaVerificar(DadosVendedor dados)
    {
        ArgumentNullException.ThrowIfNull(dados);

        string? codigo = Normalizacao.TirarEspacosDasPontas(dados.Codigo);
        return ValidarCodigo(codigo) is null ? codigo : null;
    }

    /// <summary>O código guardado que a restauração verifica (RN-27): null com o papel retirado ou sem código (CA-325).</summary>
    internal string? CodigoParaRestaurar => Retirado ? null : Codigo;

    /// <summary>Na restauração (RN-27), recusa o código guardado que já pertence a outro vendedor; o papel retirado e o código não informado não são verificados (CA-325).</summary>
    /// <param name="codigoEmUso">Resultado da consulta de unicidade da Application (RN-18) para o <see cref="CodigoParaRestaurar"/>.</param>
    internal Error? VerificarCodigoNaRestauracao(bool codigoEmUso) =>
        CodigoParaRestaurar is not null && codigoEmUso ? _codigoJaCadastrado : null;

    private static Error? ValidarCodigo(string? codigo) =>
        Verificacao.TamanhoMaximo(
            codigo, 30, nameof(DadosVendedor.Codigo),
            "Vendedor.Codigo.TamanhoMaximo", "O código de vendedor tem no máximo 30 caracteres.");

    // Primeiro a faixa, depois a ordem entre as datas; sem uma das datas (null), a comparação resulta em false.
    private static Error? ValidarDataInativacao(DateOnly? inativacao, DateOnly? admissao, DateOnly dataAtual) =>
        Verificacao.DataDoPapel(
            inativacao, dataAtual,
            new Error(
                "Vendedor.DataInativacao.ForaDoIntervalo",
                "A data de inativação deve estar entre 01/01/1900 e 31/12 do ano seguinte ao atual.",
                field: nameof(DadosVendedor.DataInativacao)))
        ?? (inativacao < admissao
            ? new Error(
                "Vendedor.DataInativacao.AnteriorAdmissao", "A data de inativação não pode ser anterior à data de admissão.",
                field: nameof(DadosVendedor.DataInativacao))
            : null);
}
