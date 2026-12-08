using System;
using System.IO;
using System.Threading;
using System.Xml;
using SkiaSharp;
using SkyCD.Plugin.Metadata.EBook.Exceptions;
using SkyCD.Plugin.Metadata.EBook.Models;
using SkyCD.Plugin.Metadata.EBook.Parsing;
using SkyCD.Plugin.Preview.Export;
using Svg;
using Svg.Model.Services;
using Svg.Skia;

namespace SkyCD.Plugin.Metadata.EBook.Export;

internal static class SvgCoverRenderer
{
    public static byte[] Render(byte[] source, int coverSize, EBookPluginOptions options,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var xml = EBookXml.TryLoad(source, options.MaxCoverBytes);
        if (xml?.Root?.Name != "{http://www.w3.org/2000/svg}svg")
        {
            throw new EBookCoverException("the SVG cover is not a readable SVG document");
        }

        using var stream = new MemoryStream(source, writable: false);
        using var svg = new SKSvg();
        svg.Settings.EnableJavaScript = false;
        SKPicture? picture;
        try
        {
            var document = SvgDocumentCompatibilityLoader.Open<SvgDocument>(stream, new SvgOptions(),
                baseUri: null,
                loadOptions: new SvgDocumentLoadOptions
                {
                    ProcessingMode = SvgProcessingMode.SecureStatic,
                    ExternalResources = SvgExternalResourcePolicy.Disabled
                },
                captureCompatibilityStyleState: true,
                loadLinkedStylesheets: false);
            var dimensions = SvgService.GetDimensions(document);
            ValidateDimensions(dimensions.Width, dimensions.Height, options.MaxCoverPixels);
            picture = svg.FromSvgDocument(document);
        }
        catch (Exception exception) when (exception is XmlException or ArgumentException or FormatException
                                              or InvalidOperationException or NotSupportedException)
        {
            throw new EBookCoverException("the SVG cover could not be decoded", exception);
        }

        cancellationToken.ThrowIfCancellationRequested();
        var bounds = picture?.CullRect ?? SKRect.Empty;
        var (sourceWidth, sourceHeight) = ValidateDimensions(bounds.Width, bounds.Height, options.MaxCoverPixels);
        var (width, height) = CoverImageRenderer.ScaleTo(sourceWidth, sourceHeight, coverSize);
        using var surface = SKSurface.Create(new SKImageInfo(width, height, SKColorType.Bgra8888, SKAlphaType.Premul))
                            ?? throw new EBookCoverException($"a {width}x{height} surface could not be allocated");
        surface.Canvas.Clear(SKColors.White);
        surface.Canvas.Scale(width / bounds.Width, height / bounds.Height);
        surface.Canvas.Translate(-bounds.Left, -bounds.Top);
        surface.Canvas.DrawPicture(picture);
        cancellationToken.ThrowIfCancellationRequested();

        using var snapshot = surface.Snapshot();
        using var encoded = snapshot.Encode(SKEncodedImageFormat.Jpeg, options.JpegQuality);
        return encoded?.ToArray()
               ?? throw new EBookCoverException("the SVG cover could not be encoded");
    }

    private static (int Width, int Height) ValidateDimensions(float width, float height, int maximumPixels)
    {
        var pixelWidth = Math.Ceiling(width);
        var pixelHeight = Math.Ceiling(height);
        if (!double.IsFinite(pixelWidth) || !double.IsFinite(pixelHeight) || pixelWidth <= 0 ||
            pixelHeight <= 0 || pixelWidth * pixelHeight > maximumPixels)
        {
            throw new EBookCoverException("the SVG cover reports invalid or oversized dimensions");
        }

        return ((int)pixelWidth, (int)pixelHeight);
    }
}