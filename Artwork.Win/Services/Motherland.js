((action, startOnly = false, revision = 0) => {
    if (location.hostname !== 'vk.ru' || location.pathname !== '/music/playlist/-34035188_71224328') return null;
    const rows = [];
    if (!action) window.artworkCovers = new Map();
    const stats = document.querySelector('[data-testid=musicplayliststatistics-title]')?.parentElement?.innerText;
    const total = Number(stats?.replace(/\s/g, '').match(/\d+/)?.[0] ||
        document.body.innerText.match(/(?:Треки|Tracks)\s*(\d+)/i)?.[1] || 0);
    for (const row of document.querySelectorAll('[aria-disabled]')) {
        const group = row.parentElement?.parentElement;
        if (!group) continue;
        const id = row.querySelector('a[href*="/audio"]')?.pathname.match(/^\/audio(-?\d+_\d+)/)?.[1];
        const play = group.querySelector(':scope > [role="button"][aria-label]');
        if (!play && !id) continue;
        const lines = row.innerText.split('\n').map(x => x.trim()).filter(Boolean);
        const field = name => row.querySelector('[data-testid=MusicTrackRow_' + name + ']')?.textContent.trim();
        const Title = field('Title') || lines[0];
        const timePattern = /^(?:(\d+):)?(\d+):(\d{2})$/;
        const Artist = field('Authors') || lines.slice(1, id && timePattern.test(lines.at(-1)) ? -1 : undefined).join(' ').replace(/ , /g, ', ');
        if (!Title || !Artist) continue;
        const Available = row.ariaDisabled === 'false' && !!id;
        if (!action) {
            const image = group.querySelector('img');
            const source = image?.currentSrc || image?.src;
            if (source) window.artworkCovers.set(id || Artist + '\n' + Title, source);
        }
        if (action && action === id && Available) {
            if (!play) return false;
            window.artworkRequest?.(id, revision);
            if (startOnly) {
                const media = navigator.mediaSession?.metadata;
                const playing = [...document.querySelectorAll('button,[role=button]')]
                    .some(button => /^(Приостановить|Пауза|Pause)$/.test(button.innerText));
                if (playing && media?.title === Title && media.artist === Artist) return true;
            }
            play.click();
            return true;
        }
        const duration = (field('Duration') || lines.at(-1))?.match(timePattern);
        const Seconds = duration ? Number(duration[1] || 0) * 3600 + Number(duration[2]) * 60 + Number(duration[3]) : 0;
        rows.push({ Id: id || '', Title, Artist, Available, Seconds });
    }
    if (action) return false;
    return { Tracks: rows, OldestFirst: false, Total: total };
})
