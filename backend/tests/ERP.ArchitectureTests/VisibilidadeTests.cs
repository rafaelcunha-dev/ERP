using ArchUnitNET.xUnitV3;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace ERP.ArchitectureTests;

/// <summary>ADR 0002, seções 2 e 5: os tipos da Infrastructure, exceto o registro de DI, não são public.</summary>
public class VisibilidadeTests
{
    [Fact]
    public void Tipos_da_Infrastructure_nao_sao_public_exceto_o_registro_de_DI() =>
        Types().That().ResideInAssemblyMatching(Arquitetura.Infrastructure).And().DoNotHaveName("DependencyInjection")
            .Should().NotBePublic()
            .WithoutRequiringPositiveResults() // Por enquanto, a Infrastructure só tem o registro de DI.
            .Check(Arquitetura.Solucao);
}
