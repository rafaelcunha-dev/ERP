// Executor do teste de desempenho (RNF-04; D19 da atividade 6.1 e D1 da atividade 6.10): "gerar" cria a base de referência no
// banco dedicado, e "medir" mede as operações da Api em memória sobre ela. Cada comando entra aqui com a classe que o executa.
Console.Error.WriteLine("Uso: dotnet run --project backend/tools/ERP.Desempenho -- <gerar|medir>");
return 1;
