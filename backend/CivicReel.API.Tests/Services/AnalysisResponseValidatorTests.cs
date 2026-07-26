using System.Text;
using System.Text.Json.Nodes;
using CivicReel.API.DTOs;
using CivicReel.API.Exceptions;
using CivicReel.API.Models;
using CivicReel.API.Services;
using Microsoft.AspNetCore.Http;

namespace CivicReel.API.Tests.Services;

public sealed class AnalysisResponseValidatorTests
{
    private const string ValidJson =
        """
        {
          "topic": "An toàn giao thông",
          "objective": "Giảm vi phạm",
          "primaryAudience": "Người đi xe máy",
          "secondaryAudience": "Gia đình",
          "coreMessage": "Đã uống rượu bia thì không lái xe",
          "callToAction": "Tuân thủ quy định",
          "mandatoryInformation": ["Nghị định 100"],
          "unclearOrMissingInformation": [],
          "evidence": [
            {
              "field": "coreMessage",
              "pageNumber": 1,
              "quote": "Không lái xe sau khi uống rượu bia.",
              "reason": "Làm căn cứ cho thông điệp."
            }
          ]
        }
        """;

    private readonly AnalysisResponseValidator validator = new();
    private readonly PdfPageText[] pages =
    [
        new(
            1,
            "raw",
            "Quy định: Không lái xe sau khi uống rượu bia.",
            PageExtractionStatus.Success,
            null),
    ];

    [Fact]
    public void Validate_ReturnsParsedResultAndCanonicalJson()
    {
        var validated = validator.Validate(ValidJson, pages);

        Assert.Equal("An toàn giao thông", validated.Result.Topic);
        Assert.Contains("\"topic\":\"An toàn giao thông\"", validated.CanonicalJson);
    }

    [Fact]
    public void ValidateAiResponse_MapsSourceIdToExactQuoteAndPage()
    {
        var json = JsonNode.Parse(ValidJson)!.AsObject();
        var evidence = json["evidence"]![0]!.AsObject();
        evidence.Remove("pageNumber");
        evidence.Remove("quote");
        evidence["sourceId"] = "P1-L1";

        var validated = validator.ValidateAiResponse(
            json.ToJsonString(),
            pages);

        var mappedEvidence = Assert.Single(validated.Result.Evidence);
        Assert.Equal(1, mappedEvidence.PageNumber);
        Assert.Equal(
            "Quy định: Không lái xe sau khi uống rượu bia.",
            mappedEvidence.Quote);
        Assert.Contains("\"pageNumber\":1", validated.CanonicalJson);
        Assert.DoesNotContain("sourceId", validated.CanonicalJson);
    }

    [Fact]
    public void ValidateAiResponse_RejectsUnknownSourceId()
    {
        var json = JsonNode.Parse(ValidJson)!.AsObject();
        var evidence = json["evidence"]![0]!.AsObject();
        evidence.Remove("pageNumber");
        evidence.Remove("quote");
        evidence["sourceId"] = "P9-L9";

        var exception = Assert.Throws<AppException>(
            () => validator.ValidateAiResponse(json.ToJsonString(), pages));

        Assert.Equal("invalid_ai_evidence", exception.Code);
    }

    [Fact]
    public void Validate_RejectsMalformedJson()
    {
        var exception = Assert.Throws<AppException>(
            () => validator.Validate("{not-json", pages));

        Assert.Equal(StatusCodes.Status422UnprocessableEntity, exception.StatusCode);
        Assert.Equal("invalid_ai_response", exception.Code);
    }

    [Fact]
    public void Validate_RejectsMissingRequiredProperty()
    {
        var json = JsonNode.Parse(ValidJson)!.AsObject();
        json.Remove("topic");

        var exception = Assert.Throws<AppException>(
            () => validator.Validate(json.ToJsonString(), pages));

        Assert.Equal("invalid_ai_response", exception.Code);
    }

    [Fact]
    public void Validate_RejectsBlankRequiredString()
    {
        var json = JsonNode.Parse(ValidJson)!.AsObject();
        json["objective"] = "   ";

        var exception = Assert.Throws<AppException>(
            () => validator.Validate(json.ToJsonString(), pages));

        Assert.Equal("invalid_ai_response", exception.Code);
    }

    [Fact]
    public void Validate_RejectsUnknownEvidenceField()
    {
        var json = JsonNode.Parse(ValidJson)!.AsObject();
        json["evidence"]![0]!["field"] = "unknownField";

        var exception = Assert.Throws<AppException>(
            () => validator.Validate(json.ToJsonString(), pages));

        Assert.Equal("invalid_ai_evidence", exception.Code);
        Assert.Contains("field", exception.Message);
    }

    [Fact]
    public void Validate_RejectsEvidencePageOutsideDocument()
    {
        var json = JsonNode.Parse(ValidJson)!.AsObject();
        json["evidence"]![0]!["pageNumber"] = 2;

        var exception = Assert.Throws<AppException>(
            () => validator.Validate(json.ToJsonString(), pages));

        Assert.Equal("invalid_ai_evidence", exception.Code);
        Assert.Contains("số trang", exception.Message);
    }

