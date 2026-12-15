using Copyloft.Presentation.Services;

namespace Copyloft.Presentation.Tests;

public sealed class UpdateCheckerTests
{
    [Theory]
    [InlineData("v0.3.0", "0.2.0", true)]
    [InlineData("0.3.0", "0.2.0", true)]
    [InlineData("v1.0.0", "0.9.9", true)]
    [InlineData("v0.2.0", "0.2.0", false)]
    [InlineData("v0.1.9", "0.2.0", false)]
    [InlineData("banana", "0.2.0", false)]
    [InlineData(null, "0.2.0", false)]
    public void Only_newer_release_tags_count(string? tag, string current, bool expected) =>
        Assert.Equal(expected, UpdateChecker.IsNewer(tag, current));

    private sealed class Answer(Func<HttpContent> body) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) =>
            Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = body() });
    }

    private static HttpContent Unsized(string json) =>
        new StreamContent(new UnseekableStream(System.Text.Encoding.UTF8.GetBytes(json)));

    private sealed class UnseekableStream(byte[] bytes) : MemoryStream(bytes)
    {
        public override bool CanSeek => false;
    }

    [Fact]
    public async Task A_small_answer_is_read()
    {
        var checker = new UpdateChecker(UpdateChecker.Client(new Answer(() => Unsized("{\"tag_name\":\"v99.0.0\"}"))));

        Assert.Equal("99.0.0", await checker.NewerVersionAsync(CancellationToken.None));
    }

    [Fact]
    public async Task An_answer_over_the_cap_is_refused()
    {
        var padding = new string('x', UpdateChecker.MaxResponseBytes);
        var checker = new UpdateChecker(UpdateChecker.Client(new Answer(() => Unsized($"{{\"tag_name\":\"v99.0.0\",\"pad\":\"{padding}\"}}"))));

        await Assert.ThrowsAsync<HttpRequestException>(() => checker.NewerVersionAsync(CancellationToken.None));
    }
}
