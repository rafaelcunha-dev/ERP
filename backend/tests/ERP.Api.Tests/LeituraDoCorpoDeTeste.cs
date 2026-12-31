using System.Collections.Concurrent;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace ERP.Api.Tests;

/// <summary>
/// Middleware só de teste (D26 da atividade 6.7): a requisição com o cabeçalho de contagem tem o corpo trocado por um fluxo que
/// soma os bytes que a Api leu, consultados pelo valor do cabeçalho, para provar o limite de leitura da foto (CA-E06-22).
/// </summary>
public sealed class LeituraDoCorpoDeTeste : IStartupFilter
{
    public const string Cabecalho = "X-Contagem-Do-Corpo";

    private readonly ConcurrentDictionary<string, CorpoContado> _corpos = new();

    /// <summary>Bytes lidos do corpo da requisição com a contagem dada; consultado depois da resposta, quando a leitura já terminou.</summary>
    public long BytesLidos(string contagem) => _corpos[contagem].Lidos;

    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
    {
        app.Use((HttpContext contexto, RequestDelegate proximo) =>
        {
            // Guardado na entrada: o cliente pode receber a resposta antes de o middleware terminar.
            if (contexto.Request.Headers.TryGetValue(Cabecalho, out var contagem))
            {
                CorpoContado corpo = new(contexto.Request.Body);
                _corpos[contagem.ToString()] = corpo;
                contexto.Request.Body = corpo;
            }

            return proximo(contexto);
        });
        next(app);
    };

    /// <summary>Só leitura, como o corpo da requisição: cada leitura soma os bytes entregues à Api.</summary>
    private sealed class CorpoContado(Stream interno) : Stream
    {
        private long _lidos;

        public long Lidos => Interlocked.Read(ref _lidos);

        public override bool CanRead => true;

        public override bool CanSeek => false;

        public override bool CanWrite => false;

        public override long Length => throw new NotSupportedException();

        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override int Read(byte[] buffer, int offset, int count) => Contar(interno.Read(buffer, offset, count));

        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) =>
            Contar(await interno.ReadAsync(buffer, cancellationToken));

        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
            ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

        public override void Flush()
        {
        }

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        private int Contar(int lidos)
        {
            Interlocked.Add(ref _lidos, lidos);
            return lidos;
        }
    }
}
