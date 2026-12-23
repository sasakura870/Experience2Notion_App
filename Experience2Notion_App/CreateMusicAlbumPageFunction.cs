using Experience2Notion.Models.Notions;
using Experience2Notion.Models.MusicAlbums;
using Experience2Notion.Services;
using Experience2Notion_App.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using System.Net.Mime;
using System.Text.Json;

namespace Experience2Notion_App;

public class CreateMusicAlbumPageFunction
{
    private readonly ILogger<CreateMusicAlbumPageFunction> _logger;
    private readonly Func<string, string, Task<Album?>> _search;
    private readonly Func<string, Task<byte[]>> _download;
    private readonly Func<string, byte[], string, Task<string>> _upload;
    private readonly Func<string, IEnumerable<string>, string, string, string, Task<CreatePageResponse>> _createPage;

    public CreateMusicAlbumPageFunction(ILogger<CreateMusicAlbumPageFunction> logger, MusicAlbumSearchClient musicAlbumSearchClient, NotionClient notionClient)
        : this(logger, musicAlbumSearchClient.SearchAlbumAsync, DownloadAsync,
            notionClient.UploadImageAsync, notionClient.CreateMusicAlbumPageAsync) { }

    internal CreateMusicAlbumPageFunction(
        ILogger<CreateMusicAlbumPageFunction> logger,
        Func<string, string, Task<Album?>> search,
        Func<string, Task<byte[]>> download,
        Func<string, byte[], string, Task<string>> upload,
        Func<string, IEnumerable<string>, string, string, string, Task<CreatePageResponse>> createPage)
    {
        _logger = logger;
        _search = search;
        _download = download;
        _upload = upload;
        _createPage = createPage;
    }

    private static async Task<byte[]> DownloadAsync(string url)
    {
        using var httpClient = new HttpClient();
        return await httpClient.GetByteArrayAsync(url);
    }

    [Function("CreateMusicAlbumPage")]
    public async Task<IActionResult> Run([HttpTrigger(AuthorizationLevel.Function, "post")] HttpRequest req)
    {
        var requestBody = await new StreamReader(req.Body).ReadToEndAsync();
        _logger.LogInformation(requestBody);
        var album = JsonSerializer.Deserialize<CreateMusicAlbumRequest>(requestBody);
        if (album is null || string.IsNullOrWhiteSpace(album.Title) || string.IsNullOrWhiteSpace(album.Artist))
        {
            return new BadRequestObjectResult($"アルバム名もしくはアーティスト名が指定されていません。");
        }
        Album? albumData;
        try
        {
            albumData = await _search(album.Title, album.Artist);
        }
        catch (HttpRequestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.ServiceUnavailable)
        {
            return new ObjectResult("音楽検索サービスを一時的に利用できません。時間をおいて再度お試しください。")
            {
                StatusCode = StatusCodes.Status503ServiceUnavailable,
            };
        }
        if (albumData is null)
        {
            return new BadRequestObjectResult($"指定されたアルバムが見つかりませんでした。Title: {album.Title}, Artist: {album.Artist}");
        }
        var imageData = Array.Empty<byte>();
        if (albumData.Images.Count != 0)
        {
            imageData = await _download(albumData.Images[0].Url);
        }
        var imageId = await _upload($"{albumData.Name}.jpg", imageData, MediaTypeNames.Image.Jpeg);
        var result = await _createPage(albumData.Name, albumData.Artists.Select(artist => artist.Name), albumData.ExternalUrl, albumData.ReleaseDate, imageId);
        return new OkObjectResult(result);
    }
}
