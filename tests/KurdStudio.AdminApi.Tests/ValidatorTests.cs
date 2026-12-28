using KurdStudio.AdminApi.Models.DTOs;
using KurdStudio.AdminApi.Validators;

namespace KurdStudio.AdminApi.Tests;

public class ValidatorTests
{
    private static ArtworkRequest Artwork(string title = "Dawn", string slug = "dawn", int typeId = 1, int imageId = 1) =>
        new(title, slug, typeId, imageId, null, false, 0);

    [Theory]
    [InlineData("dawn", true)]
    [InlineData("dawn-at-the-quay-2", true)]
    [InlineData("Dawn", false)]
    [InlineData("dawn at the quay", false)]
    [InlineData("-dawn", false)]
    [InlineData("dawn--quay", false)]
    [InlineData("", false)]
    public void Artwork_slug_must_be_lowercase_words_joined_by_single_hyphens(string slug, bool expected) =>
        Assert.Equal(expected, new ArtworkRequestValidator().Validate(Artwork(slug: slug)).IsValid);

    [Fact]
    public void Artwork_needs_a_title_type_and_image()
    {
        var result = new ArtworkRequestValidator().Validate(Artwork(title: "", typeId: 0, imageId: 0));

        Assert.Equal(["ArtworkTypeId", "ImageId", "Title"], result.Errors.Select(e => e.PropertyName).Distinct().Order());
    }

    [Theory]
    [InlineData(1000, true)]
    [InlineData(1001, false)]
    public void Writing_excerpt_is_limited_to_1000_characters(int length, bool expected)
    {
        var request = new WritingRequest("Title", "title", 1, null, new string('a', length), null, null, null, null, 0);

        Assert.Equal(expected, new WritingRequestValidator().Validate(request).IsValid);
    }

    [Theory]
    [InlineData("admin", "pass", true)]
    [InlineData("", "pass", false)]
    [InlineData("admin", "", false)]
    public void Login_needs_username_and_password(string username, string password, bool expected) =>
        Assert.Equal(expected, new LoginRequestValidator().Validate(new LoginRequest(username, password)).IsValid);
}
