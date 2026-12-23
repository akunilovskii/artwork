(() => {
    if (window.top !== window || location.hostname !== 'vk.ru' ||
        location.pathname !== '/music/playlist/-34035188_71224328') return;
    let wanted = window.artworkResume || 15;
    let previous = -1;
    let opened = false;
    const update = () => {
        const more = !opened && [...document.querySelectorAll('[role=button],button')].find(e=>/^(Показать все|Показать всё|Show all|Смотреть все|Все треки)$/i.test(e.innerText.trim()));
        const count = [...document.querySelectorAll('[aria-disabled]')].filter(r =>
            r.parentElement?.parentElement?.querySelector(':scope > [role="button"][aria-label]') &&
            r.innerText.includes('\n')).length;
        if (!opened && more) {
            opened = true;
            more.click();
            return;
        }
        if (!count || count === previous) return;
        previous = count;
        const total = Number(document.body?.innerText.match(/(?:Треки|Tracks)\s*(\d+)/i)?.[1]);
        window.chrome.webview.postMessage({ loadedTracks: count, target: total > 0 ? Math.min(total, wanted) : wanted });
        if (count >= wanted || (total > 0 && count >= total)) {
            observer.disconnect();
            window.chrome.webview.postMessage('ready');
        } else if (count >= 20) {
            requestAnimationFrame(() => window.scrollTo(0, document.documentElement.scrollHeight));
        }
    };
    // Coalesce VK's DOM mutations into one layout read per rendered frame.
    let frame;
    const observer = new MutationObserver(() => {
        if (!frame) frame = requestAnimationFrame(() => { frame = null; update(); });
    });
    window.loadArtworkPage = target => {
        if (frame) cancelAnimationFrame(frame);
        frame = null;
        wanted = target;
        previous = -1;
        observer.observe(document, {subtree:true,childList:true});
        update();
    };
    window.loadArtworkPage(wanted);

    // VK can use a detached audio element, so listen on the element itself.
    const play = HTMLMediaElement.prototype.play;
    let audio;
    let level = window.artworkInitialVolume ?? 0.65;
    let selection;
    let lastArtwork;
    let lastRecording;
    function reportArtwork() {
        if (!selection) return;
        const { key, title, artist } = selection;
        const metadata = navigator.mediaSession?.metadata;
        const images = metadata?.title === title && metadata.artist === artist
            ? Array.from(metadata.artwork || []) : [];
        const width = image => parseInt(image.sizes, 10) || 0;
        const sources = images.sort((a, b) => width(b) - width(a)).map(image => image.src);
        sources.push(window.artworkCovers?.get(key));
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
    window.artworkRequest = (id, revision) => { request = { id, revision }; };
    function finishTrack(event) {
        if (event.target !== audio || !request) return;
        // Keep VK's unfiltered autoplay handler from advancing before the app picks a row.
        event.stopImmediatePropagation();
        window.chrome.webview.postMessage({ ended: request.id, revision: request.revision });
        request = null;
    }
    const events = ['timeupdate', 'durationchange', 'seeked', 'loadedmetadata', 'emptied', 'pause', 'playing'];
    function reportPosition(event) {
        if (event?.type === 'pause' || event?.type === 'playing')
            window.chrome.webview.postMessage({paused: audio.paused});
        const media = navigator.mediaSession?.metadata;
        if (media?.title && !audio.paused && audio.currentTime > 0) {
            const recording = JSON.stringify([media.title, media.artist]);
            if (recording !== lastRecording) {
                lastRecording = recording;
                window.chrome.webview.postMessage({ playingTitle: media.title, artist: media.artist });
            }
        }
        reportArtwork();
        const duration = Number.isFinite(audio.duration) ? audio.duration : 0;
        window.chrome.webview.postMessage({ position: audio.currentTime, duration });
    }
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
                audio.addEventListener('ended', finishTrack, true);
                for (const event of events) audio.addEventListener(event, reportPosition);
                reportPosition();
            }
            this.volume = level;
        }
        return play.apply(this, args);
    };
})();
