using Experience2Notion.Exceptions;
using Experience2Notion.Models.Braves;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using System.Text.Json;
using static Experience2Notion_App.Tests.FunctionChecks;

namespace Experience2Notion_App.Tests;

public class CreateRestaurantPageFunctionTests
{
    private const string Top = "https://tabelog.com/a/b/c/123/";
    private readonly List<(string Query, int Offset)> _calls = [];
    private readonly List<string> _registrations = [];

    private static HttpRequest Input(string name = "X", string address = "X\n0\nA B\nC,　D\nE",
        string date = "2025-02-03", params string[] photos)
        => Request(new { name, address, visit_date = date, photos });

    private CreateRestaurantPageFunction Create(Func<int, IReadOnlyList<BraveSearchResult>> results)
        => new(NullLogger<CreateRestaurantPageFunction>.Instance,
            (query, offset) =>
            {
                _calls.Add((query, offset));
                return Task.FromResult(results(_calls.Count));
            },
            NoUpload,
            (name, address, url, date, ids) =>
            {
                Assert.Equal("X", name);
                Assert.Equal("ABCD", address);
                Assert.Equal("2025-02-03", date);
                Assert.Empty(ids);
                _registrations.Add(url);
                return Page();
            });

    [Theory]
    [InlineData(" ", "value")]
    [InlineData("X", " ")]
    public async Task Run_BlankField_SkipsSearchAndRegistration(string name, string address)
    {
        var function = Create(_ => throw new InvalidOperationException());

        AssertBadRequest(await function.Run(Input(name, address)));
        Assert.Empty(_calls);
        Assert.Empty(_registrations);
    }

    [Fact]
    public async Task Run_NoResults_RetriesWithNormalizedAddressAndSelectsTop()
    {
        var function = Create(count => count == 1
            ? throw new Experience2NotionException("検索結果が見つかりませんでした。")
            : [new() { Title = "X", Url = Top + "menu/" }, new() { Title = "X - Y", Url = Top }]);

        AssertSuccess(await function.Run(Input()));
        Assert.Equal([("X", 0), ("X ABCD", 0)], _calls);
        Assert.Equal(Top, Assert.Single(_registrations));
    }

    [Fact]
    public async Task Run_NoMatchingTitle_StopsAfterSixSearches()
    {
        var function = Create(_ => [new() { Title = "Y", Url = Top }]);

        AssertBadRequest(await function.Run(Input()));
        Assert.Equal([("X", 0), ("X", 1), ("X", 2), ("X ABCD", 0), ("X ABCD", 1), ("X ABCD", 2)], _calls);
        Assert.Empty(_registrations);
    }

    [Fact]
    public async Task Run_RateLimited_DoesNotRetry()
    {
        var function = Create(_ => throw new Experience2NotionException("ステータスコード: 429"));

        AssertBadRequest(await function.Run(Input()));
        Assert.Equal(("X", 0), Assert.Single(_calls));
        Assert.Empty(_registrations);
    }

    [Fact]
    public async Task Run_InvalidInput_PropagatesCurrentExceptions()
    {
        var function = Create(_ => [new() { Title = "X", Url = Top }]);

        await Assert.ThrowsAsync<JsonException>(() => function.Run(Request("{")));
        await Assert.ThrowsAsync<IndexOutOfRangeException>(() => function.Run(Input(address: "X")));
        Assert.Empty(_calls);
        await Assert.ThrowsAsync<FormatException>(() => function.Run(Input(date: "invalid")));
        await Assert.ThrowsAsync<FormatException>(() => function.Run(Input(photos: ["!"])));
        Assert.Equal(2, _calls.Count);
        Assert.Empty(_registrations);
    }
}
