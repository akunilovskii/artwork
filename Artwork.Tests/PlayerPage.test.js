const test = require('node:test');
const assert = require('node:assert/strict');
const vm = require('node:vm');
const fs = require('node:fs');
const path = require('node:path');

function player(pathname = '/audio') {
    const messages = [];
    class Audio extends EventTarget {
        currentTime = 0;
        duration = 144;
        paused = true;
        ended = false;
        play() {
            this.paused = false;
            this.dispatchEvent(new Event('playing'));
            return Promise.resolve();
        }
        progress(time) {
            this.currentTime = time;
            this.dispatchEvent(new Event('timeupdate'));
        }
        finish(time) {
            this.currentTime = time;
            this.ended = this.paused = true;
            this.dispatchEvent(new Event('ended'));
        }
    }
    const page = {
        HTMLMediaElement: Audio, HTMLAudioElement: Audio,
        location: { origin: 'https://vk.ru', pathname },
        chrome: { webview: { postMessage: value => messages.push(value) } }
    };
    page.window = page.top = page;
    const script = path.join(__dirname, '../Artwork.Win/Services/PlayerPage.js');
    vm.runInNewContext(fs.readFileSync(script, 'utf8'), page);
    page.artworkRequest('ya:1', 7, 144);
    return { messages, Audio };
}

test('An auxiliary sound cannot confirm playback or advance the queue', () => {
    const { messages, Audio } = player();
    const cue = new Audio();
    cue.duration = 0.4;
    cue.play();
    cue.progress(0.2);
    cue.finish(0.4);
    assert.equal(messages.length, 0);
    const song = new Audio();
    song.play();
    assert.equal(messages.filter(m => m.started).length, 1);
});

test('An early end or an end without progress cannot advance the queue', () => {
    for (const early of [true, false]) {
        const { messages, Audio } = player();
        const song = new Audio();
        song.play();
        if (early) song.progress(2);
        song.finish(early ? 3 : 144);
        assert.equal(messages.some(m => m.ended), false);
    }
});

test('Album pages report the same playback events as the search page', () => {
    const { messages, Audio } = player('/music/playlist/-123_456');
    const song = new Audio();
    song.play();
    song.progress(42);
    assert.equal(messages.at(-1).position, 42);
});

test('A complete track advances once with the original catalog key and revision', () => {
    const { messages, Audio } = player();
    const song = new Audio();
    song.duration = 143.85;
    song.play();
    song.progress(2);
    song.finish(143.85);
    song.finish(143.85);
    const ended = messages.filter(m => m.ended);
    assert.equal(ended.length, 1);
    assert.equal(ended[0].ended, 'ya:1');
    assert.equal(ended[0].revision, 7);
});

test('A cue during buffering cannot steal the song or its controls', () => {
    const { messages, Audio } = player();
    const song = new Audio();
    song.duration = NaN;
    song.play();
    const cue = new Audio();
    cue.duration = 0.25;
    cue.play();
    cue.finish(0.25);
    song.duration = 144;
    song.progress(1);
    assert.equal(messages.filter(m => m.started).length, 1);
    cue.play();
    song.progress(42);
    assert.equal(messages.at(-1).position, 42);
    song.finish(144);
    assert.equal(messages.at(-1).ended, 'ya:1');
});
