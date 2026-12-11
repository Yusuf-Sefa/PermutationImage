using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PermutationImageApp.Service;
using SixLabors.ImageSharp.PixelFormats;

public class PermutationModel : PageModel
{
    private readonly IPermutationImageService _permutationImageService;

    public PermutationModel(IPermutationImageService permutationImageService)
    {
        _permutationImageService = permutationImageService;
    }

    [BindProperty]
    public string SelectedOperation { get; set; } = "Encrypt";

    [BindProperty]
    [Required(ErrorMessage = "Lütfen bir permütasyon anahtarı girin (ör. 3,1,4,2).")]
    public string PermutationKeyInput { get; set; } = "3,1,4,2";

    [BindProperty]
    [Required(ErrorMessage = "Lütfen bir PNG dosyası seçin.")]
    public IFormFile? UploadedImage { get; set; }

    public string? OutputImageBase64 { get; set; }

    public string OutputFileName { get; set; } = "output.png";

    public void OnGet()
    {
    }

    public IActionResult OnPost()
    {
        if (!ModelState.IsValid)
            return Page();

        if (UploadedImage is null || UploadedImage.Length == 0)
        {
            ModelState.AddModelError(nameof(UploadedImage), "Geçerli bir PNG dosyası yükleyin.");
            return Page();
        }

        if (!TryParseKey(PermutationKeyInput, out int[] key, out string parseError))
        {
            ModelState.AddModelError(nameof(PermutationKeyInput), parseError);
            return Page();
        }

        try
        {
            using Stream inputStream = UploadedImage.OpenReadStream();
            Rgba32[] pixels = _permutationImageService.ImageToPixel(inputStream, out int width, out int height);

            Rgba32[] processedPixels = SelectedOperation switch
            {
                "Encrypt" => _permutationImageService.Encryption(pixels, key),
                "Decrypt" => _permutationImageService.Decryption(pixels, key),
                _ => throw new InvalidOperationException("Geçersiz işlem seçimi.")
            };

            byte[] pngBytes = _permutationImageService.PixelToImage(processedPixels, width, height);

            string baseName = Path.GetFileNameWithoutExtension(UploadedImage.FileName);
            string suffix = SelectedOperation == "Encrypt" ? "_encrypted" : "_decrypted";
            OutputFileName = $"{baseName}{suffix}.png";
            OutputImageBase64 = $"data:image/png;base64,{Convert.ToBase64String(pngBytes)}";
        }
        catch (Exception ex) when (ex is ArgumentException or ArgumentOutOfRangeException or InvalidOperationException)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, $"Görüntü işlenirken hata oluştu: {ex.Message}");
        }

        return Page();
    }

    private static bool TryParseKey(string input, out int[] key, out string errorMessage)
    {
        key = Array.Empty<int>();
        errorMessage = string.Empty;

        string[] parts = input.Split([',', ';', ' ', '\t'], StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < PermutationService.MinKeyLength || parts.Length > PermutationService.MaxKeyLength)
        {
            errorMessage = $"Anahtar uzunluğu {PermutationService.MinKeyLength} ile {PermutationService.MaxKeyLength} arasında olmalıdır.";
            return false;
        }

        var parsed = new int[parts.Length];
        for (int i = 0; i < parts.Length; i++)
        {
            if (!int.TryParse(parts[i].Trim(), out parsed[i]))
            {
                errorMessage = $"'{parts[i].Trim()}' geçerli bir tam sayı değil.";
                return false;
            }
        }

        key = parsed;
        return true;
    }
}