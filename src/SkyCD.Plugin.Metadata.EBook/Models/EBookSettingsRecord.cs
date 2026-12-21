using System.Collections.Generic;
using System.Globalization;
using SkyCD.SDK.Database.Collections;

namespace SkyCD.Plugin.Metadata.EBook.Models;

public sealed record EBookSettingsRecord : IModel<string>
{
    public string Id => "settings";
    public bool CollectionEnabled { get; init; } = EBookSettings.Default.CollectionEnabled;
    public string NameSource { get; init; } = EBookSettings.Default.ToDictionary()[EBookSettings.NameSourceKey]!;
    public bool TagAuthors { get; init; } = EBookSettings.Default.TagAuthors;
    public bool ExtractCovers { get; init; } = EBookSettings.Default.ExtractCovers;
    public int CoverSize { get; init; } = EBookSettings.Default.CoverSize;
    public string Extensions { get; init; } = EBookSettings.Default.ToDictionary()[EBookSettings.ExtensionsKey]!;

    public IReadOnlyDictionary<string, string?> ToDictionary() => new Dictionary<string, string?>
    {
        [EBookSettings.CollectionEnabledKey] = CollectionEnabled.ToString(),
        [EBookSettings.NameSourceKey] = NameSource,
        [EBookSettings.TagAuthorsKey] = TagAuthors.ToString(),
        [EBookSettings.ExtractCoversKey] = ExtractCovers.ToString(),
        [EBookSettings.CoverSizeKey] = CoverSize.ToString(CultureInfo.InvariantCulture),
        [EBookSettings.ExtensionsKey] = Extensions,
    };

    public static EBookSettingsRecord From(IReadOnlyDictionary<string, string?> values)
    {
        var normalized = EBookSettings.From(values);
        values = normalized.ToDictionary();
        return new EBookSettingsRecord
        {
            CollectionEnabled = normalized.CollectionEnabled,
            NameSource = values[EBookSettings.NameSourceKey]!,
            TagAuthors = normalized.TagAuthors,
            ExtractCovers = normalized.ExtractCovers,
            CoverSize = normalized.CoverSize,
            Extensions = values[EBookSettings.ExtensionsKey]!,
        };
    }
}
