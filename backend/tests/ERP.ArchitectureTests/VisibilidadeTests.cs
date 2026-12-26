using ArchUnitNET.xUnitV3;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace ERP.ArchitectureTests;

/// <summary>ADR 0002, seções 2 e 5: os tipos da Infrastructure dos módulos, exceto o registro de DI, não são public.</summary>
/// <remarks>O ERP.BuildingBlocks.Infrastructure fica de fora: os mecanismos que os módulos consomem são public (ADR 0002, seção 2).</remarks>
public class VisibilidadeTests
{
    [Fact]
    public void Tipos_da_Infrastructure_nao_sao_public_exceto_o_registro_de_DI() =>
        Types().That().ResideInAssemblyMatching(Arquitetura.Infrastructure).And().DoNotHaveName("DependencyInjection")
            .And().DoNotResideInAssemblyMatching(Arquitetura.BuildingBlocks)
            .Should().NotBePublic()
            .WithoutRequiringPositiveResults() // Por enquanto, a Infrastructure só tem o registro de DI.
            .Check(Arquitetura.Solucao);
}
