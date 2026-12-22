using ArchUnitNET.xUnitV3;
using Microsoft.AspNetCore.Mvc;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace ERP.ArchitectureTests;

/// <summary>ADR 0002, seção 5: os controllers da Api usam só a Application.</summary>
public class ControllersTests
{
    [Fact]
    public void Controllers_nao_usam_tipos_da_Infrastructure() =>
        Types().That().ResideInAssemblyMatching(Arquitetura.Api).And().AreAssignableTo(typeof(ControllerBase))
            .Should().NotDependOnAny(Types().That().ResideInAssemblyMatching(Arquitetura.Infrastructure))
            .WithoutRequiringPositiveResults() // Ainda não há controllers (Etapa 06).
            .Check(Arquitetura.Solucao);
}
