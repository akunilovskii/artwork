using Microsoft.Web.WebView2.Core;

namespace Artwork.Win.Views;

public partial class MotherlandView
{
    private CancellationTokenSource? _idle;
    private long _playGraceUntil;
    private Task<bool>? _suspending;
    private string _idleState = "active";

    private Task? _restore;
    private string? _releasedState;

    private Task RestoreBrowserAsync(int desiredRows = 0)
    {
        if (_restore is { IsCompleted: false }) return _restore;
        if (_idleState != "released" || !IsLoaded || _stopped) return Task.CompletedTask;
        return _restore = ReconnectAsync(desiredRows);
    }

    private async Task ReconnectAsync(int desiredRows)
    {
        using var work = Operation("Подключаемся к VK…");
        var ready = _connecting = new(TaskCreationOptions.RunContinuationsAsynchronously);
        ConnectionForm.IsEnabled = false;
        try
        {
            await CreateBrowserAsync(Model, desiredRows);
            if (Browser == null || !IsLoaded) return;
            Browser.CoreWebView2.Navigate(Url);
            await ready.Task.WaitAsync(TimeSpan.FromSeconds(50));
        }
        catch (Exception)
        {
            if (!IsLoaded) return;
            EndPlaylistLoad();
            Browser?.Close();
            Browser = null!;
            _idleState = "released";
            Model.VkAvailable = false;
            Model.Status = "Не удалось подключиться к VK. Попробуй ещё раз.";
        }
        finally { ConnectionForm.IsEnabled = true; }
    }

    private void ReleaseBrowser()
    {
        if (_localPlayer == null && _pendingResume == null && _requested is { } track && Timeline.IsEnabled)
            _pendingResume = _seekWhenReady ?? new(null, track.Key, track.Artist, track.Title, Timeline.Value, Timeline.Maximum);
        _seekWhenReady = null;
        _onlineRows = 0;
        _idleState = "released";
        var controller = Browser;
        Browser = null!;
        controller.Close();
    }

    private async Task WakeVkAsync(CoreWebView2 core)
    {
        _idleState = "active";
        _idle?.Cancel();
        if (_suspending is { } pending) await pending;
        if (core.IsSuspended) core.Resume();
        if (core == Browser?.CoreWebView2 && !Browser.IsVisible) Browser.IsVisible = true;
    }

    private async Task<string> RunVkAsync(string script)
    {
        var core = Browser.CoreWebView2;
        await WakeVkAsync(core);
        try { return await core.ExecuteScriptAsync(script); }
        finally { ScheduleIdle(core); }
    }

    // A single grace period after activity avoids suspending between consecutive tracks.
    private async void ScheduleIdle(CoreWebView2 core)
    {
        if (core != Browser?.CoreWebView2 || !IsLoaded) return;
        _idle?.Cancel();
        using var idle = _idle = new CancellationTokenSource();
        try
        {
            await Task.Delay(TimeSpan.FromMilliseconds(Math.Max(5000, _playGraceUntil - Environment.TickCount64)), idle.Token);
            if (core != Browser?.CoreWebView2 || !IsLoaded || Model.OpenConnection ||
                _playlistLoad != null || _pendingPage != null || core.IsSuspended || core.IsDocumentPlayingAudio) return;
            // Muted playback and buffering can both look silent to WebView2.
            if (await core.ExecuteScriptAsync("window.artworkIdle?.()") != "true" || idle.IsCancellationRequested ||
                core != Browser?.CoreWebView2 || Model.OpenConnection || core.IsDocumentPlayingAudio) return;
            var state = _requested == null ? null : await core.ExecuteScriptAsync(StateScript);
            if (idle.IsCancellationRequested || core != Browser?.CoreWebView2) return;
            Browser.IsVisible = false;
            _suspending = core.TrySuspendAsync();
            try { _idleState = await _suspending ? "suspended" : "busy"; }
            finally { _suspending = null; }
            if (!core.IsSuspended || idle.IsCancellationRequested) return;
            await Task.Delay(TimeSpan.FromSeconds(15), idle.Token);
            if (core != Browser?.CoreWebView2 || !IsLoaded || Model.OpenConnection || !core.IsSuspended ||
                _pendingPage != null || _playlistLoad != null || !SaveButton.IsEnabled || core.IsDocumentPlayingAudio) return;
            _releasedState = state;
            ReleaseBrowser();
        }
        catch (Exception ex) when (ex is OperationCanceledException or InvalidOperationException or
            System.Runtime.InteropServices.COMException or NotImplementedException) { if (ex is not OperationCanceledException) _idleState = ex.GetType().Name; }
        finally
        {
            if (_idle == idle) _idle = null;
            if (core == Browser?.CoreWebView2 && !core.IsSuspended && !Browser.IsVisible) Browser.IsVisible = true;
        }
    }
}
