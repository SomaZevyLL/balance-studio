using System.Buffers;
using System.Collections.Specialized;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace BalanceStudio;

/// <summary>
/// Thin transport-agnostic HTTP request/response abstraction so WebEditorServer
/// can run identically on HttpListener (HTTP.sys) or the TcpListener HTTP/1.1 fallback.
/// </summary>
public sealed class StudioHttpContext
{
    public StudioHttpRequest Request { get; }
    public StudioHttpResponse Response { get; }

    internal StudioHttpContext(StudioHttpRequest request, StudioHttpResponse response)
    {
        Request = request;
        Response = response;
    }

    public static StudioHttpContext FromHttpListener(HttpListenerContext ctx) =>
        new(new ListenerHttpRequest(ctx.Request), new ListenerHttpResponse(ctx.Response));

    public static implicit operator StudioHttpContext(HttpListenerContext ctx) =>
        FromHttpListener(ctx);

    internal static async Task<StudioHttpContext> ParseFromTcpAsync(TcpClient client, int maxBodyBytes, CancellationToken ct)
    {
        var stream = client.GetStream();
        var localEp = client.Client.LocalEndPoint as IPEndPoint;
        var remoteEp = client.Client.RemoteEndPoint as IPEndPoint;
        var request = await ParseRequestFromStreamAsync(stream, maxBodyBytes, ct, localEp, remoteEp).ConfigureAwait(false);
        var response = new TcpHttpResponse(client, stream);
        return new StudioHttpContext(request, response);
    }

    internal static async Task<StudioHttpRequest> ParseRequestFromStreamAsync(
        Stream stream,
        int maxBodyBytes,
        CancellationToken ct,
        IPEndPoint? localEp = null,
        IPEndPoint? remoteEp = null)
    {
        var (headerBytes, leftover) = await ReadHeaderBlockAsync(stream, maxHeaderBytes: 64 * 1024, ct).ConfigureAwait(false);
        string headerText = Encoding.Latin1.GetString(headerBytes);
        string[] lines = headerText.Split(["\r\n", "\n"], StringSplitOptions.None);
        if (lines.Length == 0 || string.IsNullOrWhiteSpace(lines[0]))
            throw new StudioHttpProtocolException(400, "Empty request line");

        string[] reqParts = lines[0].Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (reqParts.Length < 3 || !reqParts[2].StartsWith("HTTP/", StringComparison.OrdinalIgnoreCase))
            throw new StudioHttpProtocolException(400, "Malformed request line");

        string method = reqParts[0].Trim().ToUpperInvariant();
        string rawTarget = reqParts[1].Trim();
        var headers = new NameValueCollection(StringComparer.OrdinalIgnoreCase);
        var cookies = new CookieCollection();

        for (int i = 1; i < lines.Length; i++)
        {
            string line = lines[i];
            if (line.Length == 0) continue;
            int colon = line.IndexOf(':');
            if (colon <= 0) continue;
            string name = line[..colon].Trim();
            string value = line[(colon + 1)..].Trim();
            if (name.Length == 0) continue;

            if (string.Equals(name, "Cookie", StringComparison.OrdinalIgnoreCase))
            {
                string? existing = headers["Cookie"];
                headers["Cookie"] = string.IsNullOrEmpty(existing) ? value : existing + "; " + value;
                ParseCookies(value, cookies);
            }
            else
            {
                headers.Add(name, value);
            }
        }

        Uri url = BuildRequestUri(rawTarget, headers["Host"], localEp?.Port ?? 0);
        NameValueCollection query = ParseQueryString(url.Query);

        var bodyStream = new MemoryStream();
        long contentLength = await ReadBodyAsync(stream, leftover, headers, bodyStream, maxBodyBytes, ct).ConfigureAwait(false);
        bodyStream.Position = 0;

        return new TcpHttpRequest(method, url, query, headers, cookies, contentLength, headers["Content-Type"], bodyStream, localEp, remoteEp);
    }

