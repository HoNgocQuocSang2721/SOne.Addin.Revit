using System.Reflection;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace SOne.Addin.Revit;

/// <summary>Renders a SOne ribbon by binding to the Revit API loaded by Revit.</summary>
public sealed class RevitRibbonBuilder(object application)
{
    public RibbonLayout Build(params Assembly[] commandAssemblies)
    {
        var layout = RibbonLayoutPlanner.Build(CommandDiscovery.Discover(AddinHost.Revit, commandAssemblies));
        Render(layout);
        return layout;
    }

    private void Render(RibbonLayout layout)
    {
        dynamic app = application;
        var api = application.GetType().Assembly;
        foreach (var tab in layout.Tabs)
        {
            try { app.CreateRibbonTab(tab.Id); } catch { /* Tab already exists. */ }
            foreach (var panelModel in tab.Panels)
            {
                dynamic? panel = ((IEnumerable<object>)app.GetRibbonPanels(tab.Id))
                    .FirstOrDefault(x => (string)((dynamic)x).Name == panelModel.Title);
                panel ??= app.CreateRibbonPanel(tab.Id, panelModel.Title);
                foreach (var container in panelModel.Containers) AddContainer(panel, container, api);
            }
        }
    }

    private static void AddContainer(dynamic panel, RibbonContainerLayout container, Assembly api)
    {
        if (container.Kind == RibbonItemKind.Button)
        {
            panel.AddItem(CreateButtonData(container.Items[0], api));
            return;
        }

        if (container.Kind == RibbonItemKind.Stack)
        {
            var items = container.Items.Select(x => CreateButtonData(x, api)).ToArray();
            if (items.Length == 2) panel.AddStackedItems(items[0], items[1]);
            else panel.AddStackedItems(items[0], items[1], items[2]);
            return;
        }

        dynamic splitData = Activator.CreateInstance(api.GetType("Autodesk.Revit.UI.SplitButtonData", true)!, container.Id, container.Text)!;
        dynamic split = panel.AddItem(splitData);
        foreach (var item in container.Items) split.AddPushButton(CreateButtonData(item, api));
    }

    private static dynamic CreateButtonData(CommandDescriptor command, Assembly api)
    {
        if (command.Method is not null)
            throw new InvalidOperationException($"Revit command '{command.Metadata.Name}' must put AddinCommandAttribute on its IExternalCommand class.");

        var x = command.Metadata;
        dynamic data = Activator.CreateInstance(
            api.GetType("Autodesk.Revit.UI.PushButtonData", true)!,
            x.Name, x.Text, command.AssemblyPath, command.CommandClassName)!;
        data.ToolTip = x.Description;
        var image = LoadImage(x.ImagePath, command.AssemblyPath);
        if (image is not null) { data.Image = image; data.LargeImage = image; }
        return data;
    }

    private static ImageSource? LoadImage(string imagePath, string assemblyPath)
    {
        if (string.IsNullOrWhiteSpace(imagePath)) return null;
        var path = Path.IsPathRooted(imagePath) ? imagePath : Path.Combine(Path.GetDirectoryName(assemblyPath)!, imagePath.TrimStart('/', '\\'));
        if (!File.Exists(path)) return null;
        var image = new BitmapImage();
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.UriSource = new System.Uri(path, System.UriKind.Absolute);
        image.EndInit();
        image.Freeze();
        return image;
    }
}
