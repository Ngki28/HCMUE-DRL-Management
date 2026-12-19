using System.Text;

namespace HCMUE.DRL.GUI.Security;

public static class HeaderHelper
{
    public static string BuildInlineContentDisposition(string fileName)
    {
        var safeName = string.IsNullOrWhiteSpace(fileName) ? "tep_dinh_kem" : fileName;
        var asciiBuilder = new StringBuilder(safeName.Length);
        foreach (var ch in safeName)
        {
            if (ch >= 0x20 && ch <= 0x7E && ch != '"' && ch != '\\' && ch != ';')
                asciiBuilder.Append(ch);
            else
                asciiBuilder.Append('_');
        }
        var asciiFallback = asciiBuilder.ToString().Trim();
        if (string.IsNullOrEmpty(asciiFallback))
            asciiFallback = "tep_dinh_kem";

        var encodedUtf8 = Uri.EscapeDataString(safeName);
        return $"inline; filename=\"{asciiFallback}\"; filename*=UTF-8''{encodedUtf8}";
    }

    public static void SetInlineFileDisposition(HttpResponse response, string fileName)
    {
        response.Headers.ContentDisposition = BuildInlineContentDisposition(fileName);
    }
}
