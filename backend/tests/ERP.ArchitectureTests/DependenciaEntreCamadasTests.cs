using ArchUnitNET.xUnitV3;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace ERP.ArchitectureTests;

/// <summary>
/// ADR 0002, seções 1 e 5: o Domain e a Application não dependem das camadas externas nem dos frameworks,
/// e a Infrastructure não depende do ASP.NET Core.
/// </summary>
/// <remarks>Types(true) inclui os tipos de pacotes externos (EF Core, ASP.NET Core), que não são carregados.</remarks>
public class DependenciaEntreCamadasTests
{
    [Fact]
    public void Domain_nao_depende_de_EF_Core_AspNetCore_Application_nem_Infrastructure() =>
        Types().That().ResideInAssemblyMatching(Arquitetura.Domain)
            .Should().NotDependOnAny(Types(true).That()
                .ResideInNamespaceOrBelow("Microsoft.EntityFrameworkCore")
                .Or().ResideInNamespaceOrBelow("Microsoft.AspNetCore")
                .Or().ResideInAssemblyMatching(Arquitetura.Application)
                .Or().ResideInAssemblyMatching(Arquitetura.Infrastructure))
            .WithoutRequiringPositiveResults() // O Domain ainda não tem tipos (Etapa 03).
            .Check(Arquitetura.Solucao);

    [Fact]
    public void Application_nao_depende_de_EF_Core_AspNetCore_nem_Infrastructure() =>
        Types().That().ResideInAssemblyMatching(Arquitetura.Application)
            .Should().NotDependOnAny(Types(true).That()
                .ResideInNamespaceOrBelow("Microsoft.EntityFrameworkCore")
                .Or().ResideInNamespaceOrBelow("Microsoft.AspNetCore")
                .Or().ResideInAssemblyMatching(Arquitetura.Infrastructure))
            .Check(Arquitetura.Solucao);

    [Fact]
    public void Infrastructure_nao_depende_de_AspNetCore() =>
        Types().That().ResideInAssemblyMatching(Arquitetura.Infrastructure)
            .Should().NotDependOnAny(Types(true).That().ResideInNamespaceOrBelow("Microsoft.AspNetCore"))
            .Check(Arquitetura.Solucao);
}
