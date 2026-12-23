namespace ERP.Pessoas.Domain;

/// <summary>Indicador de contribuinte (RN-10). Sem membro 0: o valor 0 significa "não informado" e vale o padrão, não contribuinte.</summary>
public enum IndicadorContribuinte
{
    ContribuinteIcms = 1,
    ContribuinteIsento = 2,
    NaoContribuinte = 3,
}
