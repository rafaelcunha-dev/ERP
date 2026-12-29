using ERP.SharedKernel;

namespace ERP.Pessoas.Domain;

/// <summary>Papel Colaborador (RN-20): quem trabalha para a empresa, numa relação operacional; entidade filha da Pessoa. Não é, por si só, um usuário do sistema.</summary>
public sealed class Colaborador : Papel
{
    private Colaborador()
    {
    }

    /// <summary>Cargo ou função, normalizado (RN-02).</summary>
    public string? Cargo { get; private set; }

    /// <summary>Salário em reais; null quando não informado. Dado confidencial (RNF-02).</summary>
    public decimal? Salario { get; private set; }

    public DateOnly? DataAdmissao { get; private set; }

    /// <summary>Cria o papel: trata e valida todos os dados e devolve o primeiro erro de cada campo, na ordem dos requisitos.</summary>
    /// <param name="dataAtual">Data atual no horário de Brasília, calculada por quem chama.</param>
    internal static Result<Colaborador> Criar(DadosColaborador dados, DateOnly dataAtual)
    {
        ArgumentNullException.ThrowIfNull(dados);

        string? cargo = Normalizacao.Normalizar(dados.Cargo);

        Error?[] verificacoes =
        [
            Verificacao.TamanhoMaximo(
                cargo, 150, nameof(DadosColaborador.Cargo),
                "Colaborador.Cargo.TamanhoMaximo", "O cargo tem no máximo 150 caracteres."),
            Verificacao.Valor(
                dados.Salario, Verificacao.ValorMaximoEmReais,
                new Error(
                    "Colaborador.Salario.ForaDoIntervalo", "O salário deve estar entre 0,00 e 9.999.999.999.999,99.",
                    field: nameof(DadosColaborador.Salario)),
                new Error(
                    "Colaborador.Salario.CasasDecimais", "O salário tem no máximo 2 casas decimais.",
                    field: nameof(DadosColaborador.Salario))),
            Verificacao.DataDoPapel(
                dados.DataAdmissao, dataAtual,
                new Error(
                    "Colaborador.DataAdmissao.ForaDoIntervalo",
                    "A data de admissão do colaborador deve estar entre 01/01/1900 e 31/12 do ano seguinte ao atual.",
                    field: nameof(DadosColaborador.DataAdmissao))),
        ];

        Error[] erros = [.. verificacoes.OfType<Error>()];
        if (erros.Length > 0)
        {
            return Result<Colaborador>.Failure(erros);
        }

        return Result<Colaborador>.Success(new Colaborador
        {
            Cargo = cargo,
            Salario = dados.Salario,
            DataAdmissao = dados.DataAdmissao,
        });
    }

    /// <summary>Substitui os dados deste papel pelos de outro, já validado, mantendo o Id e a marca de retirado.</summary>
    /// <remarks>Manter o mesmo objeto preserva o rastreamento do EF Core (Etapa 04).</remarks>
    internal void CopiarDadosDe(Colaborador origem)
    {
        ArgumentNullException.ThrowIfNull(origem);

        Cargo = origem.Cargo;
        Salario = origem.Salario;
        DataAdmissao = origem.DataAdmissao;
    }
}