    internal static async Task WriteProtocolErrorAsync(TcpClient client, int status, string message)
    {
        try
        {
            var stream = client.GetStream();
            byte[] body = Encoding.UTF8.GetBytes($"{{\"ok\":false,\"error\":\"{EscapeJson(message)}\"}}");
            string reason = ReasonPhrase(status);
            string head = $"HTTP/1.1 {status} {reason}\r\n"
                + "Content-Type: application/json; charset=utf-8\r\n"
                + $"Content-Length: {body.Length}\r\n"
                + "Cache-Control: no-store\r\n"
                + "Connection: close\r\n\r\n";
            byte[] headBytes = Encoding.ASCII.GetBytes(head);
            await stream.WriteAsync(headBytes).ConfigureAwait(false);
            await stream.WriteAsync(body).ConfigureAwait(false);
            await stream.FlushAsync().ConfigureAwait(false);
        }
        catch { }
        finally
        {
            try { client.Close(); } catch { }
        }
    }

    static string EscapeJson(string s) =>
        s.Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("\"", "\\\"", StringComparison.Ordinal)
            .Replace("\r", " ", StringComparison.Ordinal)
            .Replace("\n", " ", StringComparison.Ordinal);

    static async Task<(byte[] HeaderBytes, byte[] Leftover)> ReadHeaderBlockAsync(Stream stream, int maxHeaderBytes, CancellationToken ct)
    {
        // Never read past maxHeaderBytes + 4 ("\r\n\r\n") before finding the header terminator.
        int maxBuffer = maxHeaderBytes + 4;
        byte[] buf = new byte[4096];
        using var acc = new MemoryStream();
        while (true)
        {
            int remainingBudget = maxBuffer - (int)acc.Length;
            if (remainingBudget <= 0)
                throw new StudioHttpProtocolException(431, "Request header fields too large");

            int toRead = Math.Min(buf.Length, remainingBudget);
            int read = await stream.ReadAsync(buf.AsMemory(0, toRead), ct).ConfigureAwait(false);
            if (read == 0)
                throw new EndOfStreamException("Connection closed before HTTP headers completed");

            acc.Write(buf, 0, read);
            byte[] data = acc.GetBuffer();
            int len = (int)acc.Length;

            int headerEnd = FindHeaderEnd(data, len, out int delimLen);
            if (headerEnd >= 0)
            {
                if (headerEnd > maxHeaderBytes)
                    throw new StudioHttpProtocolException(431, "Request header fields too large");

                byte[] headerBytes = new byte[headerEnd];
                Buffer.BlockCopy(data, 0, headerBytes, 0, headerEnd);
                int leftoverStart = headerEnd + delimLen;
                int leftoverLen = len - leftoverStart;
                byte[] leftover = leftoverLen > 0 ? new byte[leftoverLen] : [];
                if (leftoverLen > 0)
                    Buffer.BlockCopy(data, leftoverStart, leftover, 0, leftoverLen);
                return (headerBytes, leftover);
            }

            if (len >= maxBuffer)
                throw new StudioHttpProtocolException(431, "Request header fields too large");
        }
    }

    static int FindHeaderEnd(byte[] data, int len, out int delimLen)
    {
        for (int i = 0; i < len - 1; i++)
        {
            if (data[i] == '\r' && i + 3 < len && data[i + 1] == '\n' && data[i + 2] == '\r' && data[i + 3] == '\n')
            {
                delimLen = 4;
                return i;
            }
            if (data[i] == '\n' && data[i + 1] == '\n')
            {
                delimLen = 2;
                return i;
            }
        }
        delimLen = 0;
        return -1;
    }

