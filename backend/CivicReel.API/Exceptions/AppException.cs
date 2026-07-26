namespace CivicReel.API.Exceptions;

public sealed class AppException : Exception
{
    public AppException(int statusCode, string code, string message)
        : base(message)
    {
        StatusCode = statusCode;
        Code = code;
    }

    public AppException(
        int statusCode,
        string code,
        string message,
        Exception innerException)
        : base(message, innerException)
    {
        StatusCode = statusCode;
        Code = code;
    }

    public int StatusCode { get; }
    public string Code { get; }
}
