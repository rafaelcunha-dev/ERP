using ArchUnitNET.xUnitV3;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace ERP.ArchitectureTests;

/// <summary>
/// ADR 0002, seções 1, 5 e 6: o SharedKernel só depende de si mesmo e do .NET; o Domain e a Application
/// não dependem das camadas externas nem dos frameworks; a Infrastructure não depende do ASP.NET Core; e os
/// BuildingBlocks não dependem dos módulos. Os padrões de Application e Infrastructure incluem os BuildingBlocks.
/// </summary>
/// <remarks>Types(true) inclui os tipos de pacotes externos (EF Core, ASP.NET Core), que não são carregados.</remarks>
public class DependenciaEntreCamadasTests
{
    private const string IdentidadeInfrastructure = "ERP.Identidade.Infrastructure,*";

    // NotDependOnAny em vez de OnlyDependOn: no ArchUnitNET 0.13.5, OnlyDependOn com ResideInAssemblyMatching não acusa a violação (verificado na atividade 3.2).
    [Fact]
    public void SharedKernel_so_depende_de_si_mesmo_e_do_System() =>
        Types().That().ResideInAssemblyMatching(Arquitetura.SharedKernel)
            .Should().NotDependOnAny(Types(true).That()
                .DoNotResideInAssemblyMatching(Arquitetura.SharedKernel)
                .And().DoNotResideInNamespaceOrBelow("System"))
            .Check(Arquitetura.Solucao);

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
            .And().DoNotResideInAssemblyMatching(IdentidadeInfrastructure)
            .Should().NotDependOnAny(Types(true).That().ResideInNamespaceOrBelow("Microsoft.AspNetCore"))
            .Check(Arquitetura.Solucao);

    // Exceção do ADR 0005, seção 3: só o namespace exato do PasswordHasher<T>, e só neste projeto (D6 da atividade 5.6).
    [Fact]
    public void Infrastructure_da_Identidade_so_usa_o_hash_de_senha_do_AspNetCore() =>
        Types().That().ResideInAssemblyMatching(IdentidadeInfrastructure)
            .Should().NotDependOnAny(Types(true).That().ResideInNamespaceOrBelow("Microsoft.AspNetCore")
                .And().DoNotResideInNamespace("Microsoft.AspNetCore.Identity"))
            .Check(Arquitetura.Solucao);

    [Fact]
    public void BuildingBlocks_nao_dependem_dos_modulos()
    {
        foreach (var modulo in Arquitetura.Modulos)
        {
            Types().That().ResideInAssemblyMatching(Arquitetura.BuildingBlocks)
                .Should().NotDependOnAny(Types().That().ResideInNamespaceOrBelow($"ERP.{modulo}"))
                .Check(Arquitetura.Solucao);
        }
    }
}
