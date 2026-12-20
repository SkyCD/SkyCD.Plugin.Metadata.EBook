using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.Metadata.EBook.Models;
using SkyCD.SDK.Capabilities.Configuration;
using SkyCD.SDK.Collections;
using SkyCD.SDK.Services;

namespace SkyCD.Plugin.Metadata.EBook.Configuration;

internal sealed class EBookOptionsPage(IPluginSettingsCollection<EBookSettingsRecord, string> storage,
    IUserInterfaceService? userInterface) : IPluginConfigurationPage
{
    public string Title => "eBook";
    public string Group => "Metadata";

    public Task OpenAsync(CancellationToken cancellationToken = default) =>
        userInterface?.AvailableConfigurationPages.TryGetValue("plugin:SkyCD.Plugin.EBook/ebook.settings", out var page) == true
            ? page.OpenAsync(cancellationToken) : Task.CompletedTask;

    public Task<IPluginConfigurationPageInstance> CreatePageAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult<IPluginConfigurationPageInstance>(new Instance(storage));
    }

    private sealed class Instance : IPluginConfigurationPageInstance
    {
        private readonly IPluginSettingsCollection<EBookSettingsRecord, string> storage;
        private readonly EBookConfigurationEditor editor;
        private EBookSettingsRecord saved;
        private EBookConfigurationPage? view;

        internal Instance(IPluginSettingsCollection<EBookSettingsRecord, string> storage)
        {
            this.storage = storage;
            editor = new EBookConfigurationEditor(storage.Get().ToDictionary());
            saved = EBookSettingsRecord.From(editor.BuildSettings());
        }

        public object Content => view ??= new EBookConfigurationPage(editor);
        public bool IsChanged => saved != ReadSettings();
        public Task<bool> ValidateAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(true);
        }

        public Task CommitAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var current = ReadSettings();
            if (saved != current)
            {
                storage.Save(current);
                saved = current;
            }
            return Task.CompletedTask;
        }

        private EBookSettingsRecord ReadSettings()
        {
            view?.UpdateDraft();
            return EBookSettingsRecord.From(editor.BuildSettings());
        }
    }
}
