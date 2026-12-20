using SkyCD.SDK.Properties;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.Collections;
using SkyCD.SDK.Services;
using SkyCD.SDK.Capabilities.Media;
using SkyCD.Plugin.Metadata.EBook.Exceptions;
using SkyCD.Plugin.Metadata.EBook.Models;
using SkyCD.Plugin.Metadata.EBook.Parsing;

namespace SkyCD.Plugin.Metadata.EBook;

/// <summary>
/// Publishes the bibliographic metadata of epub, ibook, mobi, azw, azw3, prc and fb2 books: title, authors,
/// publisher, language, subject, description, identifier, publication date and, when the user asked for it,
/// the author names as tag candidates and a preferred display name.
/// </summary>
/// <remarks>
/// Only values the book actually carries are published, so an absent field stays distinguishable from an
/// empty one. Disabling collection, an unreadable or unsupported book, a missing metadata document and an
/// oversized source all yield the same "no values" result instead of a failure, so a scan never stops on one
/// book. The catalogued file name is never rewritten here; the preferred name travels as metadata and the
/// host decides how to present it.
/// </remarks>
public sealed class EBookMetadataPlugin : IMetadataGatherer, IDisposable
{
    public string SourceId => EBookSchema.MetadataSchemaId;
    public string DisplayName => "E Book Metadata";
    public bool IsSupported(MetadataGatheringInput input) =>
        input.MatchesFile(SupportedExtensions, SupportedContentTypes);

    Task<MetadataGatheringResult> IMetadataGatherer.GatherAsync(MetadataTarget target,
        IDictionary<string, object> properties, CancellationToken cancellationToken) =>
        Task.FromResult(MetadataGatheringResult.Skip(SourceId));

    private const int ProviderPriority = 10;

    private readonly EBookPluginOptions options;
    private volatile EBookSettings settings = EBookSettings.Default;
    private readonly IPluginSettingsCollection<EBookSettingsRecord, string>? storedSettings;

    public EBookMetadataPlugin(IPluginDatabaseService? database = null)
        : this(EBookPluginOptions.Default)
    {
        if (database is not null)
        {
            storedSettings = database.GetSettingsCollection<EBookSettingsRecord, string>();
            OnSettingsChanged(this, storedSettings.Get());
            storedSettings.Changed += OnSettingsChanged;
        }
    }

    public EBookMetadataPlugin(EBookPluginOptions options)
    {
        this.options = options ?? throw new ArgumentNullException(nameof(options));
    }

    public IReadOnlyList<string> SupportedExtensions => settings.CollectionEnabled ? settings.Extensions : [];
    public IReadOnlyList<string> SupportedContentTypes => settings.CollectionEnabled ? EBookSchema.ContentTypes : [];
    public int GatheringPriority => ProviderPriority;
    public bool IsOptIn => false;

    public void ApplySettings(IReadOnlyDictionary<string, string?> settings) =>
        this.settings = EBookSettings.From(settings);

    private void OnSettingsChanged(object? sender, EBookSettingsRecord value) => ApplySettings(value.ToDictionary());

    public void Dispose()
    {
        if (storedSettings is not null) storedSettings.Changed -= OnSettingsChanged;
    }

    public async Task<MetadataGatheringResult> GatherAsync(MetadataTarget target,
        IDictionary<string, object> properties, MetadataGatheringInput input, CancellationToken cancellationToken)
    {
        if (!IsSupported(input))
            return MetadataGatheringResult.Skip(SourceId);

        var current = settings;
        if (!current.CollectionEnabled)
        {
            input.Progress?.Report(new MediaProgress(1));
            return MetadataGatheringResult.Skip(SourceId);
        }

        EBookDocument document;
        try
        {
            input.Progress?.Report(new MediaProgress(0.2));
            document = await EBookReader
                .ReadAsync(input, options, readCover: false, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (EBookDecodeException)
        {
            input.Progress?.Report(new MediaProgress(1));
            return MetadataGatheringResult.Skip(SourceId);
        }

        WriteProperties(properties, document, current);
        input.Progress?.Report(new MediaProgress(1));
        return MetadataGatheringResult.Success(SourceId);
    }

    /// <summary>
    /// Projects the book onto the published schema. Author tags and the preferred name appear
    /// only while their user option is enabled, because the host applies exactly what was published.
    /// </summary>
    private static void WriteProperties(IDictionary<string, object> properties, EBookDocument document, EBookSettings settings)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(settings);

        properties[EBookSchema.Container] = document.Container;
        properties[EBookSchema.Format] = document.Format;

        AddText(properties, EBookSchema.Title, document.Title);
        var authors = EBookText.JoinValues(document.Authors);
        if (settings.TagAuthors)
        {
            AddText(properties, EBookSchema.Authors, authors);
            AddText(properties, KnownPropertyKeys.Tags, authors);
        }

        AddText(properties, EBookSchema.Publisher, document.Publisher);
        AddText(properties, EBookSchema.Language, document.Language);
        AddText(properties, EBookSchema.Subject, document.Subject);
        AddText(properties, EBookSchema.Description, document.Description);
        AddText(properties, EBookSchema.Identifier, document.Identifier);

        if (document.PublishedAt is { } publishedAt)
        {
            properties[EBookSchema.PublishedAt] = publishedAt;
        }

        if (document.PublishedYear is { } year && year > 0)
        {
            properties[EBookSchema.PublishedYear] = year;
        }

        if (document.IsProtected)
        {
            properties[EBookSchema.Protected] = true;
        }

        var preferred = settings.NameSource switch
        {
            EBookNameSource.Author => authors,
            EBookNameSource.Title => document.Title,
            _ => null
        };
        AddText(properties, KnownPropertyKeys.PreferredName, preferred);

    }

    private static void AddText(IDictionary<string, object> properties, string key, string? text)
    {
        if (!string.IsNullOrWhiteSpace(text))
        {
            properties[key] = text;
        }
    }
}