    static async Task<long> ReadBodyAsync(
        Stream stream,
        byte[] leftover,
        NameValueCollection headers,
        MemoryStream dest,
        int maxBodyBytes,
        CancellationToken ct)
    {
        string[]? teValues = headers.GetValues("Transfer-Encoding");
        string[]? clValues = headers.GetValues("Content-Length");
        bool hasTe = teValues is { Length: > 0 } && teValues.Any(v => !string.IsNullOrWhiteSpace(v));
        bool hasCl = clValues is { Length: > 0 } && clValues.Any(v => !string.IsNullOrWhiteSpace(v));

        if (hasTe && hasCl)
            throw new StudioHttpProtocolException(400, "Conflicting Transfer-Encoding and Content-Length headers");

        if (hasTe)
        {
            string teJoined = string.Join(",", teValues!);
            if (!teJoined.Contains("chunked", StringComparison.OrdinalIgnoreCase))
                throw new StudioHttpProtocolException(400, "Unsupported Transfer-Encoding");

            await SendContinueIfExpectedAsync(stream, headers, ct).ConfigureAwait(false);
            var reader = new PrefixedByteReader(stream, leftover);
            while (true)
            {
                string sizeLine = await reader.ReadLineAsync(8192, ct).ConfigureAwait(false);
                int semi = sizeLine.IndexOf(';');
                if (semi >= 0) sizeLine = sizeLine[..semi];
                sizeLine = sizeLine.Trim();
                if (!int.TryParse(sizeLine, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int chunkSize) || chunkSize < 0)
                    throw new StudioHttpProtocolException(400, "Invalid chunk size");
                if (chunkSize == 0)
                {
                    // Consume optional trailer lines until empty line.
                    while (true)
                    {
                        string trailer = await reader.ReadLineAsync(8192, ct).ConfigureAwait(false);
                        if (trailer.Length == 0) break;
                    }
                    break;
                }
                if (dest.Length + chunkSize > maxBodyBytes)
                    throw new StudioHttpProtocolException(413, "Request body too large");

                await reader.CopyExactAsync(dest, chunkSize, ct).ConfigureAwait(false);
                await reader.ExpectCrLfAsync(ct).ConfigureAwait(false);
            }
            return dest.Length;
        }

        if (!hasCl)
            return 0;

        long? parsedLength = null;
        foreach (string rawHeader in clValues!)
        {
            foreach (string part in rawHeader.Split(','))
            {
                string token = part.Trim();
                if (token.Length == 0
                    || !long.TryParse(token, NumberStyles.None, CultureInfo.InvariantCulture, out long val)
                    || val < 0)
                    throw new StudioHttpProtocolException(400, "Invalid Content-Length");

                if (parsedLength is null)
                    parsedLength = val;
                else if (parsedLength.Value != val)
                    throw new StudioHttpProtocolException(400, "Conflicting Content-Length headers");
            }
        }

        long contentLength = parsedLength ?? 0;
        if (contentLength > maxBodyBytes)
            throw new StudioHttpProtocolException(413, "Request body too large");
        if (contentLength == 0)
            return 0;

        await SendContinueIfExpectedAsync(stream, headers, ct).ConfigureAwait(false);

        int takeFromLeftover = (int)Math.Min(leftover.Length, contentLength);
        if (takeFromLeftover > 0)
            dest.Write(leftover, 0, takeFromLeftover);

        long remaining = contentLength - takeFromLeftover;
        if (remaining > 0)
        {
            byte[] buf = ArrayPool<byte>.Shared.Rent((int)Math.Min(16384, remaining));
            try
            {
                while (remaining > 0)
                {
                    int toRead = (int)Math.Min(buf.Length, remaining);
                    int got = await stream.ReadAsync(buf.AsMemory(0, toRead), ct).ConfigureAwait(false);
                    if (got == 0)
                        throw new EndOfStreamException("Connection closed before HTTP body completed");
                    dest.Write(buf, 0, got);
                    remaining -= got;
                }
            }
            finally
            {
                ArrayPool<byte>.Shared.Return(buf);
            }
        }
        return contentLength;
    }

    static async Task SendContinueIfExpectedAsync(Stream stream, NameValueCollection headers, CancellationToken ct)
    {
        if (string.Equals(headers["Expect"], "100-continue", StringComparison.OrdinalIgnoreCase) && stream.CanWrite)
        {
            byte[] cont = "HTTP/1.1 100 Continue\r\n\r\n"u8.ToArray();
            await stream.WriteAsync(cont, ct).ConfigureAwait(false);
            await stream.FlushAsync(ct).ConfigureAwait(false);
        }
    }

