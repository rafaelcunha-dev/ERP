namespace ERP.ArchitectureTests;

/// <summary>ADR 0002, seção 5: não existe IgnoreQueryFilters() fora da lista permitida.</summary>
/// <remarks>
/// Varredura do código-fonte, porque a regra trata de uma chamada de método, e não de uma dependência de tipo.
/// A busca é textual: uma menção em comentário também conta.
/// </remarks>
public class IgnoreQueryFiltersTests
{
    // Caminhos relativos a backend/, com "/". Cada entrada exige justificativa num comentário e revisão.
    private static readonly string[] _permitidos = [];

    [Fact]
    public void Nao_existe_IgnoreQueryFilters_fora_da_lista_permitida()
    {
        var backend = EncontrarPastaBackend();
        var ocorrencias = Directory.EnumerateFiles(Path.Combine(backend, "src"), "*.cs", SearchOption.AllDirectories)
            .Select(caminho => Path.GetRelativePath(backend, caminho).Replace('\\', '/'))
            .Where(relativo => !relativo.Split('/').Any(pasta => pasta is "bin" or "obj"))
            .Where(relativo => !_permitidos.Contains(relativo))
            .SelectMany(relativo => File.ReadLines(Path.Combine(backend, relativo))
                .Select((linha, indice) => (Arquivo: relativo, Linha: indice + 1, Texto: linha)))
            .Where(ocorrencia => ocorrencia.Texto.Contains("IgnoreQueryFilters(", StringComparison.Ordinal))
            .Select(ocorrencia => $"{ocorrencia.Arquivo}:{ocorrencia.Linha}")
            .ToList();

        if (ocorrencias.Count > 0)
        {
            Assert.Fail("IgnoreQueryFilters() fora da lista permitida:" + Environment.NewLine
                + string.Join(Environment.NewLine, ocorrencias));
        }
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
