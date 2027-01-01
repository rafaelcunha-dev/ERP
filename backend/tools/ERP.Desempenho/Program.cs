// Executor do teste de desempenho (RNF-04; D19 da atividade 6.1 e D1 da atividade 6.10): "gerar" cria a base de referência no
// banco dedicado, e "medir" mede as operações da Api em memória sobre ela. Cada comando entra aqui com a classe que o executa.
if (args is ["gerar"])
{
    return await ERP.Desempenho.GeracaoDaBase.ExecutarAsync();
}

if (args is ["medir"])
{
    return await ERP.Desempenho.MedicaoDasOperacoes.ExecutarAsync();
}

Console.Error.WriteLine("Uso: dotnet run --project backend/tools/ERP.Desempenho -- <gerar|medir>");
return 1;
