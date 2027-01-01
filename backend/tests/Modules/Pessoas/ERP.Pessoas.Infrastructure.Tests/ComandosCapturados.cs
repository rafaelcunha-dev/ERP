using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace ERP.Pessoas.Infrastructure.Tests;

/// <summary>Guarda o texto de cada comando que o contexto envia ao banco, na ordem, para o teste conferir o SQL (CA-E06-25; D22 da atividade 6.7).</summary>
/// <remarks>Só nos testes: entra pelo <see cref="BancoDeTeste"/>, no contexto que o teste pedir.</remarks>
internal sealed class ComandosCapturados : DbCommandInterceptor
{
    public List<string> Textos { get; } = [];

    // Chamado uma vez por comando, já com o texto pronto, em qualquer tipo de execução, síncrona ou assíncrona.
    public override DbCommand CommandInitialized(CommandEndEventData eventData, DbCommand result)
    {
        ArgumentNullException.ThrowIfNull(result);
        Textos.Add(result.CommandText);
        return base.CommandInitialized(eventData, result);
    }
}
