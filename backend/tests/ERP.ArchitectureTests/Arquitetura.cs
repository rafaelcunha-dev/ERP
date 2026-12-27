using System.Reflection;
using Architecture = ArchUnitNET.Domain.Architecture;
using ArchUnitNET.Loader;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore.Migrations;

namespace ERP.ArchitectureTests;

/// <summary>Arquitetura da solução, carregada uma única vez para todos os testes.</summary>
internal static class Arquitetura
{
    // Padrões com curinga, aplicados ao nome completo do assembly ("ERP.Pessoas.Domain, Version=...").
    public const string Api = "ERP.Api,*";
    public const string SharedKernel = "ERP.SharedKernel,*";
    public const string Domain = "ERP.*.Domain,*";
    public const string Application = "ERP.*.Application,*";
    public const string Infrastructure = "ERP.*.Infrastructure,*";
    public const string BuildingBlocks = "ERP.BuildingBlocks.*,*";

    private static readonly string[] _camadasDeModulo = ["Domain", "Application", "Infrastructure", "Contracts"];

    // Projetos compartilhados (ADR 0002, seção 6): os módulos podem usá-los, e eles não são módulos.
    private static readonly string[] _projetosCompartilhados = ["BuildingBlocks", "SharedKernel"];

    /// <summary>Assemblies de produção: os ERP.*.dll da pasta de saída, trazidos pela referência à Api, exceto o dos testes.</summary>
    public static IReadOnlyList<Assembly> Assemblies { get; } = CarregarAssemblies();

    /// <summary>
    /// Assemblies de produção, o do <see cref="ControllerBase"/>, necessário para identificar os controllers, e o da
    /// <see cref="Migration"/>, necessário para identificar as migrations geradas pelo dotnet ef.
    /// </summary>
    public static Architecture Solucao { get; } = new ArchLoader()
        .LoadAssemblies([.. Assemblies, typeof(ControllerBase).Assembly, typeof(Migration).Assembly])
        .Build();

    /// <summary>Módulos, pelo segundo segmento do namespace dos tipos dos assemblies ERP.&lt;Modulo&gt;.&lt;Camada&gt;, exceto os projetos compartilhados.</summary>
    public static IReadOnlyList<string> Modulos { get; } = [.. Assemblies
        .Where(a => a.GetName().Name!.Split('.') is ["ERP", _, var camada] && _camadasDeModulo.Contains(camada))
        .SelectMany(a => a.GetTypes())
        .Select(t => t.Namespace?.Split('.'))
        .Where(partes => partes is ["ERP", var nome, ..] && !_projetosCompartilhados.Contains(nome))
        .Select(partes => partes![1])
        .Distinct()
        .Order()];

    private static List<Assembly> CarregarAssemblies()
    {
        var testes = typeof(Arquitetura).Assembly.GetName().Name;
        return [.. Directory.GetFiles(AppContext.BaseDirectory, "ERP.*.dll")
            .Select(Assembly.LoadFrom)
            .Where(a => a.GetName().Name != testes)];
    }
}
