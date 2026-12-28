namespace ERP.Api.Identidade;

/// <summary>Limite de tentativas de login (RNF-ID-01; D3 da atividade 5.6): 10 por janela, para cada endereço de origem.</summary>
internal sealed class LimiteDeLogin
{
    public const string Politica = "login";

    public const int Tentativas = 10;

    /// <summary>Um minuto, fixo no código por ser regra de negócio; só os testes reduzem a janela, para provar o CA-ID-60.</summary>
    public TimeSpan Janela { get; set; } = TimeSpan.FromMinutes(1);
}
