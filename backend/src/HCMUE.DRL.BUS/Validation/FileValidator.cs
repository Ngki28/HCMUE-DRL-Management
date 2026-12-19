namespace HCMUE.DRL.BUS.Validation;

public static class FileValidator
{
    public const int MaxSizeKB = 5120; // 5 MB (RBTV8)
    public const long MaxSizeBytes = MaxSizeKB * 1024L;

    public static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        "JPG", "JPEG", "PNG", "PDF"
    };

    public static (string NormalizedExt, int SizeKB) ValidateEvidenceOrSupplement(string fileName, byte[] data, bool pdfOnly = false)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            throw new BusinessException("Tên tệp không hợp lệ.");

        if (data is null || data.Length == 0)
            throw new BusinessException("Tệp tải lên đang rỗng.");

        if (data.Length > MaxSizeBytes)
            throw new BusinessException($"Dung lượng tệp vượt quá giới hạn cho phép (tối đa 5 MB / {MaxSizeKB} KB - RBTV8).");

        var ext = Path.GetExtension(fileName).TrimStart('.').ToUpperInvariant();
        if (pdfOnly)
        {
            if (ext != "PDF")
                throw new BusinessException("Biên bản họp lớp chỉ chấp nhận định dạng PDF (RBTV6).");
        }
        else if (!AllowedExtensions.Contains(ext))
        {
            throw new BusinessException("Định dạng tệp không hợp lệ. Chỉ chấp nhận JPG, JPEG, PNG, PDF (RBTV8).");
        }

        if (!MatchesMagicBytes(ext, data))
            throw new BusinessException($"Nội dung tệp không khớp với định dạng .{ext}. Vui lòng chọn tệp hợp lệ.");

        var sizeKB = Math.Max(1, (int)Math.Ceiling(data.Length / 1024.0));
        return (ext, sizeKB);
    }

    public static string GetContentType(string ext) => ext.ToUpperInvariant() switch
    {
        "PDF" => "application/pdf",
        "PNG" => "image/png",
        "JPG" or "JPEG" => "image/jpeg",
        _ => "application/octet-stream"
    };

    private static bool MatchesMagicBytes(string ext, byte[] data)
    {
        return ext switch
        {
            "PDF" => data.Length >= 4 && data[0] == 0x25 && data[1] == 0x50 && data[2] == 0x44 && data[3] == 0x46, // %PDF
            "PNG" => data.Length >= 8 && data[0] == 0x89 && data[1] == 0x50 && data[2] == 0x4E && data[3] == 0x47,
            "JPG" or "JPEG" => data.Length >= 3 && data[0] == 0xFF && data[1] == 0xD8 && data[2] == 0xFF,
            _ => false
        };
    }

    public static string SanitizeFileName(string fileName)
    {
        var baseName = Path.GetFileName(fileName);
        foreach (var ch in Path.GetInvalidFileNameChars())
            baseName = baseName.Replace(ch, '_');
        return string.IsNullOrWhiteSpace(baseName) ? "tep_dinh_kem" : baseName;
    }
}
