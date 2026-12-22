using ArchUnitNET.xUnitV3;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace ERP.ArchitectureTests;

/// <summary>ADR 0002, seção 5: um módulo não depende de outro, exceto pelo projeto *.Contracts.</summary>
/// <remarks>Com um único módulo, não há pares a verificar.</remarks>
public class FronteiraEntreModulosTests
{
    [Fact]
    public void Modulo_nao_depende_de_outro_modulo_exceto_pelo_Contracts()
    {
        foreach (var modulo in Arquitetura.Modulos)
        {
            foreach (var outro in Arquitetura.Modulos.Where(m => m != modulo))
            {
                Types().That().ResideInNamespaceOrBelow($"ERP.{modulo}")
                    .Should().NotDependOnAny(Types().That()
                        .ResideInNamespaceOrBelow($"ERP.{outro}")
                        .And().DoNotResideInNamespaceOrBelow($"ERP.{outro}.Contracts"))
                    .Check(Arquitetura.Solucao);
            }
        }
    }
}
