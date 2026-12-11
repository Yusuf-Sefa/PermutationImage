
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.PixelFormats;

namespace PermutationImageApp.Service;

public class PermutationService : IPermutationImageService
{
    public const int MinKeyLength = 1;
    public const int MaxKeyLength = 9;

    public Rgba32[] ImageToPixel(Stream imageStream, out int width, out int height)
    {
        ArgumentNullException.ThrowIfNull(imageStream);

        using Image<Rgba32> image = Image.Load<Rgba32>(imageStream);
        width = image.Width;
        height = image.Height;

        var pixels = new Rgba32[width * height];
        image.CopyPixelDataTo(pixels);

        return pixels;
    }

    public byte[] PixelToImage(Rgba32[] pixels, int width, int height)
    {
        ArgumentNullException.ThrowIfNull(pixels);
        if (width <= 0 || height <= 0)
            throw new ArgumentOutOfRangeException(nameof(width), "Genişlik ve yükseklik sıfırdan büyük olmalıdır.");

        if (pixels.Length != width * height)
            throw new ArgumentException("Piksel dizisi uzunluğu genişlik * yükseklik ile uyuşmuyor.", nameof(pixels));

        using var image = Image.LoadPixelData<Rgba32>(pixels, width, height);
        using var ms = new MemoryStream();
        var encoder = new PngEncoder
        {
            CompressionLevel = PngCompressionLevel.Level3
        };
        image.Save(ms, encoder);

        return ms.ToArray();
    }

    public Rgba32[] Encryption(Rgba32[] pixels, int[] key)
    {
        ValidateInputs(pixels, key);

        int blockSize = key.Length;
        var result = new Rgba32[pixels.Length];
        int fullBlocks = pixels.Length / blockSize;

        for (int b = 0; b < fullBlocks; b++)
        {
            int offset = b * blockSize;
            for (int i = 0; i < blockSize; i++)
            {
                int targetIndex = offset + (key[i] - 1);
                result[targetIndex] = pixels[offset + i];
            }
        }

        int processedCount = fullBlocks * blockSize;
        for (int i = processedCount; i < pixels.Length; i++)
        {
            result[i] = pixels[i];
        }

        return result;
    }

    public Rgba32[] Decryption(Rgba32[] pixels, int[] key)
    {
        ValidateInputs(pixels, key);

        int blockSize = key.Length;
        var result = new Rgba32[pixels.Length];
        int fullBlocks = pixels.Length / blockSize;

        for (int b = 0; b < fullBlocks; b++)
        {
            int offset = b * blockSize;
            for (int i = 0; i < blockSize; i++)
            {
                int sourceIndex = offset + (key[i] - 1);
                result[offset + i] = pixels[sourceIndex];
            }
        }

        int processedCount = fullBlocks * blockSize;
        for (int i = processedCount; i < pixels.Length; i++)
        {
            result[i] = pixels[i];
        }

        return result;
    }

    private static void ValidateInputs(Rgba32[] pixels, int[] key)
    {
        ArgumentNullException.ThrowIfNull(pixels);
        ArgumentNullException.ThrowIfNull(key);

        if (key.Length < MinKeyLength || key.Length > MaxKeyLength)
        {
            throw new ArgumentOutOfRangeException(
                nameof(key),
                $"Permütasyon anahtarı {MinKeyLength} ile {MaxKeyLength} elemanlı olmalıdır.");
        }

        var seen = new bool[key.Length + 1];
        for (int i = 0; i < key.Length; i++)
        {
            int value = key[i];
            if (value < 1 || value > key.Length)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(key),
                    $"Anahtar değerleri 1 ile {key.Length} arasında olmalıdır.");
            }

            if (seen[value])
            {
                throw new ArgumentException(
                    "Permütasyon anahtarı tekrarlayan sayı içeremez.",
                    nameof(key));
            }

            seen[value] = true;
        }
    }
}