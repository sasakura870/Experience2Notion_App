using Experience2Notion.Exceptions;
using Experience2Notion.Models.Braves;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using System.Text.Json;
using static Experience2Notion_App.UnitTests.Helpers.FunctionChecks;

namespace Experience2Notion_App.UnitTests.CreateRestaurantPageFunctionTests;

public class RunTests
{
    private const string Top = "https://tabelog.com/a/b/c/123/";
    private readonly List<(string Query, int Offset)> _calls = [];
    private readonly List<(string Name, string Address, string Url, string Date, string[] Ids)> _registrations = [];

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
                _registrations.Add((name, address, url, date, ids.ToArray()));
                return Page();
            });

    [Theory]
    [InlineData(" ", "value")]
    [InlineData("X", " ")]
    public async Task 店名または住所が空白なら検索と登録を行わず400を返す(string name, string address)
    {
        var function = Create(_ => throw new InvalidOperationException());

        var result = await function.Run(Input(name, address));

        AssertBadRequest(result);
        Assert.Empty(_calls);
        Assert.Empty(_registrations);
    }

    [Fact]
    public async Task 検索結果が0件なら正規化した住所を加えて再検索する()
    {
        var function = Create(count => count == 1
            ? throw new Experience2NotionException("検索結果が見つかりませんでした。")
            : [new() { Title = "X", Url = Top }]);

        var result = await function.Run(Input(address: "X\n0\nA B\nC,　D\nE"));

        AssertSuccess(result);
        Assert.Equal([("X", 0), ("X ABCD", 0)], _calls);
        Assert.Equal("ABCD", Assert.Single(_registrations).Address);
    }

    [Fact]
    public async Task 店舗トップ以外を除外して店舗ページを登録しURLを返す()
    {
        var function = Create(_ =>
            [new() { Title = "X", Url = Top + "menu/" }, new() { Title = "X - Y", Url = Top }]);

        var result = await function.Run(Input());

        AssertSuccess(result);
        var page = Assert.Single(_registrations);
        Assert.Equal(Top, page.Url);
        Assert.Equal("X", page.Name);
        Assert.Equal("2025-02-03", page.Date);
        Assert.Empty(page.Ids);
    }

    [Fact]
    public async Task 店名が一致しなければ各クエリ3回まで検索して400を返す()
    {
        var function = Create(_ => [new() { Title = "Y", Url = Top }]);

        var result = await function.Run(Input());

        AssertBadRequest(result);
        Assert.Equal([("X", 0), ("X", 1), ("X", 2), ("X ABCD", 0), ("X ABCD", 1), ("X ABCD", 2)], _calls);
        Assert.Empty(_registrations);
    }

    [Fact]
    public async Task 検索が429の場合は再検索せず400を返す()
    {
        var function = Create(_ => throw new Experience2NotionException("ステータスコード: 429"));

        var result = await function.Run(Input());

        AssertBadRequest(result);
        Assert.Equal(("X", 0), Assert.Single(_calls));
        Assert.Empty(_registrations);
    }

    [Fact]
    public async Task JSONが不正な場合は登録せずJsonExceptionを送出する()
    {
        var function = Create(_ => throw new InvalidOperationException());

        var act = () => function.Run(Request("{"));

        await Assert.ThrowsAsync<JsonException>(act);
        Assert.Empty(_calls);
        Assert.Empty(_registrations);
    }

    [Fact]
    public async Task 住所の行数が不足する場合は登録せずIndexOutOfRangeExceptionを送出する()
    {
        var function = Create(_ => throw new InvalidOperationException());

        var act = () => function.Run(Input(address: "X"));

        await Assert.ThrowsAsync<IndexOutOfRangeException>(act);
        Assert.Empty(_calls);
        Assert.Empty(_registrations);
    }

    [Fact]
    public async Task 訪問日が不正な場合は登録せずFormatExceptionを送出する()
    {
        var function = Create(_ => [new() { Title = "X", Url = Top }]);

        var act = () => function.Run(Input(date: "invalid"));

        await Assert.ThrowsAsync<FormatException>(act);
        Assert.Empty(_registrations);
    }

    [Fact]
    public async Task 写真のBase64が不正な場合は登録せずFormatExceptionを送出する()
    {
        var function = Create(_ => [new() { Title = "X", Url = Top }]);

        var act = () => function.Run(Input(photos: ["!"]));

        await Assert.ThrowsAsync<FormatException>(act);
        Assert.Empty(_registrations);
    }
}
