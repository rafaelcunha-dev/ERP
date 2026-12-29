using ArchUnitNET.xUnitV3;
using Microsoft.AspNetCore.Mvc;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace ERP.ArchitectureTests;

/// <summary>ADR 0002, seção 5: os controllers da Api usam só a Application.</summary>
public class ControllersTests
{
    // Exige ao menos um controller: o SessoesController da Identidade existe desde a atividade 5.6.
    [Fact]
    public void Controllers_nao_usam_tipos_da_Infrastructure() =>
        Types().That().ResideInAssemblyMatching(Arquitetura.Api).And().AreAssignableTo(typeof(ControllerBase))
            .Should().NotDependOnAny(Types().That().ResideInAssemblyMatching(Arquitetura.Infrastructure))
            .Check(Arquitetura.Solucao);
}
