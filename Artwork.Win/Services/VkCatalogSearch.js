(() => {
    if (location.origin !== 'https://vk.ru') return;
    const duration = /^(?:(\d+):)?(\d+):(\d\d)$/;
    function read() {
        const rows = [];
        for (const row of document.querySelectorAll('[aria-disabled="false"]')) {
            if (!row.getClientRects().length) continue;
            const group = row.parentElement?.parentElement;
            const play = group?.querySelector(':scope > [role="button"][aria-label]');
            if (!play) continue;
            const field = name => row.querySelector('[data-testid=MusicTrackRow_' + name + ']')?.textContent.trim();
            const lines = row.innerText.split('\n').map(s => s.trim()).filter(Boolean);
            const time = (field('Duration') || lines.at(-1))?.match(duration);
            const Title = field('Title') || lines[0];
            const Artist = field('Authors') || lines.slice(1, -1).join(' ');
            if (!Title || !Artist || !time) continue;
            const Seconds = Number(time[1] || 0) * 3600 + Number(time[2]) * 60 + Number(time[3]);
            const Id = row.querySelector('a[href*="/audio"]')?.pathname.match(/^\/audio(-?\d+_\d+)/)?.[1] || '';
            rows.push({ data: { Title, Artist, Seconds, Id }, group, play });
            if (rows.length === 50) break;
        }
        return rows;
    }

    window.artworkSearchRows = () => read().map(r => r.data);
    window.artworkSelectMatch = match => {
        const current = read().find(({data}) => data.Title === match.Title && data.Artist === match.Artist &&
            data.Seconds === match.Seconds && data.Id === match.Id);
        if (!current) return false;
        current.group.style.outline = '2px solid #32996b';
        current.group.style.outlineOffset = '-2px';
        current.group.style.borderRadius = '8px';
        current.group.scrollIntoView({ block: 'center' });
        current.play.focus({ preventScroll: true });
        return true;
    };

    // Wait for the result list to settle after VK renders its rows, without polling.
    let pending, previous = '';
    const observer = new MutationObserver(changed);
    const deadline = setTimeout(ready, 15000);
    function ready() {
        observer.disconnect();
        clearTimeout(pending);
        clearTimeout(deadline);
        window.chrome.webview.postMessage('vk-search-ready');
    }
    function changed() {
        const data = JSON.stringify(window.artworkSearchRows());
        if (data === previous) return;
        previous = data;
        clearTimeout(pending);
        if (data !== '[]') pending = setTimeout(ready, 500);
    }
    observer.observe(document.body, { childList: true, subtree: true, characterData: true });
    changed();
})()
