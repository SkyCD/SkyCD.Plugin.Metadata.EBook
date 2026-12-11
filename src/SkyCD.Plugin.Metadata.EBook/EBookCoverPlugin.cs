using SkyCD.SDK.Capabilities.Properties;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.Capabilities.Configuration;
using SkyCD.SDK.Capabilities.Media;
using SkyCD.Plugin.Imaging.Exceptions;
using SkyCD.Plugin.Metadata.EBook.Exceptions;
using SkyCD.Plugin.Metadata.EBook.Export;
using SkyCD.Plugin.Metadata.EBook.Models;
using SkyCD.Plugin.Metadata.EBook.Parsing;

namespace SkyCD.Plugin.Metadata.EBook;

/// <summary>
/// Publishes the cover embedded in an e-book as a bounded JPEG. The indexing pass stores the cover next to the extracted metadata and the browser can show
/// artwork without a second request.
/// </summary>
/// <remarks>
/// A book without a cover, an unreadable or oversized image and a disabled option all yield no preview. Extraction of metadata is never affected by a cover failure.
/// </remarks>
public sealed class EBookCoverPlugin : IMetadataGatherer, IPluginSettingsConsumer
{
    public string SourceId => OutputSchemaId;
    public string DisplayName => "E Book Cover";
    public MetadataGatheringScope Scopes => MetadataGatheringScope.File;
    public bool IsSupported(MetadataTarget target, MetadataGatheringInput input,
        IDictionary<string, object> properties) => input.FileName is not null;

    Task<MetadataGatheringResult> IMetadataGatherer.GatherAsync(MetadataTarget target,
        IDictionary<string, object> properties, CancellationToken cancellationToken) =>
        Task.FromResult(MetadataGatheringResult.Skip(SourceId));

    private const int ProviderPriority = 10;
    private const string CoverContentType = "image/jpeg";

    private readonly EBookPluginOptions options;
    private EBookSettings settings = EBookSettings.Default;

    public EBookCoverPlugin()
        : this(EBookPluginOptions.Default)
    {
    }

    public EBookCoverPlugin(EBookPluginOptions options)
    {
        this.options = options ?? throw new ArgumentNullException(nameof(options));
    }

    public string OutputSchemaId => EBookSchema.PreviewSchemaId;
    public int OutputSchemaVersion => EBookSchema.PreviewSchemaVersion;
    public IReadOnlyList<string> OutputPropertyKeys => EBookSchema.PreviewPropertyKeys;
    public IReadOnlyDictionary<string, string>? OutputUnits => null;
    public IReadOnlyList<string> SupportedExtensions => settings.CollectionEnabled && settings.ExtractCovers ? settings.Extensions : [];
    public IReadOnlyList<string> SupportedContentTypes => settings.CollectionEnabled && settings.ExtractCovers ? EBookSchema.ContentTypes : [];
    public int GatheringPriority => ProviderPriority;
    public bool IsOptIn => false;

    public void ApplySettings(IReadOnlyDictionary<string, string?> settings) =>
        this.settings = EBookSettings.From(settings);

    public async Task<MetadataGatheringResult> GatherAsync(MetadataTarget target,
        IDictionary<string, object> properties, MetadataGatheringInput input, CancellationToken cancellationToken)
    {
        if (!IsSupported(target, input, properties))
            return MetadataGatheringResult.Skip(SourceId);

        var current = settings;
        if (!current.CollectionEnabled || !current.ExtractCovers)
        {
            input.Progress?.Report(new MediaProgress(1));
            return MetadataGatheringResult.Skip(SourceId);
        }

        EBookDocument document;
        try
        {
            input.Progress?.Report(new MediaProgress(0.3));
            document = await EBookReader
                .ReadAsync(input, options, readCover: true, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (EBookDecodeException)
        {
            input.Progress?.Report(new MediaProgress(1));
            return MetadataGatheringResult.Skip(SourceId);
        }

        input.Progress?.Report(new MediaProgress(0.7));
        var image = document.Cover ?? document.Thumbnail;
        if (image is null)
        {
            input.Progress?.Report(new MediaProgress(1));
            return MetadataGatheringResult.Skip(SourceId);
        }

        byte[] thumbnail;
        try
        {
            thumbnail = EBookCoverRenderer.Render(image, current.CoverSize, options, cancellationToken);
        }
        catch (Exception exception) when (exception is EBookCoverException or ImageRenderingException)
        {
            input.Progress?.Report(new MediaProgress(1));
            return MetadataGatheringResult.Skip(SourceId);
        }

        input.Progress?.Report(new MediaProgress(1));
        var key = document.Cover is null ? KnownPropertyKeys.Thumbnail : KnownPropertyKeys.CoverImage;
        properties[key] = new MediaPreviewArtifact(CoverContentType, thumbnail);
        return MetadataGatheringResult.Success(SourceId);
    }
}