    static Uri BuildRequestUri(string rawTarget, string? hostHeader, int localPort)
    {
        if ((rawTarget.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
            || rawTarget.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            && Uri.TryCreate(rawTarget, UriKind.Absolute, out var abs))
        {
            return abs;
        }

        string safeHost = !string.IsNullOrWhiteSpace(hostHeader) ? hostHeader.Trim() : $"127.0.0.1:{localPort}";
        string pathAndQuery = rawTarget.StartsWith('/') ? rawTarget : "/" + rawTarget;
        if (Uri.TryCreate($"http://{safeHost}{pathAndQuery}", UriKind.Absolute, out var built))
            return built;

        string fallbackHost = localPort > 0 ? $"127.0.0.1:{localPort}" : "127.0.0.1";
        if (Uri.TryCreate($"http://{fallbackHost}{pathAndQuery}", UriKind.Absolute, out var fallback))
            return fallback;

        throw new StudioHttpProtocolException(400, "Invalid request URI");
    }

    static NameValueCollection ParseQueryString(string query)
    {
        var result = new NameValueCollection(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrEmpty(query)) return result;
        string trimmed = query[0] == '?' ? query[1..] : query;
        if (trimmed.Length == 0) return result;

        foreach (string part in trimmed.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            int eq = part.IndexOf('=');
            if (eq >= 0)
            {
                string k = DecodeQueryComponent(part[..eq]);
                string v = DecodeQueryComponent(part[(eq + 1)..]);
                result.Add(k, v);
            }
            else
            {
                result.Add(null, DecodeQueryComponent(part));
            }
        }
        return result;
    }

    static string DecodeQueryComponent(string raw)
    {
        try { return Uri.UnescapeDataString(raw.Replace('+', ' ')); }
        catch { return raw.Replace('+', ' '); }
    }

    static void ParseCookies(string headerValue, CookieCollection target)
    {
        foreach (string pair in headerValue.Split(';'))
        {
            int eq = pair.IndexOf('=');
            if (eq <= 0) continue;
            string name = pair[..eq].Trim();
            string value = pair[(eq + 1)..].Trim();
            if (name.Length == 0) continue;
            try { target.Add(new Cookie(name, value)); }
            catch { /* Ignore cookies rejected by System.Net.Cookie; raw Headers["Cookie"] remains intact. */ }
        }
    }

    internal static string ReasonPhrase(int status) => status switch
    {
        200 => "OK",
        201 => "Created",
        204 => "No Content",
        304 => "Not Modified",
        400 => "Bad Request",
        401 => "Unauthorized",
        403 => "Forbidden",
        404 => "Not Found",
        405 => "Method Not Allowed",
        413 => "Payload Too Large",
        431 => "Request Header Fields Too Large",
        500 => "Internal Server Error",
        503 => "Service Unavailable",
        _ => "Status",
    };

    sealed class PrefixedByteReader(Stream stream, byte[] prefix)
    {
        readonly byte[] _prefix = prefix;
        int _pos;

        async Task<int> ReadByteAsync(CancellationToken ct)
        {
            if (_pos < _prefix.Length)
                return _prefix[_pos++];
            byte[] single = new byte[1];
            int got = await stream.ReadAsync(single.AsMemory(), ct).ConfigureAwait(false);
            return got == 0 ? -1 : single[0];
        }

        public async Task ExpectCrLfAsync(CancellationToken ct)
        {
            int cr = await ReadByteAsync(ct).ConfigureAwait(false);
            int lf = await ReadByteAsync(ct).ConfigureAwait(false);
            if (cr < 0 || lf < 0)
                throw new EndOfStreamException("Unexpected EOF while reading HTTP chunk terminator");
            if (cr != '\r' || lf != '\n')
                throw new StudioHttpProtocolException(400, "Invalid chunk terminator");
        }

        public async Task<string> ReadLineAsync(int maxLen, CancellationToken ct)
        {
            var sb = new StringBuilder();
            while (true)
            {
                int b = await ReadByteAsync(ct).ConfigureAwait(false);
                if (b < 0)
                    throw new EndOfStreamException("Unexpected EOF while reading HTTP chunk line");
                if (b == '\n')
                {
                    if (sb.Length > 0 && sb[^1] == '\r')
                        sb.Length--;
                    return sb.ToString();
                }
                if (sb.Length >= maxLen)
                    throw new StudioHttpProtocolException(400, "HTTP chunk line too long");
                sb.Append((char)b);
            }
        }

        public async Task CopyExactAsync(MemoryStream dest, int count, CancellationToken ct)
        {
            int fromPrefix = Math.Min(count, _prefix.Length - _pos);
            if (fromPrefix > 0)
            {
                dest.Write(_prefix, _pos, fromPrefix);
                _pos += fromPrefix;
                count -= fromPrefix;
            }
            if (count <= 0) return;

            byte[] buf = ArrayPool<byte>.Shared.Rent(Math.Min(16384, count));
            try
            {
                while (count > 0)
                {
                    int got = await stream.ReadAsync(buf.AsMemory(0, Math.Min(buf.Length, count)), ct).ConfigureAwait(false);
                    if (got == 0)
                        throw new EndOfStreamException("Unexpected EOF while reading HTTP chunk data");
                    dest.Write(buf, 0, got);
                    count -= got;
                }
            }
            finally
            {
                ArrayPool<byte>.Shared.Return(buf);
            }
        }
    }
}

internal sealed class StudioHttpProtocolException(int statusCode, string message) : IOException(message)
{
    public int StatusCode { get; } = statusCode;
}

public abstract class StudioHttpRequest
{
    public abstract string HttpMethod { get; }
    public abstract Uri? Url { get; }
    public abstract NameValueCollection QueryString { get; }
    public abstract NameValueCollection Headers { get; }
    public abstract CookieCollection Cookies { get; }
    public abstract long ContentLength64 { get; }
    public abstract string? ContentType { get; }
    public abstract Stream InputStream { get; }
    public abstract IPEndPoint? LocalEndPoint { get; }
    public abstract IPEndPoint? RemoteEndPoint { get; }
}

public abstract class StudioHttpResponse
{
    public abstract int StatusCode { get; set; }
    public abstract string? ContentType { get; set; }
    public abstract long ContentLength64 { get; set; }
    public abstract NameValueCollection Headers { get; }
    public abstract Stream OutputStream { get; }
    public abstract void Close();
    public abstract void Abort();
}

sealed class ListenerHttpRequest(HttpListenerRequest inner) : StudioHttpRequest
{
    public override string HttpMethod => inner.HttpMethod;
    public override Uri? Url => inner.Url;
    public override NameValueCollection QueryString => inner.QueryString;
    public override NameValueCollection Headers => inner.Headers;
    public override CookieCollection Cookies => inner.Cookies;
    public override long ContentLength64 => inner.ContentLength64;
    public override string? ContentType => inner.ContentType;
    public override Stream InputStream => inner.InputStream;
    public override IPEndPoint? LocalEndPoint => inner.LocalEndPoint;
    public override IPEndPoint? RemoteEndPoint => inner.RemoteEndPoint;
}

sealed class ListenerHttpResponse(HttpListenerResponse inner) : StudioHttpResponse
{
    public override int StatusCode { get => inner.StatusCode; set => inner.StatusCode = value; }
    public override string? ContentType { get => inner.ContentType; set => inner.ContentType = value; }
    public override long ContentLength64 { get => inner.ContentLength64; set => inner.ContentLength64 = value; }
    public override NameValueCollection Headers => inner.Headers;
    public override Stream OutputStream => inner.OutputStream;
    public override void Close() => inner.Close();
    public override void Abort() => inner.Abort();
}

sealed class TcpHttpRequest(
    string method,
    Uri url,
    NameValueCollection queryString,
    NameValueCollection headers,
    CookieCollection cookies,
    long contentLength,
    string? contentType,
    Stream inputStream,
    IPEndPoint? localEndPoint,
    IPEndPoint? remoteEndPoint) : StudioHttpRequest
{
    public override string HttpMethod => method;
    public override Uri? Url => url;
    public override NameValueCollection QueryString => queryString;
    public override NameValueCollection Headers => headers;
    public override CookieCollection Cookies => cookies;
    public override long ContentLength64 => contentLength;
    public override string? ContentType => contentType;
    public override Stream InputStream => inputStream;
    public override IPEndPoint? LocalEndPoint => localEndPoint;
    public override IPEndPoint? RemoteEndPoint => remoteEndPoint;
}

sealed class TcpHttpResponse : StudioHttpResponse
{
    readonly TcpClient _client;
    readonly NetworkStream _network;
    readonly NameValueCollection _headers = new(StringComparer.OrdinalIgnoreCase);
    readonly TcpResponseStream _output;
    int _statusCode = 200;
    string? _contentType;
    long _contentLength = -1;
    int _headersSent;
    int _closed;

