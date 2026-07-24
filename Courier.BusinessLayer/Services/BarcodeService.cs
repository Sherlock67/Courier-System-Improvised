using System.Collections.Generic;
using System.Text;
using ZXing;

namespace Courier.BusinessLayer.Services
{
    /// <summary>
    /// Generates scannable graphics for a parcel's tracking number. Both a 1-D Code 128
    /// barcode and a 2-D QR code are produced as inline SVG (crisp at any size, no
    /// System.Drawing / platform image dependency).
    /// </summary>
    public interface IBarcodeService
    {
        /// <summary>Code 128 barcode as an SVG document string.</summary>
        string Code128Svg(string content, int moduleWidth = 2, int height = 70, int quietZone = 10);

        /// <summary>QR code as an SVG document string.</summary>
        string QrSvg(string content, int moduleSize = 4, int quietZone = 4);
    }

    public class BarcodeService : IBarcodeService
    {
        public string Code128Svg(string content, int moduleWidth = 2, int height = 70, int quietZone = 10)
        {
            content = content ?? string.Empty;
            bool[] modules = new ZXing.OneD.Code128Writer().encode(content);

            int totalModules = modules.Length + quietZone * 2;
            int width = totalModules * moduleWidth;

            var sb = new StringBuilder();
            sb.Append($"<svg xmlns='http://www.w3.org/2000/svg' width='{width}' height='{height}' viewBox='0 0 {width} {height}' role='img' aria-label='Barcode {Escape(content)}'>");
            sb.Append($"<rect width='{width}' height='{height}' fill='#ffffff'/>");

            int pos = quietZone;
            int i = 0;
            while (i < modules.Length)
            {
                if (modules[i])
                {
                    int run = 1;
                    while (i + run < modules.Length && modules[i + run]) run++;
                    sb.Append($"<rect x='{pos * moduleWidth}' y='0' width='{run * moduleWidth}' height='{height}' fill='#111111'/>");
                    pos += run;
                    i += run;
                }
                else
                {
                    pos++;
                    i++;
                }
            }

            sb.Append("</svg>");
            return sb.ToString();
        }

        public string QrSvg(string content, int moduleSize = 4, int quietZone = 4)
        {
            content = string.IsNullOrEmpty(content) ? " " : content;
            var hints = new Dictionary<EncodeHintType, object>
            {
                { EncodeHintType.MARGIN, 0 },
                { EncodeHintType.ERROR_CORRECTION, ZXing.QrCode.Internal.ErrorCorrectionLevel.M },
                { EncodeHintType.CHARACTER_SET, "UTF-8" }
            };

            var matrix = new ZXing.QrCode.QRCodeWriter().encode(content, BarcodeFormat.QR_CODE, 0, 0, hints);
            int n = matrix.Width;
            int dim = (n + quietZone * 2) * moduleSize;

            var sb = new StringBuilder();
            sb.Append($"<svg xmlns='http://www.w3.org/2000/svg' width='{dim}' height='{dim}' viewBox='0 0 {dim} {dim}' role='img' aria-label='QR code {Escape(content)}' shape-rendering='crispEdges'>");
            sb.Append($"<rect width='{dim}' height='{dim}' fill='#ffffff'/>");

            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    if (matrix[x, y])
                    {
                        int px = (x + quietZone) * moduleSize;
                        int py = (y + quietZone) * moduleSize;
                        sb.Append($"<rect x='{px}' y='{py}' width='{moduleSize}' height='{moduleSize}' fill='#111111'/>");
                    }
                }
            }

            sb.Append("</svg>");
            return sb.ToString();
        }

        private static string Escape(string s) => s
            .Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;")
            .Replace("\"", "&quot;").Replace("'", "&#39;");
    }
}
