using KeepAlive.Controllers;

namespace KeepAlive.Tests;

public class Tests
{
    [Theory]
    [InlineData(0, 5)]
    [InlineData(1, 5)]
    [InlineData(4, 5)]
    [InlineData(10, 2)]
    [InlineData(40, 0.5)]
    public void Tick_covers_all_projects_in_window_and_never_exceeds_five_minutes(int projects, double minutes) =>
        Assert.Equal(TimeSpan.FromMinutes(minutes), PingService.Tick(projects, 20));

    [Theory]
    [InlineData("https://a.example/health", true)]
    [InlineData("http://a.example", true)]
    [InlineData("javascript:alert(1)", false)]
    [InlineData("file:///c:/x", false)]
    [InlineData("/health", false)]
    [InlineData(null, false)]
    public void Only_web_urls_are_accepted(string? url, bool ok) =>
        Assert.Equal(ok, HomeController.IsWebUrl(url));
}
