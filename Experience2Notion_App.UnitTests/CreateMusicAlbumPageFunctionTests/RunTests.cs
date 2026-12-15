using Experience2Notion.Models.MusicAlbums;
using Microsoft.Extensions.Logging.Abstractions;
using static Experience2Notion_App.UnitTests.Helpers.FunctionChecks;

namespace Experience2Notion_App.UnitTests.CreateMusicAlbumPageFunctionTests;

public class RunTests
{
    private readonly List<string> _downloads = [];
    private readonly List<(byte[] Bytes, string Mime)> _uploads = [];
    private readonly List<string> _registeredIds = [];

    private CreateMusicAlbumPageFunction Create(Album? album)
        => new(NullLogger<CreateMusicAlbumPageFunction>.Instance,
            (_, _) => Task.FromResult(album),
            url =>
            {
                _downloads.Add(url);
                return Task.FromResult<byte[]>([1]);
            },
            (_, bytes, mime) =>
            {
                _uploads.Add((bytes, mime));
                return Task.FromResult("image");
            },
            (_, _, _, _, id) =>
            {
                _registeredIds.Add(id);
                return Page();
            });

    [Theory]
    [InlineData(" ", "Y")]
    [InlineData("X", " ")]
    public async Task タイトルまたはアーティストが空白なら検索と登録を行わず400を返す(string title, string artist)
    {
        var function = new CreateMusicAlbumPageFunction(NullLogger<CreateMusicAlbumPageFunction>.Instance,
            (_, _) => throw new InvalidOperationException(), _ => throw new InvalidOperationException(),
            NoUpload, (_, _, _, _, _) => throw new InvalidOperationException());

        var result = await function.Run(Request(new { title, artist }));

        AssertBadRequest(result);
    }

    [Fact]
    public async Task アルバム候補がなければアップロードと登録を行わず400を返す()
    {
        var function = Create(null);

        var result = await function.Run(Request(new { title = "X", artist = "Y" }));

        AssertBadRequest(result);
        Assert.Empty(_downloads);
        Assert.Empty(_uploads);
        Assert.Empty(_registeredIds);
    }

    [Fact]
    public async Task 画像がない場合も空配列でアップロードを試みる()
    {
        var function = Create(new Album());

        var result = await function.Run(Request(new { title = "X", artist = "Y" }));

        AssertSuccess(result);
        Assert.Empty(_downloads);
        var upload = Assert.Single(_uploads);
        Assert.Equal("image/jpeg", upload.Mime);
        Assert.Empty(upload.Bytes);
        Assert.Equal("image", Assert.Single(_registeredIds));
    }

    [Fact]
    public async Task 複数画像がある場合は先頭だけをアップロードして登録したページのURLを返す()
    {
        var function = Create(new Album { Images = [new() { Url = "first" }, new() { Url = "second" }] });

        var result = await function.Run(Request(new { title = "X", artist = "Y" }));

        AssertSuccess(result);
        Assert.Equal("first", Assert.Single(_downloads));
        var upload = Assert.Single(_uploads);
        Assert.Equal("image/jpeg", upload.Mime);
        Assert.Equal(1, Assert.Single(upload.Bytes));
        Assert.Equal("image", Assert.Single(_registeredIds));
    }
}
