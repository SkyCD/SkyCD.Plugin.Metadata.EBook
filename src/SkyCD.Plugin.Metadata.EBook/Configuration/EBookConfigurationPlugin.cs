using System.Collections.Generic;
using SkyCD.Plugin.Metadata.EBook.Models;
using SkyCD.SDK.UI.Configuration;
using SkyCD.SDK.Database.PluginData;
using SkyCD.SDK.UI;

namespace SkyCD.Plugin.Metadata.EBook.Configuration;

public sealed class EBookConfigurationPlugin : IPluginConfigurationCapability
{
    public EBookConfigurationPlugin(IPluginDatabaseService database, IUserInterfaceService? userInterface = null)
    {
        ConfigurationPages = new Dictionary<string, IPluginConfigurationPage>
        {
            ["ebook.settings"] = new EBookOptionsPage(database.GetSettingsCollection<EBookSettingsRecord, string>(), userInterface)
        };
    }

    public IReadOnlyDictionary<string, IPluginConfigurationPage> ConfigurationPages { get; }
}
