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
}
