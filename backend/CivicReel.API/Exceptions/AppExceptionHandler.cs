using Microsoft.AspNetCore.Diagnostics;

namespace CivicReel.API.Exceptions;

public sealed class AppExceptionHandler(
    ILogger<AppExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var appException = exception as AppException;
        var statusCode = appException?.StatusCode
            ?? StatusCodes.Status500InternalServerError;
        var code = appException?.Code ?? "internal_error";
        var detail = appException?.Message
            ?? "Hệ thống gặp lỗi khi xử lý yêu cầu.";

        if (appException is null)
        {
            logger.LogError(exception, "Unhandled CivicReel API error");
        }
        else
        {
            logger.LogWarning("Request failed with code {ErrorCode}", code);
        }

        httpContext.Response.StatusCode = statusCode;
        await Results.Problem(
            statusCode: statusCode,
            title: "Không thể xử lý yêu cầu",
            detail: detail,
            extensions: new Dictionary<string, object?>
            {
                ["code"] = code,
            }).ExecuteAsync(httpContext);
        return true;
    }
}
