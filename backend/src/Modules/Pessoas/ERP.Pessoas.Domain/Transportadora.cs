using ERP.SharedKernel;

namespace ERP.Pessoas.Domain;

/// <summary>Papel Transportadora (RN-19): quem entrega as mercadorias da empresa; entidade filha da Pessoa.</summary>
public sealed class Transportadora : Papel
{
    private Transportadora()
    {
    }

    /// <summary>Contato responsável, normalizado (RN-02).</summary>
    public string? ContatoResponsavel { get; private set; }

    /// <summary>Site de rastreio sem os espaços das pontas.</summary>
    public string? SiteRastreio { get; private set; }

    /// <summary>Cria o papel: trata e valida todos os dados e devolve o primeiro erro de cada campo, na ordem dos requisitos.</summary>
    internal static Result<Transportadora> Criar(DadosTransportadora dados)
    {
        ArgumentNullException.ThrowIfNull(dados);

        string? contatoResponsavel = Normalizacao.Normalizar(dados.ContatoResponsavel);
        string? siteRastreio = Normalizacao.TirarEspacosDasPontas(dados.SiteRastreio);

        Error?[] verificacoes =
        [
            Verificacao.TamanhoMaximo(
                contatoResponsavel, 100, nameof(DadosTransportadora.ContatoResponsavel),
                "Transportadora.ContatoResponsavel.TamanhoMaximo", "O contato responsável tem no máximo 100 caracteres."),
            Verificacao.TamanhoMaximo(
                siteRastreio, 150, nameof(DadosTransportadora.SiteRastreio),
                "Transportadora.SiteRastreio.TamanhoMaximo", "O site de rastreio tem no máximo 150 caracteres."),
        ];

        Error[] erros = [.. verificacoes.OfType<Error>()];
        if (erros.Length > 0)
        {
            return Result<Transportadora>.Failure(erros);
        }

        return Result<Transportadora>.Success(new Transportadora
        {
            ContatoResponsavel = contatoResponsavel,
            SiteRastreio = siteRastreio,
        });
    }

    /// <summary>Substitui os dados deste papel pelos de outro, já validado, mantendo o Id e a marca de retirado.</summary>
    /// <remarks>Manter o mesmo objeto preserva o rastreamento do EF Core (Etapa 04).</remarks>
    internal void CopiarDadosDe(Transportadora origem)
    {
        ArgumentNullException.ThrowIfNull(origem);

        ContatoResponsavel = origem.ContatoResponsavel;
        SiteRastreio = origem.SiteRastreio;
    }
}
