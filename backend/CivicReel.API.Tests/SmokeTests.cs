namespace CivicReel.API.Tests;

public sealed class SmokeTests
{
    [Fact]
    public void ApiAssembly_IsLoadable()
    {
        Assert.NotNull(typeof(Program).Assembly);
    }
}
