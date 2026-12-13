using System;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace RadKit.Revit.Core.Updates;

/// <summary>
/// A downloading response body, read as it arrives so <see cref="UpdateDownloads"/> can report progress and notice a
/// stall (TASK-116). Disposing it disposes the response and the client that sent the request.
/// </summary>
internal sealed class HttpDownloadStream(Stream body, HttpResponseMessage response, HttpClient client) : Stream
{
    /// <summary>The response's Content-Length, when the server sent one.</summary>
    public long? ExpectedLength => response.Content.Headers.ContentLength;

    public override bool CanRead => true;
    public override bool CanSeek => false;
    public override bool CanWrite => false;
    public override long Length => throw new NotSupportedException();
    public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
    public override void Flush() { }
    public override int Read(byte[] buffer, int offset, int count) => body.Read(buffer, offset, count);
    public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
        => body.ReadAsync(buffer, offset, count, cancellationToken);
    public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        => body.ReadAsync(buffer, cancellationToken);
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
    public override void SetLength(long value) => throw new NotSupportedException();
    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            body.Dispose();
            response.Dispose();
            client.Dispose();
        }
        base.Dispose(disposing);
    }
}