    public TcpHttpResponse(TcpClient client, NetworkStream network)
    {
        _client = client;
        _network = network;
        _output = new TcpResponseStream(this, network);
    }

    public override int StatusCode { get => _statusCode; set => _statusCode = value; }
    public override string? ContentType { get => _contentType; set => _contentType = value; }
    public override long ContentLength64 { get => _contentLength; set => _contentLength = value; }
    public override NameValueCollection Headers => _headers;
    public override Stream OutputStream => _output;

    static string SanitizeHeaderValue(string? value) =>
        string.IsNullOrEmpty(value) ? "" : value.Replace("\r", "", StringComparison.Ordinal).Replace("\n", "", StringComparison.Ordinal);

    byte[] BuildHeaderBytes()
    {
        var sb = new StringBuilder(256);
        sb.Append("HTTP/1.1 ").Append(_statusCode).Append(' ')
            .Append(StudioHttpContext.ReasonPhrase(_statusCode)).Append("\r\n");

        bool hasContentType = false;
        bool hasContentLength = false;
        bool hasConnection = false;

        foreach (string? key in _headers.AllKeys)
        {
            if (string.IsNullOrEmpty(key)) continue;
            if (string.Equals(key, "Content-Type", StringComparison.OrdinalIgnoreCase)) hasContentType = true;
            else if (string.Equals(key, "Content-Length", StringComparison.OrdinalIgnoreCase)) hasContentLength = true;
            else if (string.Equals(key, "Connection", StringComparison.OrdinalIgnoreCase)) hasConnection = true;

            string[]? values = _headers.GetValues(key);
            if (values is null) continue;
            if (string.Equals(key, "Set-Cookie", StringComparison.OrdinalIgnoreCase))
            {
                foreach (string v in values)
                    sb.Append("Set-Cookie: ").Append(SanitizeHeaderValue(v)).Append("\r\n");
            }
            else
            {
                sb.Append(SanitizeHeaderValue(key)).Append(": ")
                    .Append(string.Join(", ", values.Select(SanitizeHeaderValue))).Append("\r\n");
            }
        }

        if (!hasContentType && !string.IsNullOrWhiteSpace(_contentType))
            sb.Append("Content-Type: ").Append(SanitizeHeaderValue(_contentType)).Append("\r\n");

        bool bodylessStatus = _statusCode is 204 or 304 || (_statusCode >= 100 && _statusCode < 200);
        if (!hasContentLength && !bodylessStatus)
        {
            if (_contentLength >= 0)
                sb.Append("Content-Length: ").Append(_contentLength.ToString(CultureInfo.InvariantCulture)).Append("\r\n");
        }

        if (!hasConnection)
            sb.Append("Connection: close\r\n");

        sb.Append("\r\n");
        return Encoding.ASCII.GetBytes(sb.ToString());
    }

