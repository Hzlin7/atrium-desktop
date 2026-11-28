using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;

namespace Atrium.Settings;

// The "App icons" page: the installed icon packs (docs/ICON-PACKS.md), importing one from a
// .zip/.atriumicon file or a folder, removing it, and choosing whether Windows' own icons are used.
// The page is built here, like the pages of the bar's newer entries; it has no live preview of its
// own (the desktop changes as soon as a pack is picked).
public sealed partial class MainWindow
{
    private const int IconPackPage = 18;
    private const string IconPackNote =
        "A pack of pictures replaces the icons of apps on the taskbar, in the start menu and in Launchpad, " +
        "and the taskbar's own entries: start, Launchpad, tray, notifications and file stacks.";

    private StackPanel? _iconPacksMain;
    private StackPanel? _iconPackRows;
    private StackPanel? _iconPackPreview;
    private TextBlock? _iconPackSummary;
    private Button? _iconPackRemoveButton;
    private Button? _iconPackResetButton;

    // ---- The page ----

    private StackPanel IconPacksPageContent()
    {
        var resources = Application.Current.Resources;
        var header = new StackPanel
        {
            Spacing = 6,
            Margin = new Thickness(4, 0, 4, 14),
            Children =
            {
                new TextBlock { Text = Loc.T("Icon pack"), Style = (Style)resources["TitleStyle"] },
                new TextBlock
                {
                    Text = Loc.T(IconPackNote),
                    Style = (Style)resources["RowNoteStyle"],
                    TextWrapping = TextWrapping.Wrap,
                    MaxWidth = 760,
                },
            },
        };

        _iconPackRows = new StackPanel { Padding = new Thickness(0, 4, 0, 4) };
        var group = new Border { Style = (Style)resources["GroupStyle"], Child = _iconPackRows };

        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            Margin = new Thickness(0, 12, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        var importFile = new Button { Content = Loc.T("Import file…"), Style = (Style)resources["PrimaryButtonStyle"] };
        importFile.Click += async (_, _) => await ImportIconPackAsync(file: true);
        var importFolder = new Button { Content = Loc.T("Import folder…") };
        importFolder.Click += async (_, _) => await ImportIconPackAsync(file: false);
        _iconPackRemoveButton = new Button { Content = Loc.T("Remove") };
        _iconPackRemoveButton.Click += async (_, _) => await RemoveIconPackAsync();
        _iconPackResetButton = new Button { Content = Loc.T("Use Windows icons") };
        _iconPackResetButton.Click += (_, _) => SelectIconPack("");
        buttons.Children.Add(importFile);
        buttons.Children.Add(importFolder);
        buttons.Children.Add(_iconPackRemoveButton);
        buttons.Children.Add(_iconPackResetButton);

        _iconPackPreview = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, Margin = new Thickness(4, 16, 4, 0) };
        _iconPackSummary = new TextBlock
        {
            Style = (Style)resources["FootnoteStyle"],
            Margin = new Thickness(4, 10, 4, 0),
            TextWrapping = TextWrapping.Wrap,
        };

        _iconPacksMain = new StackPanel
        {
            Visibility = Visibility.Collapsed,
            Children = { header, group, buttons, _iconPackPreview, _iconPackSummary },
        };
        CenterStack.Children.Add(_iconPacksMain);
        // Under the taskbar's own pages: the packs change what the taskbar, the start menu and Launchpad draw.
        AddNavItem(IconPackPage, "\uE8B9", "App icons", "2");
        return _iconPacksMain;
    }

    // ---- The list and the chosen pack ----

    private void RefreshIconPacks()
    {
        if (_iconPackRows is null || _iconPackSummary is null || _iconPackPreview is null) return;
        var packs = IconPackCatalog.List();
        _iconPackRows.Children.Clear();
        _iconPackRows.Children.Add(IconPackRow("", Loc.T("Windows icons"), Loc.T("The icons Windows gives every app."), CurrentSettings.IconPack.Length == 0));
        foreach (var pack in packs)
        {
            int pictures = pack.IconCount + pack.SlotCount;
            string meta = pictures == 1 ? Loc.T("1 picture") : Loc.F("{0} pictures", pictures);
            if (pack.Version.Length > 0) meta += " · " + Loc.F("Version {0}", pack.Version);
            if (pack.Author.Length > 0) meta += " · " + pack.Author;
            _iconPackRows.Children.Add(IconPackRow(pack.Id, pack.Name, meta, CurrentSettings.IconPack == pack.Id));
        }
        if (packs.Count == 0)
        {
            _iconPackRows.Children.Add(new TextBlock
            {
                Text = Loc.T("No icon packs installed yet. Import a .zip icon pack, or a folder of pictures named after your apps."),
                Style = (Style)Application.Current.Resources["RowNoteStyle"],
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(14, 8, 14, 12),
            });
        }
        bool installed = packs.Any(p => p.Id == CurrentSettings.IconPack);
        if (_iconPackRemoveButton is { } remove) remove.IsEnabled = installed;
        if (_iconPackResetButton is { } reset) reset.IsEnabled = CurrentSettings.IconPack.Length > 0;
        RefreshIconPackPreview(packs);
    }

