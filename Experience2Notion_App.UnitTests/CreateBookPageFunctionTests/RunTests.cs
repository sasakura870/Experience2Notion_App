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
}
