namespace ERP.Pessoas.Domain;

/// <summary>Dados informados para o papel Transportadora (RN-19), como chegaram: a validação fica em <see cref="Pessoa.Cadastrar"/>.</summary>
public sealed record DadosTransportadora
{
    /// <summary>Contato responsável na transportadora (gerente ou operacional).</summary>
    public string? ContatoResponsavel { get; init; }

    /// <summary>Site de rastreio, sem validação de formato de URL.</summary>
    public string? SiteRastreio { get; init; }
}