    private Button IconPackRow(string id, string title, string meta, bool active)
    {
        var resources = Application.Current.Resources;
        var text = new StackPanel
        {
            Spacing = 2,
            Children =
            {
                new TextBlock { Text = title, Style = (Style)resources["RowTitleStyle"], TextTrimming = TextTrimming.CharacterEllipsis },
                new TextBlock { Text = meta, Style = (Style)resources["RowNoteStyle"], TextWrapping = TextWrapping.Wrap },
            },
        };
        var grid = new Grid { Padding = new Thickness(14, 10, 14, 10), ColumnSpacing = 10 };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.Children.Add(text);
        var check = new FontIcon { Glyph = active ? "\uE73E" : "", FontSize = 14, VerticalAlignment = VerticalAlignment.Center };
        Grid.SetColumn(check, 1);
        grid.Children.Add(check);

        var row = new Button
        {
            Content = grid,
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent),
            BorderThickness = new Thickness(0),
            Padding = new Thickness(0),
        };
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(row, title);
        row.Click += (_, _) => SelectIconPack(id);
        return row;
    }

    private void RefreshIconPackPreview(IReadOnlyList<IconPackInfo> packs)
    {
        if (_iconPackPreview is null || _iconPackSummary is null) return;
        _iconPackPreview.Children.Clear();
        if (CurrentSettings.IconPack.Length == 0)
        {
            _iconPackSummary.Text = Loc.T("Windows' own icons are in use.");
            return;
        }
        var active = packs.FirstOrDefault(p => p.Id == CurrentSettings.IconPack);
        if (active is null)
        {
            _iconPackSummary.Text = Loc.T("The selected icon pack is missing.");
            return;
        }
        string meta = active.IconCount == 1 ? Loc.T("1 app icon") : Loc.F("{0} app icons", active.IconCount);
        if (active.SlotCount > 0) meta += " · " + Loc.F("{0} taskbar entries", active.SlotCount);
        _iconPackSummary.Text = active.Name + " · " + meta;
        foreach (string file in active.PreviewFiles)
        {
            try
            {
                var picture = new BitmapImage { DecodePixelWidth = 88, UriSource = new Uri(file) };
                _iconPackPreview.Children.Add(new Image { Width = 44, Height = 44, Source = picture });
            }
            catch (Exception ex) when (ex is UriFormatException or ArgumentException)
            {
                // an unreadable picture simply does not show; the pack still lists
            }
        }
    }

    private void SelectIconPack(string id)
    {
        if (_loading || CurrentSettings.IconPack == id) return;
        CurrentSettings.IconPack = id;
        Changed();
        RefreshIconPacks();
    }

    // ---- Importing and removing ----

    private async Task ImportIconPackAsync(bool file)
    {
        IntPtr window = WinRT.Interop.WindowNative.GetWindowHandle(this);
        IconPackImport result;
        if (file)
        {
            string? path = NativeFileDialog.PickFile(window, NativeFileDialogPreset.IconPack);
            if (path is null) return;
            result = await Task.Run(() => IconPackInstaller.ImportZip(path));
        }
        else
        {
            string? folder = NativeFileDialog.PickFolder(window);
            if (folder is null) return;
            result = await Task.Run(() => IconPackInstaller.ImportFolder(folder));
        }
        if (!result.Ok)
        {
            ShowMessage(InfoBarSeverity.Error, Loc.T("Could not import the icon pack"), Loc.T(result.Error ?? "The icon pack could not be read."));
            return;
        }
        CurrentSettings.IconPack = result.PackId!;
        Changed();
        RefreshIconPacks();
        ShowMessage(InfoBarSeverity.Success, Loc.T("Icon pack imported"), Loc.T("The pack is now in use."));
    }

    private async Task RemoveIconPackAsync()
    {
        string id = CurrentSettings.IconPack;
        if (id.Length == 0) return;
        var dialog = new ContentDialog
        {
            Title = Loc.T("Remove this icon pack?"),
            Content = Loc.T("The pack and its pictures will be deleted from this computer."),
            PrimaryButtonText = Loc.T("Remove"),
            CloseButtonText = Loc.T("Cancel"),
            DefaultButton = ContentDialogButton.Close,
        };
        if (await AskAsync(dialog) != ContentDialogResult.Primary) return;
        if (!await Task.Run(() => IconPackInstaller.Remove(id)))
        {
            ShowMessage(InfoBarSeverity.Error, Loc.T("Could not remove the icon pack"), "");
            return;
        }
        CurrentSettings.IconPack = "";
        Changed();
        RefreshIconPacks();
        ShowMessage(InfoBarSeverity.Success, Loc.T("Icon pack removed"), "");
    }
}
