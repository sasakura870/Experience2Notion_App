using Experience2Notion.Models.MusicAlbums;
using Experience2Notion.Models.Notions;
using Google.Apis.Books.v1.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using System.Text;
using System.Text.Json;
using static Experience2Notion_App.Tests.FunctionChecks;

namespace Experience2Notion_App.Tests;

internal static class FunctionChecks
{
    public static HttpRequest Request(object input)
    {
        var request = new DefaultHttpContext().Request;
        request.Method = "POST";
        request.Body = new MemoryStream(input is string raw
            ? Encoding.UTF8.GetBytes(raw)
            : JsonSerializer.SerializeToUtf8Bytes(input));
        return request;
    }

    public static Task<CreatePageResponse> Page() => Task.FromResult(new CreatePageResponse { Url = "page" });

    public static void AssertSuccess(IActionResult result)
    {
        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.Equal(200, ok.StatusCode);
        Assert.Equal("page", JsonSerializer.SerializeToElement(ok.Value).GetProperty("url").GetString());
    }

    public static void AssertBadRequest(IActionResult result)
        => Assert.Equal(400, Assert.IsType<BadRequestObjectResult>(result).StatusCode);

    public static Task<string> NoUpload(string name, byte[] bytes, string mime)
        => throw new InvalidOperationException();
}

public class CreateBookPageFunctionTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Run_BlankOrMalformed_DoesNotCallServices(bool malformed)
    {
        var function = new CreateBookPageFunction(NullLogger<CreateBookPageFunction>.Instance,
            _ => throw new InvalidOperationException(), (_, _) => throw new InvalidOperationException(),
            NoUpload, (_, _, _, _, _) => throw new InvalidOperationException());

        if (malformed)
            await Assert.ThrowsAsync<JsonException>(() => function.Run(Request("{")));
        else
            AssertBadRequest(await function.Run(Request(new { isbn = " " })));
    }

    [Fact]
    public async Task Run_ValidBook_UploadsCoverBeforeCreatingPage()
    {
        var function = new CreateBookPageFunction(NullLogger<CreateBookPageFunction>.Instance,
            isbn => Task.FromResult(new Volume.VolumeInfoData { Title = isbn }),
            (_, _) => Task.FromResult((new byte[] { 1 }, "image/png")),
            (_, bytes, mime) =>
            {
                Assert.Equal("image/png", mime);
                Assert.Equal(1, Assert.Single(bytes));
                return Task.FromResult("cover");
            },
            (title, authors, _, _, id) =>
            {
                Assert.Equal("123", title);
                Assert.Empty(authors);
                Assert.Equal("cover", id);
                return Page();
            });

        AssertSuccess(await function.Run(Request(new { isbn = "123" })));
    }
}

public class CreateMusicAlbumPageFunctionTests
{
    [Theory]
    [InlineData(" ", "Y")]
    [InlineData("X", " ")]
    public async Task Run_BlankField_SkipsSearchAndRegistration(string title, string artist)
    {
        var function = new CreateMusicAlbumPageFunction(NullLogger<CreateMusicAlbumPageFunction>.Instance,
            (_, _) => throw new InvalidOperationException(), _ => throw new InvalidOperationException(),
            NoUpload, (_, _, _, _, _) => throw new InvalidOperationException());

        AssertBadRequest(await function.Run(Request(new { title, artist })));
    }

    [Fact]
    public async Task Run_NoAlbum_ReturnsBadRequestWithoutUpload()
    {
        var function = new CreateMusicAlbumPageFunction(NullLogger<CreateMusicAlbumPageFunction>.Instance,
            (_, _) => Task.FromResult<Album?>(null), _ => throw new InvalidOperationException(),
            NoUpload, (_, _, _, _, _) => throw new InvalidOperationException());

        AssertBadRequest(await function.Run(Request(new { title = "X", artist = "Y" })));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Run_AlbumFound_UploadsFirstImageOrEmptyArray(bool hasImage)
    {
        var album = new Album { Images = hasImage ? [new() { Url = "first" }, new() { Url = "second" }] : [] };
        var function = new CreateMusicAlbumPageFunction(NullLogger<CreateMusicAlbumPageFunction>.Instance,
            (_, _) => Task.FromResult<Album?>(album),
            url =>
            {
                Assert.True(hasImage);
                Assert.Equal("first", url);
                return Task.FromResult<byte[]>([1]);
            },
            (_, bytes, mime) =>
            {
                Assert.Equal("image/jpeg", mime);
                Assert.Equal(hasImage ? 1 : 0, bytes.Length);
                return Task.FromResult("image");
            },
            (_, _, _, _, id) =>
            {
                Assert.Equal("image", id);
                return Page();
            });

        AssertSuccess(await function.Run(Request(new { title = "X", artist = "Y" })));
    }
}
