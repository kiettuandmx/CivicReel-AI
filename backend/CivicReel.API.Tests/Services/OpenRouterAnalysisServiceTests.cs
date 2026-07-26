using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using CivicReel.API.Configuration;
using CivicReel.API.DTOs;
using CivicReel.API.Exceptions;
using CivicReel.API.Models;
using CivicReel.API.Services;
using CivicReel.API.Tests.TestSupport;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace CivicReel.API.Tests.Services;

public sealed class OpenRouterAnalysisServiceTests
{
    private readonly PdfPageText[] pages =
    [
        new(1, "raw one", "Nội dung trang một", PageExtractionStatus.Success, null),
        new(2, "raw two", "Nội dung trang hai", PageExtractionStatus.Success, null),
    ];

    [Fact]
    public async Task AnalyzeAsync_SendsConfiguredStrictStructuredRequest()
    {
        var handler = new RecordingHttpMessageHandler((_, _) => Task.FromResult(
            JsonResponse("""{"choices":[{"message":{"content":"{\"topic\":\"test\"}"}}]}""")));
        var service = CreateService(handler);

        var result = await service.AnalyzeAsync(pages, CancellationToken.None);

        Assert.Equal("""{"topic":"test"}""", result);
        Assert.Equal(HttpMethod.Post, handler.Method);
        Assert.Equal(
            "https://openrouter.ai/api/v1/chat/completions",
            handler.RequestUri!.ToString());
        Assert.Equal("Bearer", handler.AuthorizationScheme);
        Assert.Equal("secret-test-key", handler.AuthorizationParameter);

        var body = JsonNode.Parse(handler.Body!)!;
        Assert.Equal("openai/gpt-oss-120b", body["model"]!.GetValue<string>());
        Assert.Equal(0.1, body["temperature"]!.GetValue<double>());
        Assert.True(body["provider"]!["require_parameters"]!.GetValue<bool>());
        Assert.Equal(
            "json_schema",
            body["response_format"]!["type"]!.GetValue<string>());
        Assert.True(
            body["response_format"]!["json_schema"]!["strict"]!.GetValue<bool>());
        var fieldEnum = body["response_format"]!["json_schema"]!["schema"]!
            ["properties"]!["evidence"]!["items"]!["properties"]!["field"]!
            ["enum"]!.AsArray()
            .Select(item => item!.GetValue<string>())
            .ToArray();
        Assert.Equal(
            [
                "topic",
                "objective",
                "primaryAudience",
                "secondaryAudience",
                "coreMessage",
                "callToAction",
                "mandatoryInformation",
                "unclearOrMissingInformation",
            ],
            fieldEnum);
        var evidenceProperties = body["response_format"]!["json_schema"]!["schema"]!
            ["properties"]!["evidence"]!["items"]!["properties"]!;
        Assert.NotNull(evidenceProperties["sourceId"]);
        Assert.Null(evidenceProperties["pageNumber"]);
        Assert.Null(evidenceProperties["quote"]);
        var sourceIdEnum = evidenceProperties["sourceId"]!["enum"]!
            .AsArray()
            .Select(item => item!.GetValue<string>())
            .ToArray();
        Assert.Equal(["P1-L1", "P2-L1"], sourceIdEnum);
        var prompt = body["messages"]![1]!["content"]!.GetValue<string>();
        Assert.Contains("[P1-L1] Nội dung trang một", prompt);
        Assert.Contains("[P2-L1] Nội dung trang hai", prompt);
    }

    [Fact]
    public async Task AnalyzeAsync_IncludesRetryInstructionWhenProvided()
    {
        var handler = new RecordingHttpMessageHandler((_, _) => Task.FromResult(
            JsonResponse("""{"choices":[{"message":{"content":"{\"topic\":\"test\"}"}}]}""")));
        var service = CreateService(handler);

        await service.AnalyzeAsync(
            pages,
            CancellationToken.None,
            "Trích dẫn trang 4 không khớp; hãy tạo lại JSON.");

        var body = JsonNode.Parse(handler.Body!)!;
        var prompt = body["messages"]![1]!["content"]!.GetValue<string>();
        Assert.Contains("Trích dẫn trang 4 không khớp", prompt);
        Assert.Contains("chỉ dùng sourceId", prompt);
    }

