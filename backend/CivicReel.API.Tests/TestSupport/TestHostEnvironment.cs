using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;

namespace CivicReel.API.Tests.TestSupport;

public sealed class TestHostEnvironment(string contentRootPath) : IHostEnvironment
{
    public string EnvironmentName { get; set; } = Environments.Development;
    public string ApplicationName { get; set; } = "CivicReel.API.Tests";
    public string ContentRootPath { get; set; } = contentRootPath;
    public IFileProvider ContentRootFileProvider { get; set; } =
        new PhysicalFileProvider(contentRootPath);
}
