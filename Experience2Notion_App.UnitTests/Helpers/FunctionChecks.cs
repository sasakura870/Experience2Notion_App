using Experience2Notion.Models.Notions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Text;
using System.Text.Json;

namespace Experience2Notion_App.UnitTests.Helpers;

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
    {
        var error = Assert.IsType<BadRequestObjectResult>(result);
        Assert.Equal(400, error.StatusCode);
        Assert.False(string.IsNullOrWhiteSpace(Assert.IsType<string>(error.Value)));
    }

    public static Task<string> NoUpload(string name, byte[] bytes, string mime)
        => throw new InvalidOperationException();
}
