
using SixLabors.ImageSharp.PixelFormats;

namespace PermutationImageApp.Service;

public interface IPermutationImageService
{
    Rgba32[] Encryption(Rgba32[] pixels, int[] key);
    Rgba32[] Decryption(Rgba32[] pixels, int[] key);
    Rgba32[] ImageToPixel(Stream imageStream, out int width, out int height);
    byte[] PixelToImage(Rgba32[] pixels, int width, int height);
}