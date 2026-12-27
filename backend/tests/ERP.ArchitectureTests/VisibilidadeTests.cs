using ArchUnitNET.xUnitV3;
using Microsoft.EntityFrameworkCore.Migrations;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace ERP.ArchitectureTests;

/// <summary>ADR 0002, seções 2 e 5: os tipos da Infrastructure dos módulos, exceto o registro de DI e as migrations, não são public.</summary>
/// <remarks>
/// O ERP.BuildingBlocks.Infrastructure fica de fora: os mecanismos que os módulos consomem são public (ADR 0002, seção 2).
/// As migrations ficam de fora porque o dotnet ef as gera public; a exceção vale só para quem herda de Migration, não para a
/// pasta (D2 da atividade 4.6).
/// </remarks>
public class VisibilidadeTests
{
    [Fact]
    public void Tipos_da_Infrastructure_nao_sao_public_exceto_o_registro_de_DI_e_as_migrations() =>
        Types().That().ResideInAssemblyMatching(Arquitetura.Infrastructure).And().DoNotHaveName("DependencyInjection")
            .And().AreNotAssignableTo(typeof(Migration))
            .And().DoNotResideInAssemblyMatching(Arquitetura.BuildingBlocks)
            .Should().NotBePublic()
            .Check(Arquitetura.Solucao);
}
