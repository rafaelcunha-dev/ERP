namespace ERP.Pessoas.Domain;

/// <summary>Dados informados para um endereço (RN-21 e RN-22), como chegaram: a normalização e a validação ficam na <see cref="Pessoa"/>, no cadastro, na inclusão e na alteração.</summary>
public sealed record DadosEndereco
{
    /// <summary>Finalidade do endereço, como "Matriz" ou "Entrega".</summary>
    public string? NomeLocal { get; init; }

    /// <summary>CEP com oito dígitos, com ou sem hífen (00000-000).</summary>
    public string? Cep { get; init; }

    public string? Logradouro { get; init; }

    /// <summary>Texto livre, como "S/N", "123-A" ou "KM 12".</summary>
    public string? Numero { get; init; }

    public string? Complemento { get; init; }

    public string? Bairro { get; init; }

    public string? Cidade { get; init; }

    /// <summary>Sigla da unidade federativa, em maiúsculas ou minúsculas.</summary>
    public string? Uf { get; init; }

    /// <summary>Código IBGE do município, com 7 dígitos.</summary>
    public string? CodigoIbge { get; init; }

    /// <summary>Marca de principal: na inclusão, troca o principal; na alteração do principal, retirá-la é recusado (RN-22).</summary>
    public bool Principal { get; init; }
}
