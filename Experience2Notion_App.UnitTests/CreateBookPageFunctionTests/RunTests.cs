using Experience2Notion.Exceptions;
using Microsoft.AspNetCore.Mvc;
using Google.Apis.Books.v1.Data;
using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using static Experience2Notion_App.UnitTests.Helpers.FunctionChecks;

namespace Experience2Notion_App.UnitTests.CreateBookPageFunctionTests;

public class RunTests
{
    private static CreateBookPageFunction CreateWithoutServices()
        => new(NullLogger<CreateBookPageFunction>.Instance,
            _ => throw new InvalidOperationException(), (_, _) => throw new InvalidOperationException(),
            NoUpload, (_, _, _, _, _) => throw new InvalidOperationException());

    [Fact]
    public async Task ISBNが空白の場合は検索と登録を行わず400を返す()
    {
        var function = CreateWithoutServices();

        var result = await function.Run(Request(new { isbn = " " }));

        AssertBadRequest(result);
    }

    [Fact]
    public async Task JSONが不正な場合は検索せずJsonExceptionを送出する()
    {
        var function = CreateWithoutServices();

        var act = () => function.Run(Request("{"));

        await Assert.ThrowsAsync<JsonException>(act);
    }

    [Fact]
    public async Task 書影のアップロード後に画像IDを登録し作成したページのURLを返す()
    {
        var uploads = new List<(byte[] Bytes, string Mime)>();
        var pages = new List<(string Title, IEnumerable<string> Authors, string Id)>();
        var function = new CreateBookPageFunction(NullLogger<CreateBookPageFunction>.Instance,
            isbn => Task.FromResult(new Volume.VolumeInfoData { Title = isbn }),
            (_, _) => Task.FromResult((new byte[] { 1 }, "image/png")),
            (_, bytes, mime) =>
            {
                uploads.Add((bytes, mime));
                return Task.FromResult("cover");
            },
            (title, authors, _, _, id) =>
            {
                pages.Add((title, authors, id));
                return Page();
            });

        var result = await function.Run(Request(new { isbn = "123" }));

        AssertSuccess(result);
        var upload = Assert.Single(uploads);
        Assert.Equal("image/png", upload.Mime);
        Assert.Equal(1, Assert.Single(upload.Bytes));
        var page = Assert.Single(pages);
        Assert.Equal("123", page.Title);
        Assert.Empty(page.Authors);
        Assert.Equal("cover", page.Id);
    }

    [Fact]
    public async Task 書籍検索で独自例外が発生した場合は後続処理を行わず400と例外メッセージを返す()
    {
        const string message = "書籍検索に失敗しました。";
        var calls = new List<string>();
        var function = new CreateBookPageFunction(NullLogger<CreateBookPageFunction>.Instance,
            _ =>
            {
                calls.Add("search");
                throw new Experience2NotionException(message);
            },
            (_, _) =>
            {
                calls.Add("download");
                return Task.FromResult((new byte[] { 1 }, "image/png"));
            },
            (_, _, _) =>
            {
                calls.Add("upload");
                return Task.FromResult("cover");
            },
            (_, _, _, _, _) =>
            {
                calls.Add("register");
                return Page();
            });

        var result = await function.Run(Request(new { isbn = "123" }));

        var error = Assert.IsType<BadRequestObjectResult>(result);
        Assert.Equal(400, error.StatusCode);
        Assert.Equal(message, error.Value);
        Assert.Equal(["search"], calls);
    }

    [Fact]
    public async Task 書影取得で独自例外が発生した場合は後続処理を行わず400と例外メッセージを返す()
    {
        const string message = "書影取得に失敗しました。";
        var calls = new List<string>();
        var function = new CreateBookPageFunction(NullLogger<CreateBookPageFunction>.Instance,
            _ =>
            {
                calls.Add("search");
                return Task.FromResult(new Volume.VolumeInfoData { Title = "架空の本" });
            },
            (_, _) =>
            {
                calls.Add("download");
                throw new Experience2NotionException(message);
            },
            (_, _, _) =>
            {
                calls.Add("upload");
                return Task.FromResult("cover");
            },
            (_, _, _, _, _) =>
            {
                calls.Add("register");
                return Page();
            });

        var result = await function.Run(Request(new { isbn = "123" }));

        var error = Assert.IsType<BadRequestObjectResult>(result);
        Assert.Equal(400, error.StatusCode);
        Assert.Equal(message, error.Value);
        Assert.Equal(["search", "download"], calls);
    }
}
