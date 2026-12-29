namespace ERP.ArchitectureTests;

/// <summary>CA-E05-01: módulos reconhecidos pelas regras de camadas, de visibilidade e de fronteira (ADR 0002, seção 5).</summary>
/// <remarks>Um módulo fora da lista ficaria fora dessas regras sem nenhum teste falhar; cada módulo novo atualiza a lista esperada.</remarks>
public class ModulosTests
{
    [Fact]
    public void Modulos_reconhecidos_sao_Identidade_e_Pessoas()
    {
        string[] esperados = ["Identidade", "Pessoas"];

        Assert.Equal(esperados, Arquitetura.Modulos);
    }
}
