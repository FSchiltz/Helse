using SkiaSharp;

namespace Helse.Api.Logic;

internal static class ProfilePictureLogic
{
    private const int MaxDimension = 800;

    public static bool TryResize(byte[]? profilePicture, out byte[]? resizedPicture)
    {
        resizedPicture = profilePicture;
        if (profilePicture is null)
        {
            return true;
        }

        using var stream = new MemoryStream(profilePicture, writable: false);
        using var codec = SKCodec.Create(stream);
        if (codec is null)
        {
            resizedPicture = null;
            return false;
        }

        using var image = SKBitmap.Decode(codec);
        if (image is null)
        {
            resizedPicture = null;
            return false;
        }

        if (image.Width <= MaxDimension && image.Height <= MaxDimension)
        {
            return true;
        }

        var scale = Math.Min((double)MaxDimension / image.Width, (double)MaxDimension / image.Height);
        var width = (int)Math.Round(image.Width * scale);
        var height = (int)Math.Round(image.Height * scale);
        using var resizedImage = image.Resize(new SKImageInfo(width, height), new SKSamplingOptions(SKCubicResampler.Mitchell));
        if (resizedImage is null)
        {
            throw new InvalidOperationException("Failed to resize the profile picture.");
        }

        using var encoded = resizedImage.Encode(SKEncodedImageFormat.Png, 100);
        resizedPicture = encoded.ToArray();
        return true;
    }
}
