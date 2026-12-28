using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using KurdStudio.AdminApi.Models.DTOs;
using KurdStudio.AdminApi.Models.Shared;
using NSubstitute;

namespace KurdStudio.AdminApi.Tests;

public class ContentEndpointTests : IDisposable
{
    private readonly AdminApiFactory _factory = new();
    private readonly HttpClient _client;

    public ContentEndpointTests() => _client = _factory.CreateClientWithToken(AdminApiFactory.CreateToken());

    public void Dispose() => _factory.Dispose();

    private static ArtworkRequest Artwork(string slug = "dawn") => new("Dawn", slug, 1, 1, null, false, 0);

    [Fact]
    public async Task Creating_an_artwork_saves_it_and_returns_its_address()
    {
        _factory.Artworks.CreateAsync(Arg.Any<Artwork>()).Returns(42);

        var response = await _client.PostAsJsonAsync("/api/artworks", Artwork());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("/api/artworks/42", response.Headers.Location?.ToString());
        await _factory.Artworks.Received(1).CreateAsync(Arg.Is<Artwork>(a => a.Title == "Dawn" && a.Slug == "dawn"));
    }

    [Fact]
    public async Task An_invalid_artwork_is_not_saved()
    {
        var response = await _client.PostAsJsonAsync("/api/artworks", Artwork(slug: "Not A Slug"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await _factory.Artworks.DidNotReceiveWithAnyArgs().CreateAsync(default!);
    }

    [Fact]
    public async Task Deleting_a_missing_artwork_returns_not_found()
    {
        _factory.Artworks.GetByIdAsync(99).Returns((Artwork?)null);

        var response = await _client.DeleteAsync("/api/artworks/99");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        await _factory.Artworks.DidNotReceiveWithAnyArgs().DeleteAsync(default);
    }

    [Theory]
    [InlineData(new int[0], HttpStatusCode.BadRequest)]
    [InlineData(new[] { 1, 2 }, HttpStatusCode.OK)]
    public async Task Batch_delete_needs_at_least_one_id(int[] ids, HttpStatusCode expected)
    {
        var request = new HttpRequestMessage(HttpMethod.Delete, "/api/artworks/batch")
        {
            Content = JsonContent.Create(new BatchDeleteRequest(ids))
        };

        Assert.Equal(expected, (await _client.SendAsync(request)).StatusCode);
    }

    [Fact]
    public async Task Upload_refuses_files_that_are_not_images()
    {
        var file = new ByteArrayContent([1, 2, 3]);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");

        var response = await _client.PostAsync("/api/images/upload", new MultipartFormDataContent { { file, "file", "cv.pdf" } });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await _factory.Images.DidNotReceiveWithAnyArgs().UploadAsync(default!);
    }
}