    [Fact]
    public void Validate_RejectsQuoteAbsentFromReferencedPage()
    {
        var json = JsonNode.Parse(ValidJson)!.AsObject();
        json["evidence"]![0]!["quote"] = "Nội dung không tồn tại.";

        var exception = Assert.Throws<AppException>(
            () => validator.Validate(json.ToJsonString(), pages));

        Assert.Equal("invalid_ai_evidence", exception.Code);
        Assert.Contains("Trích dẫn", exception.Message);
    }

    [Fact]
    public void Validate_CorrectsPageWhenQuoteExistsOnOneOtherPage()
    {
        var sourcePages = new[]
        {
            pages[0],
            new PdfPageText(
                2,
                "raw two",
                "Nội dung trang hai.",
                PageExtractionStatus.Success,
                null),
        };
        var json = JsonNode.Parse(ValidJson)!.AsObject();
        json["evidence"]![0]!["pageNumber"] = 2;

        var validated = validator.Validate(json.ToJsonString(), sourcePages);

        var evidence = Assert.Single(validated.Result.Evidence);
        Assert.Equal(1, evidence.PageNumber);
        Assert.Contains("\"pageNumber\":1", validated.CanonicalJson);
    }

    [Fact]
    public void Validate_RejectsPageCorrectionWhenQuoteExistsOnMultiplePages()
    {
        var sourcePages = new[]
        {
            pages[0],
            new PdfPageText(
                2,
                "raw two",
                "Nội dung trang hai.",
                PageExtractionStatus.Success,
                null),
            new PdfPageText(
                3,
                "raw three",
                pages[0].CleanedText,
                PageExtractionStatus.Success,
                null),
        };
        var json = JsonNode.Parse(ValidJson)!.AsObject();
        json["evidence"]![0]!["pageNumber"] = 2;

        var exception = Assert.Throws<AppException>(
            () => validator.Validate(json.ToJsonString(), sourcePages));

        Assert.Equal("invalid_ai_evidence", exception.Code);
    }

    [Fact]
    public void Validate_MatchesEvidenceAfterWhitespaceNormalization()
    {
        var json = JsonNode.Parse(ValidJson)!.AsObject();
        json["evidence"]![0]!["quote"] =
            "Không  lái xe\n sau khi uống rượu bia.";

        var validated = validator.Validate(json.ToJsonString(), pages);

        Assert.Single(validated.Result.Evidence);
    }

    [Fact]
    public void Validate_MatchesEvidenceIgnoringLetterCase()
    {
        var json = JsonNode.Parse(ValidJson)!.AsObject();
        json["evidence"]![0]!["quote"] =
            "không lái xe sau khi uống rượu bia.";

        var validated = validator.Validate(json.ToJsonString(), pages);

        Assert.Single(validated.Result.Evidence);
    }

    [Fact]
    public void Validate_MatchesEquivalentUnicodeQuotesAndDashes()
    {
        const string pageText =
            "Thông điệp: “Không tái phạm – hãy chấp hành pháp luật”.";
        var sourcePages = new[]
        {
            new PdfPageText(
                1,
                pageText,
                pageText.Normalize(NormalizationForm.FormD),
                PageExtractionStatus.Success,
                null),
        };
        var json = JsonNode.Parse(ValidJson)!.AsObject();
        json["evidence"]![0]!["quote"] =
            "\"Không tái phạm - hãy chấp hành pháp luật\"";

        var validated = validator.Validate(json.ToJsonString(), sourcePages);

        Assert.Single(validated.Result.Evidence);
    }

    [Fact]
    public void Validate_MatchesWhenOnlyTerminalPunctuationDiffers()
    {
        const string pageText =
            "Đạt tiêu chí “An toàn về an ninh, trật tự”; chuyển hóa địa bàn.";
        var sourcePages = new[]
        {
            new PdfPageText(
                1,
                pageText,
                pageText,
                PageExtractionStatus.Success,
                null),
        };
        var json = JsonNode.Parse(ValidJson)!.AsObject();
        json["evidence"]![0]!["quote"] =
            "Đạt tiêu chí \"An toàn về an ninh, trật tự\".";

        var validated = validator.Validate(json.ToJsonString(), sourcePages);

        Assert.Single(validated.Result.Evidence);
    }

    [Fact]
    public void Validate_RejectsParaphrasedEvidence()
    {
        var json = JsonNode.Parse(ValidJson)!.AsObject();
        json["evidence"]![0]!["quote"] =
            "Sau khi dùng rượu bia thì không được điều khiển phương tiện.";

        var exception = Assert.Throws<AppException>(
            () => validator.Validate(json.ToJsonString(), pages));

        Assert.Equal("invalid_ai_evidence", exception.Code);
    }
}
