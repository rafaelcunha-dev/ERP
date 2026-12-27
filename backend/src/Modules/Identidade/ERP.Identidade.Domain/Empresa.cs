using ERP.SharedKernel;

namespace ERP.Identidade.Domain;

/// <summary>Empresa usuária do ERP (tenant), cujo Id é o TenantId dos módulos; tabela de plataforma, fora do isolamento, sem ITenantOwned (ADR 0005, seção 2).</summary>
public sealed class Empresa : Entity
{
    private const int TamanhoMinimoRazaoSocial = 3;
    private const int TamanhoMaximoRazaoSocial = 150;

    private static readonly Error _cancelada =
        new("Empresa.Situacao.Cancelada", "A empresa está cancelada e não muda mais de situação.");

    private static readonly Error _jaSuspensa = new("Empresa.Situacao.JaSuspensa", "A empresa já está suspensa.");

    private static readonly Error _jaAtiva = new("Empresa.Situacao.JaAtiva", "A empresa já está ativa.");

    private Empresa(Cnpj cnpj, string razaoSocial)
    {
        Cnpj = cnpj;
        RazaoSocial = razaoSocial;
        Situacao = SituacaoEmpresa.Ativa;
    }

    public Cnpj Cnpj { get; }

    public string RazaoSocial { get; }

    public SituacaoEmpresa Situacao { get; private set; }

    /// <summary>Cadastra a empresa ativa (RN-ID-01 a RN-ID-03), com o primeiro erro de cada campo; a unicidade do CNPJ é verificada fora do domínio.</summary>
    public static Result<Empresa> Cadastrar(string? cnpj, string? razaoSocial)
    {
        Result<Cnpj> cnpjCriado = Cnpj.Criar(cnpj);
        string? razaoSocialNormalizada = Normalizacao.Normalizar(razaoSocial);

        List<Error> erros = [.. cnpjCriado.Errors];
        if (ValidarRazaoSocial(razaoSocialNormalizada) is { } erroRazaoSocial)
        {
            erros.Add(erroRazaoSocial);
        }

        return erros.Count > 0
            ? Result<Empresa>.Failure(erros)
            : Result<Empresa>.Success(new Empresa(cnpjCriado.Value, razaoSocialNormalizada!));
    }

    /// <summary>Suspende a empresa ativa (RN-ID-15).</summary>
    public Result Suspender() => Situacao switch
    {
        SituacaoEmpresa.Cancelada => Result.Failure(_cancelada),
        SituacaoEmpresa.Suspensa => Result.Failure(_jaSuspensa),
        _ => Mudar(SituacaoEmpresa.Suspensa),
    };

    /// <summary>Reativa a empresa suspensa (RN-ID-15).</summary>
    public Result Reativar() => Situacao switch
    {
        SituacaoEmpresa.Cancelada => Result.Failure(_cancelada),
        SituacaoEmpresa.Ativa => Result.Failure(_jaAtiva),
        _ => Mudar(SituacaoEmpresa.Ativa),
    };

    /// <summary>Cancela a empresa ativa ou suspensa; o cancelamento é definitivo (RN-ID-15).</summary>
    public Result Cancelar() => Situacao switch
    {
        SituacaoEmpresa.Cancelada => Result.Failure(_cancelada),
        _ => Mudar(SituacaoEmpresa.Cancelada),
    };

    private Result Mudar(SituacaoEmpresa situacao)
    {
        Situacao = situacao;
        return Result.Success();
    }

    // Tamanho contado após a normalização da RN-02 (RN-ID-02).
    private static Error? ValidarRazaoSocial(string? razaoSocial) => razaoSocial switch
    {
        null => new Error("Empresa.RazaoSocial.Obrigatoria", "A razão social é obrigatória."),
        { Length: < TamanhoMinimoRazaoSocial } => new Error(
            "Empresa.RazaoSocial.TamanhoMinimo",
            $"A razão social tem no mínimo {TamanhoMinimoRazaoSocial} caracteres."),
        { Length: > TamanhoMaximoRazaoSocial } => new Error(
            "Empresa.RazaoSocial.TamanhoMaximo",
            $"A razão social tem no máximo {TamanhoMaximoRazaoSocial} caracteres."),
        _ => null,
    };
}
