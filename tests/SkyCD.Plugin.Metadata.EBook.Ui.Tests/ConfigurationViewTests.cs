using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using SkyCD.Plugin.Metadata.EBook.Configuration;
using SkyCD.SDK.Capabilities.Configuration;
using Xunit;

namespace SkyCD.Plugin.Metadata.EBook.Ui.Tests;

public sealed class ConfigurationViewTests
{
    [AvaloniaFact]
    public async Task AcceptReturnsTheEditedSetting()
    {
        var capability = new EBookConfigurationPlugin();
        using var page = await capability.CreatePageAsync(new PluginConfigurationRequest
        {
            ConfigurationId = Assert.Single(capability.Configurations).ConfigurationId
        }, TestContext.Current.CancellationToken);

        var view = Assert.IsAssignableFrom<UserControl>(page.Content);
        view.FindControl<TextBox>("ExtensionsTextBox")!.Text = ".epub";
        var result = await page.AcceptAsync(TestContext.Current.CancellationToken);

        Assert.True(result.Success, result.Error);
        Assert.Equal(".epub", result.Settings["extensions"]);
    }
}
