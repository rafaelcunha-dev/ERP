using ERP.SharedKernel;

namespace ERP.Pessoas.Domain;

/// <summary>Papel Vendedor (RN-18): quem representa a empresa comercialmente; entidade filha da Pessoa, com situação própria.</summary>
public sealed class Vendedor : Entity
{
    private Vendedor()
    {
    }

    /// <summary>Código sem os espaços das pontas, guardado como informado.</summary>
    public string? Codigo { get; private init; }

    /// <summary>Nome de exibição, normalizado (RN-02).</summary>
    public string? NomeExibicao { get; private init; }

    /// <summary>Comissão padrão em porcentagem.</summary>
    public decimal ComissaoPadrao { get; private init; }

    /// <summary>Meta mensal em reais.</summary>
    public decimal MetaMensal { get; private init; }

    /// <summary>Situação do vendedor; independente da data de inativação e da situação da Pessoa.</summary>
    public bool Ativo { get; private init; }

    public DateOnly? DataAdmissao { get; private init; }

    public DateOnly? DataInativacao { get; private init; }

    /// <summary>Cria o papel: trata e valida todos os dados e devolve o primeiro erro de cada campo, na ordem dos requisitos.</summary>
    /// <param name="dataAtual">Data atual no horário de Brasília, calculada por quem chama.</param>
    internal static Result<Vendedor> Criar(DadosVendedor dados, DateOnly dataAtual)
    {
        ArgumentNullException.ThrowIfNull(dados);

        string? codigo = Normalizacao.TirarEspacosDasPontas(dados.Codigo);
        string? nomeExibicao = Normalizacao.Normalizar(dados.NomeExibicao);

        // Não informado (null) vale o padrão, ativo.
        bool ativo = true;
        if (dados.Ativo != null)
        {
            ativo = dados.Ativo.Value;
        }

        Error?[] verificacoes =
        [
            Verificacao.TamanhoMaximo(
                codigo, 30,
                "Vendedor.Codigo.TamanhoMaximo", "O código de vendedor tem no máximo 30 caracteres."),
            Verificacao.TamanhoMaximo(
                nomeExibicao, 120,
                "Vendedor.NomeExibicao.TamanhoMaximo", "O nome de exibição tem no máximo 120 caracteres."),
            Verificacao.Valor(
                dados.ComissaoPadrao, 100m,
                new Error("Vendedor.ComissaoPadrao.ForaDoIntervalo", "A comissão padrão deve estar entre 0,00 e 100,00."),
                new Error("Vendedor.ComissaoPadrao.CasasDecimais", "A comissão padrão tem no máximo 2 casas decimais.")),
            Verificacao.Valor(
                dados.MetaMensal, Verificacao.ValorMaximoEmReais,
                new Error("Vendedor.MetaMensal.ForaDoIntervalo", "A meta mensal deve estar entre 0,00 e 9.999.999.999.999,99."),
                new Error("Vendedor.MetaMensal.CasasDecimais", "A meta mensal tem no máximo 2 casas decimais.")),
            Verificacao.DataDoPapel(
                dados.DataAdmissao, dataAtual,
                new Error(
                    "Vendedor.DataAdmissao.ForaDoIntervalo",
                    "A data de admissão do vendedor deve estar entre 01/01/1900 e 31/12 do ano seguinte ao atual.")),
            ValidarDataInativacao(dados.DataInativacao, dados.DataAdmissao, dataAtual),
        ];

        Error[] erros = verificacoes.OfType<Error>().ToArray();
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
            Ativo = ativo,
            DataAdmissao = dados.DataAdmissao,
            DataInativacao = dados.DataInativacao,
        });
    }

    // Primeiro a faixa, depois a ordem entre as datas, conferida só quando as duas foram informadas.
    private static Error? ValidarDataInativacao(DateOnly? inativacao, DateOnly? admissao, DateOnly dataAtual)
    {
        Error? foraDaFaixa = Verificacao.DataDoPapel(
            inativacao, dataAtual,
            new Error(
                "Vendedor.DataInativacao.ForaDoIntervalo",
                "A data de inativação deve estar entre 01/01/1900 e 31/12 do ano seguinte ao atual."));
        if (foraDaFaixa != null)
        {
            return foraDaFaixa;
        }

        if (inativacao != null && admissao != null && inativacao < admissao)
        {
            return new Error("Vendedor.DataInativacao.AnteriorAdmissao", "A data de inativação não pode ser anterior à data de admissão.");
        }

        return null;
    }
}
