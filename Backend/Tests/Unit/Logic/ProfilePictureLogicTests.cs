using Helse.Api.Logic;
using SkiaSharp;

namespace Tests.Unit.Logic;

public class ProfilePictureLogicTests
{
    [Fact]
    public void TryResize_ShrinksLargeImageToFit800By800_AndPreservesAspectRatio()
    {
        var source = CreatePng(1600, 1200);

        var success = ProfilePictureLogic.TryResize(source, out var resized);

        Assert.True(success);
        Assert.NotNull(resized);
        using var image = SKBitmap.Decode(resized);
        Assert.NotNull(image);
        Assert.Equal(800, image.Width);
        Assert.Equal(600, image.Height);
    }

    [Fact]
    public void TryResize_LeavesSmallImageUnchanged()
    {
        var source = CreatePng(400, 300);

        var success = ProfilePictureLogic.TryResize(source, out var resized);

        Assert.True(success);
        Assert.Same(source, resized);
    }

    [Fact]
    public void TryResize_RejectsInvalidImageData()
    {
        var success = ProfilePictureLogic.TryResize([1, 2, 3], out var resized);

        Assert.False(success);
        Assert.Null(resized);
    }

    private static byte[] CreatePng(int width, int height)
    {
        using var bitmap = new SKBitmap(width, height);
        using var image = SKImage.FromBitmap(bitmap);
        using var encoded = image.Encode(SKEncodedImageFormat.Png, 100);
        return encoded.ToArray();
    }
}
