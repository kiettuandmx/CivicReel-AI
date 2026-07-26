using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using CivicReel.API.DTOs;
using CivicReel.API.DTOs.Analysis;
using CivicReel.API.Exceptions;
using Microsoft.AspNetCore.Http;

namespace CivicReel.API.Services;

public sealed partial class AnalysisResponseValidator : IAnalysisResponseValidator
{
    private sealed record AiEvidenceItem(
        string Field,
        string SourceId,
        string Reason);

    private sealed record AiDocumentAnalysisResult(
        string Topic,
        string Objective,
        string PrimaryAudience,
        string SecondaryAudience,
        string CoreMessage,
        string CallToAction,
        IReadOnlyList<string> MandatoryInformation,
        IReadOnlyList<string> UnclearOrMissingInformation,
        IReadOnlyList<AiEvidenceItem> Evidence);

    private static readonly HashSet<string> AllowedEvidenceFields =
        new(StringComparer.Ordinal)
        {
            "topic",
            "objective",
            "primaryAudience",
            "secondaryAudience",
            "coreMessage",
            "callToAction",
            "mandatoryInformation",
            "unclearOrMissingInformation",
        };

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = false,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public ValidatedAnalysis ValidateAiResponse(
        string json,
        IReadOnlyList<PdfPageText> pages)
    {
        AiDocumentAnalysisResult aiResult;
        try
        {
            aiResult = JsonSerializer.Deserialize<AiDocumentAnalysisResult>(
                json,
                JsonOptions) ?? throw InvalidResponse();
        }
        catch (JsonException exception)
        {
            throw InvalidResponse(exception);
        }

        if (aiResult.Evidence is null)
        {
            throw InvalidResponse();
        }

        var sources = EvidenceSourceCatalog.Build(pages)
            .ToDictionary(source => source.Id, StringComparer.Ordinal);
        var evidence = new List<EvidenceItem>(aiResult.Evidence.Count);
        foreach (var item in aiResult.Evidence)
        {
            if (item is null
                || HasBlank(item.Field, item.SourceId, item.Reason))
            {
                throw InvalidEvidence(
                    "Bằng chứng AI thiếu field, sourceId hoặc lý do.");
            }

            if (!AllowedEvidenceFields.Contains(item.Field))
            {
                throw InvalidEvidence(
                    "Bằng chứng AI sử dụng field không hợp lệ.");
            }

            if (!sources.TryGetValue(item.SourceId, out var source))
            {
                throw InvalidEvidence(
                    $"Bằng chứng AI sử dụng sourceId không tồn tại: {item.SourceId}.");
            }

            evidence.Add(new EvidenceItem(
                item.Field,
                source.PageNumber,
                source.Quote,
                item.Reason));
        }

        var result = new DocumentAnalysisResult(
            aiResult.Topic,
            aiResult.Objective,
            aiResult.PrimaryAudience,
            aiResult.SecondaryAudience,
            aiResult.CoreMessage,
            aiResult.CallToAction,
            aiResult.MandatoryInformation,
            aiResult.UnclearOrMissingInformation,
            evidence);

        return Validate(
            JsonSerializer.Serialize(result, JsonOptions),
            pages);
    }

    public ValidatedAnalysis Validate(
        string json,
        IReadOnlyList<PdfPageText> pages)
    {
        DocumentAnalysisResult result;
        try
        {
            result = JsonSerializer.Deserialize<DocumentAnalysisResult>(json, JsonOptions)
                ?? throw InvalidResponse();
        }
        catch (JsonException exception)
        {
            throw InvalidResponse(exception);
        }

        if (HasBlank(
                result.Topic,
                result.Objective,
                result.PrimaryAudience,
                result.SecondaryAudience,
                result.CoreMessage,
                result.CallToAction)
            || result.MandatoryInformation is null
            || result.UnclearOrMissingInformation is null
            || result.Evidence is null
            || result.MandatoryInformation.Any(string.IsNullOrWhiteSpace)
            || result.UnclearOrMissingInformation.Any(string.IsNullOrWhiteSpace))
        {
            throw InvalidResponse();
        }

        var validatedEvidence = new List<EvidenceItem>(result.Evidence.Count);
        foreach (var evidence in result.Evidence)
        {
            if (evidence is null || HasBlank(evidence.Quote, evidence.Reason))
            {
                throw InvalidEvidence("Bằng chứng AI thiếu trích dẫn hoặc lý do.");
            }

            if (!AllowedEvidenceFields.Contains(evidence.Field))
            {
                throw InvalidEvidence("Bằng chứng AI sử dụng field không hợp lệ.");
            }

            var page = pages.SingleOrDefault(
                item => item.PageNumber == evidence.PageNumber);
            if (page is null)
            {
                throw InvalidEvidence("Bằng chứng AI sử dụng số trang không hợp lệ.");
            }

            var normalizedPageText = NormalizeEvidenceText(page.CleanedText);
            var normalizedQuote = NormalizeEvidenceQuote(evidence.Quote);
            if (!normalizedPageText.Contains(
                    normalizedQuote,
                    StringComparison.OrdinalIgnoreCase))
            {
                var matchingPageNumbers = pages
                    .Where(item => NormalizeEvidenceText(item.CleanedText).Contains(
                        normalizedQuote,
                        StringComparison.OrdinalIgnoreCase))
                    .Select(item => item.PageNumber)
                    .ToArray();
                if (matchingPageNumbers.Length == 1)
                {
                    validatedEvidence.Add(
                        evidence with { PageNumber = matchingPageNumbers[0] });
                    continue;
                }

                throw InvalidEvidence(
                    $"Trích dẫn AI không khớp với nội dung trang {evidence.PageNumber}. "
                    + $"Quote AI: {evidence.Quote}");
            }

            validatedEvidence.Add(evidence);
        }

        result = result with { Evidence = validatedEvidence };
        return new ValidatedAnalysis(
            result,
            JsonSerializer.Serialize(result, JsonOptions));
    }

    private static bool HasBlank(params string?[] values)
    {
        return values.Any(string.IsNullOrWhiteSpace);
    }

    private static string NormalizeEvidenceText(string value)
    {
        var normalized = value
            .Normalize(NormalizationForm.FormC)
            .Replace('\u2018', '\'')
            .Replace('\u2019', '\'')
            .Replace('\u201C', '"')
            .Replace('\u201D', '"')
            .Replace('\u2010', '-')
            .Replace('\u2011', '-')
            .Replace('\u2012', '-')
            .Replace('\u2013', '-')
            .Replace('\u2014', '-')
            .Replace('\u2015', '-');

        return Whitespace().Replace(normalized, " ").Trim();
    }

    private static string NormalizeEvidenceQuote(string value)
    {
        return NormalizeEvidenceText(value)
            .TrimEnd('.', ',', ';', ':', '!', '?');
    }

    private static AppException InvalidResponse(Exception? exception = null)
    {
        const string message = "Kết quả AI không đúng cấu trúc yêu cầu.";
        return exception is null
            ? new AppException(
                StatusCodes.Status422UnprocessableEntity,
                "invalid_ai_response",
                message)
            : new AppException(
                StatusCodes.Status422UnprocessableEntity,
                "invalid_ai_response",
                message,
                exception);
    }

    private static AppException InvalidEvidence(string message)
    {
        return new AppException(
            StatusCodes.Status422UnprocessableEntity,
            "invalid_ai_evidence",
            message);
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}
