using System.Globalization;
using ISKOTrack.Models;
using Microsoft.AspNetCore.Http;

namespace ISKOTrack.Services;

public static class UploadRules
{
    public const long MaxBytes = 5L * 1024 * 1024;

    private static readonly Dictionary<string, string> ContentTypes =
        new(StringComparer.OrdinalIgnoreCase)
        {
            [".pdf"] = "application/pdf",
            [".jpg"] = "image/jpeg",
            [".jpeg"] = "image/jpeg",
            [".png"] = "image/png"
        };

    public static string ContentTypeFor(string fileName)
    {
        var extension = Path.GetExtension(fileName);

        return ContentTypes.TryGetValue(extension, out var type)
            ? type
            : "application/octet-stream";
    }

    public static HashSet<string> AllowedFor(
        ScholarshipRequirement requirement)
    {
        var everything = new HashSet<string>(
            StringComparer.OrdinalIgnoreCase)
        {
            ".pdf", ".jpg", ".jpeg", ".png"
        };

        if (string.IsNullOrWhiteSpace(requirement.AllowedFileTypes))
        {
            return everything;
        }

        var chosen = new HashSet<string>(
            StringComparer.OrdinalIgnoreCase);

        var separators = new[] { ',', ';', ' ' };

        foreach (var raw in requirement.AllowedFileTypes.Split(
            separators,
            StringSplitOptions.RemoveEmptyEntries))
        {
            var type = raw.Trim().TrimStart('.').ToLowerInvariant();

            if (type == "jpg" || type == "jpeg")
            {
                chosen.Add(".jpg");
                chosen.Add(".jpeg");
            }
            else if (type == "pdf" || type == "png")
            {
                chosen.Add("." + type);
            }
        }

        return chosen.Count == 0 ? everything : chosen;
    }

    public static long MaxFor(ScholarshipRequirement requirement)
    {
        if (requirement.MaxFileSizeBytes.HasValue
            && requirement.MaxFileSizeBytes.Value > 0)
        {
            return Math.Min(
                (long)requirement.MaxFileSizeBytes.Value,
                MaxBytes);
        }

        return MaxBytes;
    }

    public static string DescribeTypes(HashSet<string> allowed)
    {
        var names = new List<string>();

        if (allowed.Contains(".pdf")) names.Add("PDF");
        if (allowed.Contains(".jpg")) names.Add("JPG");
        if (allowed.Contains(".png")) names.Add("PNG");

        return names.Count == 0 ? "PDF, JPG or PNG" : string.Join(", ", names);
    }

    public static string DescribeSize(long bytes)
    {
        var megabytes = bytes / (1024d * 1024d);

        return megabytes >= 1
            ? megabytes.ToString("0.#", CultureInfo.InvariantCulture) + " MB"
            : (bytes / 1024d).ToString("0", CultureInfo.InvariantCulture) + " KB";
    }

    public static async Task<string?> ValidateAsync(
        IFormFile? file,
        ScholarshipRequirement requirement)
    {
        if (file == null || file.Length == 0)
        {
            return "Please select a document.";
        }

        var extension = Path.GetExtension(file.FileName);
        var allowed = AllowedFor(requirement);

        if (string.IsNullOrEmpty(extension)
            || !allowed.Contains(extension))
        {
            return "Only " + DescribeTypes(allowed)
                + " files are accepted.";
        }

        var max = MaxFor(requirement);

        if (file.Length > max)
        {
            return "The document must be " + DescribeSize(max)
                + " or smaller.";
        }

        var header = new byte[8];
        int read;

        await using (var stream = file.OpenReadStream())
        {
            read = await stream.ReadAsync(header, 0, header.Length);
        }

        if (!LooksLike(extension, header, read))
        {
            return "This does not look like a real "
                + extension.TrimStart('.').ToUpperInvariant()
                + " file.";
        }

        return null;
    }

    private static bool LooksLike(string extension, byte[] header, int read)
    {
        switch (extension.ToLowerInvariant())
        {
            case ".pdf":
                return read >= 4
                    && header[0] == 0x25 && header[1] == 0x50
                    && header[2] == 0x44 && header[3] == 0x46;
            case ".jpg":
            case ".jpeg":
                return read >= 3
                    && header[0] == 0xFF && header[1] == 0xD8
                    && header[2] == 0xFF;
            case ".png":
                return read >= 8
                    && header[0] == 0x89 && header[1] == 0x50
                    && header[2] == 0x4E && header[3] == 0x47
                    && header[4] == 0x0D && header[5] == 0x0A
                    && header[6] == 0x1A && header[7] == 0x0A;
            default:
                return false;
        }
    }
}
