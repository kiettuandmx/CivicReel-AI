using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using CivicReel.API.Configuration;
using CivicReel.API.DTOs;
using CivicReel.API.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace CivicReel.API.Services;

public sealed class OpenRouterAnalysisService : IOpenRouterAnalysisService
{
    private const string AnalysisSchema =
        """
        {
          "type": "object",
          "additionalProperties": false,
          "properties": {
            "topic": { "type": "string" },
            "objective": { "type": "string" },
            "primaryAudience": { "type": "string" },
            "secondaryAudience": { "type": "string" },
            "coreMessage": { "type": "string" },
            "callToAction": { "type": "string" },
            "mandatoryInformation": {
              "type": "array",
              "items": { "type": "string" }
            },
            "unclearOrMissingInformation": {
              "type": "array",
              "items": { "type": "string" }
            },
            "evidence": {
              "type": "array",
              "items": {
                "type": "object",
                "additionalProperties": false,
                "properties": {
                  "field": {
                    "type": "string",
                    "enum": [
                      "topic",
                      "objective",
                      "primaryAudience",
                      "secondaryAudience",
                      "coreMessage",
                      "callToAction",
                      "mandatoryInformation",
                      "unclearOrMissingInformation"
                    ]
                  },
                  "sourceId": { "type": "string" },
                  "reason": { "type": "string" }
                },
                "required": ["field", "sourceId", "reason"]
              }
            }
          },
          "required": [
            "topic",
            "objective",
            "primaryAudience",
            "secondaryAudience",
            "coreMessage",
            "callToAction",
            "mandatoryInformation",
            "unclearOrMissingInformation",
            "evidence"
          ]
        }
        """;

    private readonly HttpClient httpClient;
    private readonly OpenRouterOptions options;

    public OpenRouterAnalysisService(
        HttpClient httpClient,
        IOptions<OpenRouterOptions> options)
    {
        this.httpClient = httpClient;
        this.options = options.Value;
        this.httpClient.Timeout = TimeSpan.FromSeconds(this.options.TimeoutSeconds);
    }

    public async Task<string> AnalyzeAsync(
        IReadOnlyList<PdfPageText> pages,
        CancellationToken cancellationToken,
        string? retryInstruction = null)
    {
        if (string.IsNullOrWhiteSpace(options.ApiKey))
        {
            throw new InvalidOperationException(
                "OpenRouter:ApiKey is not configured. Use .NET User Secrets.");
        }

        var sources = EvidenceSourceCatalog.Build(pages);
        var analysisSchema = JsonNode.Parse(AnalysisSchema)!.AsObject();
        analysisSchema["properties"]!["evidence"]!["items"]!["properties"]!
            ["sourceId"]!["enum"] = new JsonArray(
                sources
                    .Select(source => JsonValue.Create(source.Id))
                    .ToArray());

        var requestBody = new
        {
            model = options.Model,
            temperature = 0.1,
            provider = new
            {
                require_parameters = true,
            },
            messages = new object[]
            {
                new
                {
                    role = "system",
                    content =
                        "Bạn phân tích tài liệu tuyên truyền tiếng Việt. "
                        + "Chỉ trả JSON theo schema. Với mỗi bằng chứng, chỉ chọn sourceId "
                        + "từ danh sách nguồn; không tự viết trích dẫn hoặc số trang. "
                        + "Trường field của bằng chứng chỉ được dùng một trong các giá trị "
                        + "enum của JSON Schema.",
                },
                new
                {
                    role = "user",
                    content = BuildSourcePrompt(sources, retryInstruction),
                },
            },
            response_format = new
            {
                type = "json_schema",
                json_schema = new
                {
                    name = "civicreel_document_analysis",
                    strict = true,
                    schema = analysisSchema,
                },
            },
        };

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"{options.BaseUrl.TrimEnd('/')}/chat/completions");
        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", options.ApiKey);
        request.Content = JsonContent.Create(requestBody);

        using var timeoutSource =
            CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutSource.CancelAfter(TimeSpan.FromSeconds(options.TimeoutSeconds));
        var requestCancellationToken = timeoutSource.Token;

        try
        {
            using var response = await httpClient.SendAsync(
                request,
                HttpCompletionOption.ResponseHeadersRead,
                requestCancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                throw new AppException(
                    StatusCodes.Status502BadGateway,
                    "openrouter_error",
                    "OpenRouter không thể xử lý yêu cầu lúc này.");
            }

            await using var stream = await response.Content.ReadAsStreamAsync(
                requestCancellationToken);
            using var json = await JsonDocument.ParseAsync(
                stream,
                cancellationToken: requestCancellationToken);
            if (!json.RootElement.TryGetProperty("choices", out var choices)
                || choices.GetArrayLength() == 0
                || !choices[0].TryGetProperty("message", out var message)
                || !message.TryGetProperty("content", out var content)
                || content.ValueKind != JsonValueKind.String
                || string.IsNullOrWhiteSpace(content.GetString()))
            {
                throw InvalidResponse();
            }

            return content.GetString()!;
        }
        catch (OperationCanceledException exception)
            when (!cancellationToken.IsCancellationRequested)
        {
            throw new AppException(
                StatusCodes.Status504GatewayTimeout,
                "openrouter_timeout",
                "OpenRouter phản hồi quá thời gian cho phép.",
                exception);
        }
        catch (JsonException exception)
        {
            throw new AppException(
                StatusCodes.Status422UnprocessableEntity,
                "invalid_ai_response",
                "Phản hồi OpenRouter không đúng cấu trúc.",
                exception);
        }
    }

    private static string BuildSourcePrompt(
        IReadOnlyList<EvidenceSource> sources,
        string? retryInstruction)
    {
        var sourceContent = string.Join(
            "\n",
            sources.Select(source =>
                $"[{source.Id}] {source.Quote}"));

        if (string.IsNullOrWhiteSpace(retryInstruction))
        {
            return sourceContent;
        }

        return
            $"{sourceContent}\n\n"
            + "--- YÊU CẦU SỬA KẾT QUẢ ---\n"
            + $"{retryInstruction}\n"
            + "Hãy tạo lại toàn bộ JSON và chỉ dùng sourceId có trong danh sách nguồn.";
    }

    private static AppException InvalidResponse()
    {
        return new AppException(
            StatusCodes.Status422UnprocessableEntity,
            "invalid_ai_response",
            "Phản hồi OpenRouter không chứa kết quả phân tích.");
    }
}
