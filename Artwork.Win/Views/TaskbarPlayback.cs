using System.Windows;
using System.Windows.Media;
using System.Windows.Shell;

namespace Artwork.Win.Views;

public partial class MotherlandView
{
    private Window? _taskbarWindow;
    private TaskbarFlyout? _flyout;
    private TaskbarItemInfo? _taskbarControls;
    private static readonly DrawingImage PauseGlyph = Glyph("PauseGlyph");
    private static readonly DrawingImage PlayGlyph = Glyph("PlayGlyph");

    private static DrawingImage Glyph(string key, bool outline = false)
    {
        var geometry = (Geometry)Application.Current.FindResource(key);
        var brush = new SolidColorBrush(Color.FromRgb(69, 128, 244));
        var pen = new Pen(brush, 2) { LineJoin = PenLineJoin.Round, StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        var icon = new DrawingImage(new GeometryDrawing(outline ? null : brush, outline ? pen : null, geometry));
        icon.Freeze();
        return icon;
    }

    private void AttachTaskbar()
    {
        _taskbarWindow = Window.GetWindow(this);
        var info = new TaskbarItemInfo();
        void Add(string title, DrawingImage icon, EventHandler handler)
        {
            var button = new ThumbButtonInfo { Description = title, ImageSource = icon, DismissWhenClicked = false };
            button.Command = new CommunityToolkit.Mvvm.Input.RelayCommand(() => handler(button, EventArgs.Empty));
            info.ThumbButtonInfos.Add(button);
        }
        Add("Одобрить", Glyph("ApproveGlyph", true),
            async (_, _) => { if (CanApprove && Model.Selected is { } row) await ApproveAsync(row.Key); });
        Add("Отклонить", Glyph("RejectGlyph", true),
            (_, _) => { if (CanRate && Model.Selected?.Choice != "skip" && Model.DecideCommand.CanExecute("skip")) Model.DecideCommand.Execute("skip"); });
        Add("Пауза", PauseGlyph, (_, _) => TransportFromTaskbar(false));
        Add("С начала", Glyph("RestartGlyph", true),
            (_, _) => TransportFromTaskbar(true));
        _taskbarControls = info;
        _flyout = new TaskbarFlyout(_taskbarWindow, info);
        if (!_flyout.Supported) _taskbarWindow.TaskbarItemInfo = info;
        Timeline.IsEnabledChanged += RefreshTaskbar;
        SaveButton.IsEnabledChanged += RefreshTaskbar;
        UpdateTaskbar();
    }

    private void DetachTaskbar()
    {
        if (_taskbarWindow == null) return;
        _flyout?.Dispose();
        _taskbarControls = null;
        _taskbarWindow.TaskbarItemInfo = null;
        _taskbarWindow = null;
        Timeline.IsEnabledChanged -= RefreshTaskbar;
        SaveButton.IsEnabledChanged -= RefreshTaskbar;
    }

    private bool CanApprove => _preview == null && Model.LocalSong == null && SaveButton.IsEnabled &&
        Model.Selected is { Available: true, LocalPath: null };

    private bool CanRate => _preview == null && Model.LocalSong == null && SaveButton.IsEnabled &&
        Model.Selected is { Available: true, CanReject: true } row && row.Key == _requested?.Key;

    private void RefreshTaskbar(object sender, DependencyPropertyChangedEventArgs e) => UpdateTaskbar();

    private void UpdateTaskbar()
    {
        if (_taskbarControls is not { } info || DataContext == null) return;
        var buttons = info.ThumbButtonInfos;
        buttons[0].IsEnabled = CanApprove;
        buttons[1].IsEnabled = CanRate && Model.Selected?.Choice != "skip";
        var playing = _preview?.Playing ?? (PlayButton.Tag is "playing");
        buttons[2].Description = playing ? "Пауза" : "Продолжить";
        buttons[2].ImageSource = playing ? PauseGlyph : PlayGlyph;
        buttons[2].IsEnabled = _preview?.Ready ?? (Model.LocalSong != null || Model.Selected?.Available == true);
        buttons[3].IsEnabled = _preview?.Ready ?? Timeline.IsEnabled;
    }

    private async void TransportFromTaskbar(bool restart)
    {
        if (_preview != null) { _preview.Transport(restart); return; }
        if (restart)
        {
            if (!Timeline.IsEnabled) return;
            UpdatePosition(0, Timeline.Maximum);
            await SeekAsync();
            if (PlayButton.Tag is "playing") return;
        }
        if (Model.ToggleCommand.CanExecute(null)) await Model.ToggleCommand.ExecuteAsync(null);
    }
}
