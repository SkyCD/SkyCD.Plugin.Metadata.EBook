using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using SkyCD.Plugin.Metadata.EBook.Configuration;
using SkyCD.Plugin.Metadata.EBook.Models;
using SkyCD.TestSupport;
using Xunit;

namespace SkyCD.Plugin.Metadata.EBook.Ui.Tests;

public sealed class ConfigurationViewTests
{
    [AvaloniaFact]
    public async Task AcceptReturnsTheEditedSetting()
    {
        var database = new InMemoryPluginSettingsStorage();
        var storage = database.GetSettingsCollection<EBookSettingsRecord, string>();
        var capability = new EBookConfigurationPlugin(database);
        using var page = await Assert.Single(capability.ConfigurationPages).Value.CreatePageAsync(TestContext.Current.CancellationToken);

        var view = Assert.IsAssignableFrom<UserControl>(page.Content);
        view.FindControl<TextBox>("ExtensionsTextBox")!.Text = ".epub";
        Assert.True(page.IsChanged);
        Assert.True(await page.ValidateAsync(TestContext.Current.CancellationToken));
        await page.CommitAsync(TestContext.Current.CancellationToken);
        Assert.False(page.IsChanged);

        Assert.Equal(".epub", storage.Get().Extensions);
    }
}
