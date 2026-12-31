using ERP.Pessoas.Domain;

namespace ERP.Pessoas.Application.Tests.Dubles;

/// <summary>Pessoa mínima no modelo de resposta: os handlers não leem os dados, só a devolvem.</summary>
internal static class PessoaDtoDeTeste
{
    public static PessoaDto Minima(Guid id) => new()
    {
        Id = id,
        Versao = "AAAAAAAAB9E=",
        Excluida = false,
        TemFoto = false,
        Tipo = TipoPessoa.Fisica,
        Nome = "Ana Souza",
        Email = "ana@empresa.com",
        IndicadorContribuinte = IndicadorContribuinte.NaoContribuinte,
        ConsumidorFinal = true,
        Situacao = SituacaoPessoa.Ativa,
        Enderecos = [],
        Contatos = [],
        PapeisRetirados = new PapeisDto(),
    };
}