    internal void EnsureHeadersSent()
    {
        if (Interlocked.Exchange(ref _headersSent, 1) != 0) return;
        byte[] headerBytes = BuildHeaderBytes();
        _network.Write(headerBytes);
    }

    internal async ValueTask EnsureHeadersSentAsync(CancellationToken ct)
    {
        if (Interlocked.Exchange(ref _headersSent, 1) != 0) return;
        byte[] headerBytes = BuildHeaderBytes();
        await _network.WriteAsync(headerBytes, ct).ConfigureAwait(false);
    }

    public override void Close()
    {
        if (Interlocked.Exchange(ref _closed, 1) != 0) return;
        try
        {
            bool bodylessStatus = _statusCode is 204 or 304 || (_statusCode >= 100 && _statusCode < 200);
            if (_contentLength < 0 && !bodylessStatus && Volatile.Read(ref _headersSent) == 0)
                _contentLength = 0;
            EnsureHeadersSent();
            _network.Flush();
        }
        catch { }
        finally
        {
            try { _network.Dispose(); } catch { }
            try { _client.Close(); } catch { }
        }
    }

    public override void Abort()
    {
        if (Interlocked.Exchange(ref _closed, 1) != 0) return;
        try { _network.Dispose(); } catch { }
        try { _client.Close(); } catch { }
    }

    sealed class TcpResponseStream(TcpHttpResponse owner, NetworkStream network) : Stream
    {
        public override bool CanRead => false;
        public override bool CanSeek => false;
        public override bool CanWrite => true;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override void Flush() => network.Flush();
        public override Task FlushAsync(CancellationToken cancellationToken) => network.FlushAsync(cancellationToken);
        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count)
        {
            owner.EnsureHeadersSent();
            network.Write(buffer, offset, count);
        }

        public override void Write(ReadOnlySpan<byte> buffer)
        {
            owner.EnsureHeadersSent();
            network.Write(buffer);
        }

        public override async Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
        {
            await owner.EnsureHeadersSentAsync(cancellationToken).ConfigureAwait(false);
            await network.WriteAsync(buffer.AsMemory(offset, count), cancellationToken).ConfigureAwait(false);
        }

        public override async ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
        {
            await owner.EnsureHeadersSentAsync(cancellationToken).ConfigureAwait(false);
            await network.WriteAsync(buffer, cancellationToken).ConfigureAwait(false);
        }
    }
}
