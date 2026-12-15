using Experience2Notion.Models.Notions;
using Google.Apis.Books.v1.Data;
using Experience2Notion.Exceptions;
using Experience2Notion.Services;
using Experience2Notion_App.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace Experience2Notion_App;

public class CreateBookPageFunction
{
    private readonly ILogger<CreateBookPageFunction> _logger;
    private readonly Func<string, Task<Volume.VolumeInfoData>> _search;
    private readonly Func<string, Volume.VolumeInfoData, Task<(byte[] ImageData, string Mime)>> _download;
    private readonly Func<string, byte[], string, Task<string>> _upload;
    private readonly Func<string, IEnumerable<string>, string, string, string, Task<CreatePageResponse>> _createPage;

    public CreateBookPageFunction(ILogger<CreateBookPageFunction> logger, GoogleBookSeacher googleBookSeacher, BookCoverClient bookCoverClient, NotionClient notionClient)
        : this(logger, googleBookSeacher.SearchByIsbnAsync, bookCoverClient.DownloadCoverAsync,
            notionClient.UploadImageAsync, notionClient.CreateBookPageAsync) { }

    internal CreateBookPageFunction(
        ILogger<CreateBookPageFunction> logger,
        Func<string, Task<Volume.VolumeInfoData>> search,
        Func<string, Volume.VolumeInfoData, Task<(byte[] ImageData, string Mime)>> download,
        Func<string, byte[], string, Task<string>> upload,
        Func<string, IEnumerable<string>, string, string, string, Task<CreatePageResponse>> createPage)
    {
        _logger = logger;
        _search = search;
        _download = download;
        _upload = upload;
        _createPage = createPage;
    }

    [Function("CreateBookPage")]
    public async Task<IActionResult> Run([HttpTrigger(AuthorizationLevel.Function, "post")] HttpRequest req)
    {
        try
        {
            var requestBody = await new StreamReader(req.Body).ReadToEndAsync();
            _logger.LogInformation(requestBody);
            var data = JsonSerializer.Deserialize<CreateBookRequest>(requestBody);
            if (data is null || string.IsNullOrWhiteSpace(data.Isbn))
            {
                return new BadRequestObjectResult("ISBNが指定されていません。");
            }

            var book = await _search(data.Isbn);
            var (imageData, mime) = await _download(data.Isbn, book);
            var imageId = await _upload($"{book.Title}.jpg", imageData, mime);
            var result = await _createPage(book.Title, book.Authors ?? [], book.CanonicalVolumeLink, book.PublishedDate, imageId);
            return new OkObjectResult(result);
        }
        catch (Experience2NotionException ex)
        {
            return new BadRequestObjectResult(ex.Message);
        }
    }
}
