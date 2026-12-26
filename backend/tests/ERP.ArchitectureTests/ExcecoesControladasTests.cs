using ArchUnitNET.xUnitV3;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace ERP.ArchitectureTests;

/// <summary>ADR 0003, seção 3.5, e ADR 0002, seção 5 (TESTE-08): caminhos que escapam do isolamento, só na lista permitida.</summary>
public class ExcecoesControladasTests
{
    // Chamadas: caminho relativo a backend/, com "/", nome vigiado e justificativa. Cada entrada exige revisão.
    private static readonly ExcecaoPermitida[] _chamadasPermitidas = [];

    // ADO.NET e Dapper: nome completo do tipo. Cada entrada exige justificativa num comentário e revisão.
    private static readonly string[] _tiposPermitidos = [];

    [Fact]
    public void Nao_existem_chamadas_que_escapam_do_isolamento_fora_da_lista_permitida()
    {
        var backend = EncontrarPastaBackend();
        var arquivos = Directory.EnumerateFiles(Path.Combine(backend, "src"), "*.cs", SearchOption.AllDirectories)
            .Select(caminho => Path.GetRelativePath(backend, caminho).Replace('\\', '/'))
            .Where(relativo => !relativo.Split('/').Any(pasta => pasta is "bin" or "obj"))
            .Select(relativo => (relativo, File.ReadAllText(Path.Combine(backend, relativo))))
            .ToList();
        Assert.NotEmpty(arquivos);

        var resultado = VarreduraDeChamadas.Verificar(arquivos, _chamadasPermitidas);

        var falhas = resultado.Proibidas.Select(ocorrencia => ocorrencia.ToString())
            .Concat(resultado.SemUso.Select(entrada => $"{entrada.Arquivo} {entrada.Nome}: entrada da lista permitida sem ocorrência"))
            .ToList();
        if (falhas.Count > 0)
        {
            Assert.Fail("Exceções controladas fora da lista permitida (ADR 0003, seção 3.5):" + Environment.NewLine
                + string.Join(Environment.NewLine, falhas));
        }
    }

    [Theory]
    [InlineData("System.Data")]
    [InlineData("Microsoft.Data.SqlClient")]
    [InlineData("Dapper")]
    public void Tipos_de_producao_nao_usam_ADO_NET_nem_Dapper_fora_da_lista_permitida(string espacoDeNomes)
    {
        var tipos = Types().That().ResideInAssemblyMatching("ERP.*");
        foreach (var permitido in _tiposPermitidos)
        {
            tipos = tipos.And().DoNotHaveFullName(permitido);
        }

        tipos.Should().NotDependOnAnyTypesThat().ResideInNamespaceOrBelow(espacoDeNomes).Check(Arquitetura.Solucao);
    }

    /// <summary>Sobe a partir da pasta de saída dos testes até a pasta que contém o ERP.slnx.</summary>
    private static string EncontrarPastaBackend()
    {
        for (var pasta = new DirectoryInfo(AppContext.BaseDirectory); pasta is not null; pasta = pasta.Parent)
        {
            if (File.Exists(Path.Combine(pasta.FullName, "ERP.slnx")))
            {
                return pasta.FullName;
            }
        }

        throw new InvalidOperationException("ERP.slnx não encontrado acima de " + AppContext.BaseDirectory);
    }
}