    [Fact]
    public async Task AnalyzeAsync_MapsUpstreamFailureToBadGateway()
    {
        var handler = new RecordingHttpMessageHandler((_, _) => Task.FromResult(
            new HttpResponseMessage(HttpStatusCode.TooManyRequests)));
        var service = CreateService(handler);

        var exception = await Assert.ThrowsAsync<AppException>(
            () => service.AnalyzeAsync(pages, CancellationToken.None));

        Assert.Equal(StatusCodes.Status502BadGateway, exception.StatusCode);
        Assert.Equal("openrouter_error", exception.Code);
    }

    [Fact]
    public async Task AnalyzeAsync_RejectsMalformedOpenRouterEnvelope()
    {
        var handler = new RecordingHttpMessageHandler((_, _) => Task.FromResult(
            JsonResponse("""{"choices":[]}""")));
        var service = CreateService(handler);

        var exception = await Assert.ThrowsAsync<AppException>(
            () => service.AnalyzeAsync(pages, CancellationToken.None));

        Assert.Equal(StatusCodes.Status422UnprocessableEntity, exception.StatusCode);
        Assert.Equal("invalid_ai_response", exception.Code);
    }

    [Fact]
    public async Task AnalyzeAsync_MapsHttpTimeoutToGatewayTimeout()
    {
        var handler = new RecordingHttpMessageHandler(
            (_, _) => throw new TaskCanceledException("timeout"));
        var service = CreateService(handler);

        var exception = await Assert.ThrowsAsync<AppException>(
            () => service.AnalyzeAsync(pages, CancellationToken.None));

        Assert.Equal(StatusCodes.Status504GatewayTimeout, exception.StatusCode);
        Assert.Equal("openrouter_timeout", exception.Code);
    }

    [Fact]
    public async Task AnalyzeAsync_TimesOutWhenHeadersArriveButBodyNeverCompletes()
    {
        var handler = new RecordingHttpMessageHandler((_, _) => Task.FromResult(
            new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new NeverCompletingHttpContent(),
            }));
        var service = CreateService(handler, timeoutSeconds: 1);
        using var safetyCancellation = new CancellationTokenSource(
            TimeSpan.FromSeconds(3));

        var exception = await Assert.ThrowsAsync<AppException>(
            () => service.AnalyzeAsync(pages, safetyCancellation.Token));

        Assert.Equal(StatusCodes.Status504GatewayTimeout, exception.StatusCode);
        Assert.Equal("openrouter_timeout", exception.Code);
    }

    private static OpenRouterAnalysisService CreateService(
        HttpMessageHandler handler,
        int timeoutSeconds = 120)
    {
        var options = Options.Create(new OpenRouterOptions
        {
            ApiKey = "secret-test-key",
            BaseUrl = "https://openrouter.ai/api/v1",
            Model = "openai/gpt-oss-120b",
            TimeoutSeconds = timeoutSeconds,
        });
        return new OpenRouterAnalysisService(
            new HttpClient(handler),
            options);
    }

    private static HttpResponseMessage JsonResponse(string json)
    {
        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json"),
        };
    }

    private sealed class NeverCompletingHttpContent : HttpContent
    {
        protected override Task<Stream> CreateContentReadStreamAsync()
        {
            return Task.FromResult<Stream>(new NeverCompletingStream());
        }

        protected override Task<Stream> CreateContentReadStreamAsync(
            CancellationToken cancellationToken)
        {
            return Task.FromResult<Stream>(new NeverCompletingStream());
        }

        protected override Task SerializeToStreamAsync(
            Stream stream,
            TransportContext? context)
        {
            return Task.Delay(Timeout.InfiniteTimeSpan);
        }

        protected override Task SerializeToStreamAsync(
            Stream stream,
            TransportContext? context,
            CancellationToken cancellationToken)
        {
            return Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
        }

        protected override bool TryComputeLength(out long length)
        {
            length = 0;
            return false;
        }
    }

    private sealed class NeverCompletingStream : Stream
    {
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override int Read(byte[] buffer, int offset, int count) =>
            throw new NotSupportedException();

        public override async Task<int> ReadAsync(
            byte[] buffer,
            int offset,
            int count,
            CancellationToken cancellationToken)
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            return 0;
        }

        public override async ValueTask<int> ReadAsync(
            Memory<byte> buffer,
            CancellationToken cancellationToken = default)
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            return 0;
        }

        public override void Flush() => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) =>
            throw new NotSupportedException();
        public override void SetLength(long value) =>
            throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) =>
            throw new NotSupportedException();
    }
}
