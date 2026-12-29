(() => {
    if (window.top !== window || location.origin !== 'https://vk.ru' || location.pathname !== '/audio') return;
    // VK can use a detached audio element, so listen on the element itself.
    const play = HTMLMediaElement.prototype.play;
    let audio;
    let level = window.artworkInitialVolume ?? 0.65;
    let selection;
    let lastArtwork;
    function reportArtwork() {
        if (!selection) return;
        const { key, title, artist } = selection;
        const metadata = navigator.mediaSession?.metadata;
        const images = metadata?.title === title && metadata.artist === artist
            ? Array.from(metadata.artwork || []) : [];
        const width = image => parseInt(image.sizes, 10) || 0;
        const sources = images.sort((a, b) => width(b) - width(a)).map(image => image.src);
        const covers = [...new Set(sources.filter(value => value?.startsWith('https://')))];
        const signature = JSON.stringify([key, covers]);
        if (signature === lastArtwork) return;
        lastArtwork = signature;
        window.chrome.webview.postMessage({ key, covers });
    }
    window.artworkShowCover = track => {
        selection = track;
        reportArtwork();
    };
    let request;
    window.artworkRequest = (id, revision, seconds) => {
        request = { id, revision, seconds, started: false, progressed: false };
    };
    function matchesDuration() {
        return request && Number.isFinite(audio.duration) && audio.duration > 0 &&
            Math.abs(audio.duration - request.seconds) <= 3;
    }
    function finishTrack(event) {
        // VK can also play a short auxiliary sound through a detached audio element.
        if (event.target !== audio || !matchesDuration()) return;
        event.stopImmediatePropagation();
        if (!request.started || !request.progressed || !audio.ended ||
            !Number.isFinite(audio.currentTime) || Math.abs(audio.duration - audio.currentTime) > 1) return;
        window.chrome.webview.postMessage({ ended: request.id, revision: request.revision });
        request = null;
    }
    const events = ['timeupdate', 'durationchange', 'seeked', 'loadedmetadata', 'emptied', 'pause', 'playing'];
    function reportPosition(event) {
        if (event && event.target !== audio) return;
        if (!request) return;
        if (event?.type === 'emptied') {
            request.started = request.progressed = false;
            return;
        }
        if (!matchesDuration()) return;
        if (!request.started && !audio.paused && !audio.ended &&
            (event?.type === 'playing' || event?.type === 'timeupdate')) {
            request.started = true;
            window.chrome.webview.postMessage({ started: request.id, revision: request.revision });
        }
        if (!request.started) return;
        if (event?.type === 'timeupdate' && !audio.paused && !audio.ended && audio.currentTime > 0)
            request.progressed = true;
        if (event?.type === 'pause' || event?.type === 'playing')
            window.chrome.webview.postMessage({paused: audio.paused});
        reportArtwork();
        const duration = Number.isFinite(audio.duration) ? audio.duration : 0;
        window.chrome.webview.postMessage({ position: audio.currentTime, duration, revision: request?.revision });
    }
    window.artworkToggle = (revision, startOnly) => {
        if (!audio || !matchesDuration() || !request.started) return false;
        request.revision = revision;
        if (audio.paused) audio.play();
        else if (!startOnly) audio.pause();
        return true;
    };
    window.artworkIdle = () => !audio || audio.paused || audio.ended;
    window.artworkPause = () => audio?.pause();
    window.artworkSeek = seconds => {
        if (!audio || !Number.isFinite(seconds) || !Number.isFinite(audio.duration)) return false;
        audio.currentTime = Math.max(0, Math.min(seconds, audio.duration));
        reportPosition();
        return true;
    };
    window.artworkVolume = value => {
        if (value !== undefined) level = Math.min(1, Math.max(0, value));
        if (audio && value !== undefined) audio.volume = level;
        return audio?.volume ?? level;
    };
    HTMLMediaElement.prototype.play = function (...args) {
        if (this instanceof HTMLAudioElement) {
            if (audio !== this) {
                for (const event of events) audio?.removeEventListener(event, reportPosition);
                audio?.removeEventListener('ended', finishTrack, true);
                audio = this;
                if (request) request.started = request.progressed = false;
                audio.addEventListener('ended', finishTrack, true);
                for (const event of events) audio.addEventListener(event, reportPosition);
                reportPosition();
            }
            this.volume = level;
        }
        const result = play.apply(this, args);
        if (this === audio && request && result) {
            const revision = request.revision;
            result.catch(error => {
                if (request?.revision === revision && error.name !== 'AbortError')
                    window.chrome.webview.postMessage({ playFailed: error.name, revision });
            });
        }
        return result;
    };
})();
