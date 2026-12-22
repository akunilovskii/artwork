(action => {
    if (location.hostname !== 'vk.ru' || location.pathname !== '/audios-34035188') return null;
    const rows = [];
    for (const row of document.querySelectorAll('[aria-disabled]')) {
        const link = row.querySelector('a[href*="/audio"]');
        const id = link?.pathname.match(/^\/audio(-?\d+_\d+)/)?.[1];
        const play = row.parentElement?.parentElement?.querySelector(':scope > [role="button"][aria-label]');
        if (!id && !play) continue;
        const [Title, Artist] = row.innerText.split('\n').map(s => s.trim());
        if (!Title || !Artist) continue;
        const Available = row.ariaDisabled === 'false' && !!id;
        if (action && action === id && Available) {
            row.scrollIntoView({block:'center'});
            if (!play) return false;
            play.click();
            return true;
        }
        rows.push({ Id: id || '', Title, Artist, Available });
    }
    if (action) return false;
    const sort = [...document.querySelectorAll('[role="button"][aria-expanded],button[aria-expanded]')]
        .map(b => b.innerText.trim().toLowerCase())
        .find(text => /^(по умолчанию|по дате добавления|default|by default|by date added|date added)$/.test(text));
    if (!sort) return null;
    const oldestFirst = /дат|date/.test(sort);
    return { Tracks: oldestFirst ? rows.reverse() : rows, OldestFirst: oldestFirst };
})
