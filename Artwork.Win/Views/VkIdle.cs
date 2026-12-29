using Microsoft.Web.WebView2.Core;

namespace Artwork.Win.Views;

public partial class MotherlandView
{
    private CancellationTokenSource? _idle;
    private long _playGraceUntil;
    private Task<bool>? _suspending;
    private string _idleState = "active";

    private async Task WakeVkAsync(CoreWebView2 core)
    {
        _idle?.Cancel();
        if (_suspending is { } pending) await pending;
        if (core != Browser?.CoreWebView2) throw new InvalidOperationException();
        _idleState = "active";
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
                _searchReady != null || core.IsSuspended || core.IsDocumentPlayingAudio) return;
            // Muted playback and buffering can both look silent to WebView2.
            if (_requested != null && await core.ExecuteScriptAsync("window.artworkIdle?.()") != "true") return;
            if (idle.IsCancellationRequested || core != Browser?.CoreWebView2 ||
                Model.OpenConnection || core.IsDocumentPlayingAudio) return;
            Browser.IsVisible = false;
            _suspending = core.TrySuspendAsync();
            try { _idleState = await _suspending ? "suspended" : "busy"; }
            finally { _suspending = null; }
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
