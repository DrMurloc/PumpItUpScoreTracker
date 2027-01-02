(() => {
    const bar = document.querySelector('[data-panel=bar]');
    if (!bar) return;

    const PAUSE_BEFORE_ASKING_FOR_PEOPLE = 250;
    const LONGEST_WAIT_FOR_A_FILE = 10_000;
    const TIME_FOR_A_PRESS_TO_LAND = 100;
    const PAGES_WHEN_NOTHING_IS_FOUND = 4;
    const NONE = -1;
    const TIER_LISTS = 'tier-lists';
    const FEWEST_RECENT_PAGES = 2;
    const FOLDER = /^[sdc]\d+$/;
    const FOLDER_ADDRESS = /^\/TierLists\/(Single|Double|CoOp)\/(\d+)\/?$/i;
    const HANGUL = /[ㄱ-힣ᄀ-ᇿ]/;
    const ANY_LETTER = /./su;
    const READABLE_LETTER = /[\p{L}\p{N}]/u;
    const MOST_PLAYERS_OF_A_CO_OP = 5;
    const KEY_OF_AN_UNFINISHED_LETTER = 229;
    const DESKTOP = 960;
    const TABLET = 700;
    const LOWEST_KEYBOARD = 80;
    const ZOOMED_IN = 1.05;
    const SHORTEST_FLICK = 10;
    const MIDDLE = 1;

    const isKorean = document.documentElement.lang === 'ko';
    const piece = (name, within = bar) => within.querySelector(`[data-panel=${name}]`);
    const facts = JSON.parse(piece('answers').dataset.known);
    const part = (row, name) => row.querySelector(`[data-part=${name}]`);
    const say = (text, ...holes) => holes.reduce((said, hole, at) => said.replace(`{${at}}`, () => hole), text);
    const isUnfinished = event => event.keyCode === KEY_OF_AN_UNFINISHED_LETTER;
    const knowsPopovers = CSS.supports('selector(:popover-open)');
    const leavesTheSite = address => !address.startsWith('/');
    const isAtLeast = width => matchMedia(`(min-width: ${width}px)`).matches;

    const recents = recentPages.of(facts.viewer);
    const tally = searchTally.on(() => !isAtLeast(DESKTOP));
    const here = {};

    function arriveAt(id) {
        const kind = FOLDER.test(id) ? 'folders' : 'pages';
        here[kind] = id;
        recents.keep(kind, id);
    }

    const slots = [...document.querySelectorAll('[data-panel=slot]')];
    const withItsEnd = path => `${path.replace(/\/+$/, '')}/`.toLowerCase();
    const addressesOf = slot => [slot.pathname, ...slot.dataset.also?.split(' ') ?? []].map(withItsEnd);
    let address = location.href;

    function markTheSlot() {
        const at = withItsEnd(location.pathname);
        for (const slot of slots) {
            if (addressesOf(slot).some(own => own === '/' ? at === own : at.startsWith(own))) slot.setAttribute('aria-current', 'page');
            else slot.removeAttribute('aria-current');
        }
    }

    function keepTheFolder() {
        const [, side, level] = facts.hasFolders && FOLDER_ADDRESS.exec(location.pathname) || [];
        if (side) arriveAt(`${side[0].toLowerCase()}${Number(level)}`);
    }

    function arrive() {
        address = location.href;
        markTheSlot();
        keepTheFolder();
    }

    function follow(step) {
        const original = history[step];
        history[step] = function (...how) {
            original.apply(this, how);
            arrive();
        };
    }

    const arrivedAt = piece('answers').dataset.here;
    if (arrivedAt) arriveAt(arrivedAt.toLowerCase());
    for (const step of ['pushState', 'replaceState']) follow(step);

    function empty(name) {
        return document.querySelector(`template[data-empty="${name}"]`).content.firstElementChild.cloneNode(true);
    }

    function fill(row, name, text) {
        if (text) part(row, name).textContent = text;
        else part(row, name).remove();
    }

    function leadTo(row, address) {
        const link = part(row, 'link');
        link.href = address;
        if (leavesTheSite(address)) Object.assign(link, { target: '_blank', rel: 'noopener' });
        return row;
    }

    const firstLetterOf = (name, letter) => letter.exec(name)?.[0].toUpperCase() ?? '?';
    const emptyBalls = [...document.querySelectorAll('template[data-any-level]')].map(template => template.dataset);
    const kindsOfBalls = new Set(emptyBalls.map(ball => ball.empty));
    const { anyLevel } = emptyBalls[0];

    const whyItGlows = document.querySelector('template[data-glows]')?.dataset ?? {};

    function drawBall({ kind, level, to, glow }) {
        const ball = empty(`ball-${kind}`);
        const [picture, words] = ball.children;
        const withItsLevel = text => text.replace(anyLevel, level);
        picture.src = withItsLevel(picture.getAttribute('src'));
        picture.alt = withItsLevel(picture.alt);
        words.setAttribute('aria-label', picture.alt);
        words.firstElementChild.textContent = withItsLevel(words.textContent);
        if (whyItGlows[glow]) for (const drawn of [picture, words]) Object.assign(drawn.dataset, { glow, tip: whyItGlows[glow] });
        if (to) ball.href = to;
        return ball;
    }

    function drawName(chart) {
        const ball = empty('ball');
        part(ball, 'chip').textContent = chart.shown.toUpperCase();
        ball.href = chart.to;
        return ball;
    }

    const hasABall = ({ type, level, code, shown }) => shown === code && kindsOfBalls.has(`ball-${type}`)
        && !(type === 'coop' && level > MOST_PLAYERS_OF_A_CO_OP);
    const ballOfChart = chart => hasABall(chart) ? drawBall({ kind: chart.type, level: chart.level, to: chart.to, glow: chart.glow }) : drawName(chart);
    const ballOfFolder = ({ side, level, to }) => drawBall({ kind: `folder-${side}`, level, to });

    const written = (number, { language }) => number.toLocaleString(language, { useGrouping: 'always' });

    function fillHowMany(row, number, index) {
        const many = part(row, 'many');
        many.textContent = say(number === 1 ? many.dataset.one : many.dataset.more, written(number, index));
    }

    function drawArtist(artist, isAnswer, typed, index) {
        const row = empty(artist.kind);
        const { as, answer } = part(row, 'line').dataset;
        part(row, 'fan').append(...artist.songs.map(song => Object.assign(empty('fan'), { src: song.picture })));
        fill(row, 'name', artist.name);
        fill(row, 'line', artist.only ?? (artist.word ? say(as, artist.word) : isAnswer && answer));
        fillHowMany(row, artist.made, index);
        return leadTo(row, artist.to);
    }

    const idOf = row => row.kind === 'community' ? `community:${row.name}` : row.id;

    const draw = {
        mix(mix) {
            const here = encodeURIComponent(location.pathname + location.search);
            return leadTo(empty(`mix-${mix.id}`), `/Mix/Set?mix=${mix.id}&redirectUrl=${here}&stay=true`);
        },
        page(page, isAnswer) {
            const row = empty('page');
            const line = isAnswer && page.line;
            part(row, 'icon').innerHTML = page.icon;
            fill(row, 'name', page.name);
            fill(row, 'line', line);
            fill(row, 'word', !line && page.word);
            fill(row, 'where', !page.signIn && page.where);
            if (!page.signIn) part(row, 'sign-in').remove();
            row.dataset.id = page.id;
            return leadTo(row, page.to);
        },
        folder(folder) {
            const row = empty('folder');
            part(row, 'ball').replaceWith(...ballOfFolder(folder).childNodes);
            fill(row, 'name', folder.name);
            row.dataset.id = TIER_LISTS;
            return leadTo(row, folder.to);
        },
        song(song, isAnswer, typed, index, mostBalls) {
            const row = empty('song');
            const { charts, more } = index.balls(song, mostBalls(Boolean(song.without)));
            const jacket = part(row, 'jacket');
            jacket.src = song.picture;
            jacket.nextElementSibling.dataset.first = firstLetterOf(song.name, ANY_LETTER);
            fill(row, 'name', song.name);
            fill(row, 'korean', (isKorean || HANGUL.test(typed)) && song.korean);
            fill(row, 'without', song.without && say(part(row, 'without').dataset.text, song.without));
            fill(row, 'more', more > 0 && `+${more}`);
            if (facts.elsewhere) fill(row, 'by', song.by);
            part(row, 'balls').prepend(...charts.map(ballOfChart));
            row.dataset.wanted = charts.indexOf(song.chart);
            return leadTo(row, facts.elsewhere ? song.page : (song.chart ?? charts[0]).to);
        },
        other(song, isAnswer, typed) {
            const row = empty('other');
            const jacket = part(row, 'jacket');
            const on = part(row, 'on');
            jacket.src = song.picture;
            jacket.nextElementSibling.dataset.first = firstLetterOf(song.name, ANY_LETTER);
            fill(row, 'name', song.name);
            fill(row, 'korean', (isKorean || HANGUL.test(typed)) && song.korean);
            on.textContent = !song.year ? song.mix : song.by ? say(on.dataset.by, song.mix, song.year, song.by) : say(on.dataset.text, song.mix, song.year);
            return leadTo(row, song.page);
        },
        'song-artist': drawArtist,
        'step-artist': drawArtist,
        'mix-page'(mix, isAnswer, typed, index) {
            const row = empty('mix-page');
            if (mix.logo) part(row, 'year').replaceWith(empty(`logo-${mix.logo}`));
            else part(row, 'year').textContent = mix.year;
            fill(row, 'name', mix.name);
            fillHowMany(row, mix.songs, index);
            return leadTo(row, mix.to);
        },
        community(community) {
            const row = empty('community');
            fill(row, 'name', community.name);
            row.dataset.id = idOf(community);
            return leadTo(row, community.to);
        },
        person(person) {
            const row = empty('person');
            const face = part(row, 'face');
            const player = part(row, 'player');
            const [flag, name, country] = player.children;
            face.dataset.letter = firstLetterOf(person.name, READABLE_LETTER);
            face.firstElementChild.src = person.picture;
            name.textContent = person.name;
            if (person.flag) {
                flag.src = person.flag;
                country.textContent = say(country.textContent, person.country);
            } else {
                delete player.dataset.flag;
                flag.remove();
                country.remove();
            }
            fill(row, 'tag', person.tag);
            for (const mark of ['you', 'rival', 'community']) if (mark !== person.mark) part(row, mark).remove();
            return leadTo(row, person.to);
        },
        recentPage(id, page) {
            const row = draw[page.kind](page);
            const forget = empty('forget');
            forget.setAttribute('aria-label', say(forget.getAttribute('aria-label'), page.name));
            row.append(forget);
            row.dataset.recent = id;
            return row;
        },
        recentFolders(folders) {
            const row = empty('balls');
            part(row, 'balls').append(...folders.map(ballOfFolder));
            row.dataset.wanted = 0;
            return row;
        }
    };

    const read = async address => {
        const answer = await fetch(address, { signal: AbortSignal.timeout(LONGEST_WAIT_FOR_A_FILE) });
        if (!answer.ok) throw new Error(`${address} answered ${answer.status}`);
        return answer.json();
    };

    const addressOf = page => {
        const to = Object.entries(facts.holes).reduce((address, [hole, text]) => address.replace(hole, text), page.to);
        return page.signIn ? `/Login?returnUrl=${encodeURIComponent(to)}` : to;
    };

    let reading = null;
    const readFiles = () => reading ??= Promise.all([facts.songs, facts.destinations].map(read)).then(([songs, destinations]) => {
        const pages = [...destinations.pages, ...facts.tournaments]
            .filter(page => !facts.leftOut.includes(page.id))
            .map(page => ({ ...page, to: addressOf(page) }));
        const index = siteSearch.over({
            songs, destinations: { ...destinations, pages }, ownCommunities: facts.ownCommunities, levels: facts.levels
        });
        const offered = {
            pages: new Map([...index.pages, ...index.communities].map(row => [idOf(row).toLowerCase(), row])),
            folders: new Map(index.folders.map(folder => [folder.code, folder]))
        };
        return { ...index, offered };
    }).catch(error => {
        reading = null;
        throw error;
    });

    let readingElsewhere = null;
    const readElsewhere = () => readingElsewhere ??= Promise.all([readFiles(), read(facts.elsewhere)]).then(([index, file]) => index.learn(file)).catch(error => {
        readingElsewhere = null;
        throw error;
    });

    async function askForPeople(name, signal) {
        const answer = await fetch(facts.people, { method: 'POST', body: new URLSearchParams({ name }), signal });
        if (!answer.ok) throw new Error(`${facts.people} answered ${answer.status}`);
        return answer.json();
    }

    const liveImport = piece('import-live', document);

    const bringTheImportTo = panel => liveImport && piece('import-offline', panel).before(liveImport);

    function tellTheImportItIsSeen(island) {
        if (desktop.isOpen() || phone.isOpen()) PIU.tell(island, 'import', true);
    }

    const question = () => liveImport?.querySelector('dialog[open]');

    function letTheImportGo() {
        const go = liveImport && piece('import-go', liveImport);
        if (!go) return;
        const isTyped = [...liveImport.querySelectorAll('.piu-login input')].every(box => box.value.trim());
        go.disabled = !isTyped || Boolean(liveImport.closest('[data-offline]'));
    }

    function closeTheForm(form) {
        piece('import-shut', form).click();
        inView().input.focus({ preventScroll: true });
    }

    liveImport?.addEventListener('input', letTheImportGo);
    document.addEventListener('components-reconnect-state-changed', event => {
        for (const each of document.querySelectorAll('[data-panel=import]')) each.toggleAttribute('data-offline', event.detail.state !== 'hide');
        letTheImportGo();
    }, true);

    function searchIn({ box, answers, menu, theImport, isImportFirst, mostBalls, mostRecent }) {
        const input = box.querySelector('input');
        const list = piece('list', answers);
        const recent = piece('recent', answers);
        const found = piece('found', answers);
        const start = piece('start', answers);
        const nothing = piece('nothing', answers);
        const tryThis = piece('try', answers);
        const emptyTheBox = piece('empty', box);

        let index = null;
        let elsewhere = facts.elsewhere ? {} : undefined;
        let people;
        let asking = null;
        let pause = 0;
        let rows = [];
        let marked = NONE;
        let ball = NONE;
        let hasMoved = false;
        let isPreparing = false;
        let isWaiting = false;
        let takesTheFirst = false;
        let drawings = 0;
        let first = NONE;
        let isPressed = false;
        let afterThePress = null;

        const text = () => input.value.trim();
        const ballsOf = row => [...row?.querySelectorAll('.sh-ball') ?? []];
        const isOfFolders = row => 'folders' in row.dataset;
        const linkOf = row => part(row, 'link') ?? ballsOf(row)[0];

        function placeTheImport() {
            if (!theImport) return;
            const isTyped = Boolean(text());
            theImport.hidden = isTyped && rows[marked]?.dataset.id !== theImport.dataset.importer;
            if (!isImportFirst) return;
            const beside = isTyped ? answers.nextElementSibling : answers.previousElementSibling;
            if (beside !== theImport) answers[isTyped ? 'after' : 'before'](theImport);
        }

        function mark(at, atBall = NONE, isPointedAt = false) {
            marked = at;
            ball = atBall;
            if (!isPointedAt) placeTheImport();
            rows.forEach((row, each) => {
                const isMarked = each === at;
                const showsNone = isOfFolders(row) && (!isMarked || isPointedAt);
                const wanted = showsNone ? NONE : Number(row.dataset.wanted ?? NONE);
                const shown = isMarked && atBall !== NONE ? atBall : wanted;
                row.setAttribute('aria-selected', String(isMarked));
                row.tabIndex = isMarked ? 0 : -1;
                ballsOf(row).forEach((one, position) => one.toggleAttribute('data-on', position === shown));
            });
            const row = rows[at];
            const active = atBall === NONE ? row : ballsOf(row)[atBall];
            if (active) input.setAttribute('aria-activedescendant', active.id);
            else input.removeAttribute('aria-activedescendant');
        }

        function countRows(areStillThere) {
            if (!areStillThere) {
                drawings += 1;
                mark(NONE);
            }
            rows = [...list.querySelectorAll('[role=option]')].filter(row => !row.hidden && !row.closest('[hidden]'));
            rows.forEach((row, at) => {
                row.id = `${list.id}-${drawings}-${at}`;
                row.setAttribute('aria-posinset', at + 1);
                row.setAttribute('aria-setsize', rows.length);
                ballsOf(row).forEach((one, position) => { one.id = `${row.id}-${position}`; });
            });
        }

        function light(isTyped) {
            const listed = new Set(rows.map(row => row.dataset.id));
            menu.toggleAttribute('data-typed', isTyped);
            for (const entry of menu.querySelectorAll('[data-entry]')) {
                entry.toggleAttribute('data-lit', isTyped && listed.has(entry.dataset.entry));
            }
        }

        function showStart(most, without = []) {
            start.hidden = most === 0;
            [...start.querySelectorAll('[role=option]')].forEach((row, at) => {
                row.hidden = at >= most || without.includes(row.dataset.id);
            });
        }

        function drawRecent(section, rows, hasClear) {
            const drawn = empty(section);
            if (hasClear) drawn.querySelector('h3').append(empty('clear'));
            drawn.append(...rows);
            return drawn;
        }

        function showWhereYouWere() {
            const kept = recents.read();
            const elsewhere = kind => kept[kind].filter(id => id !== here[kind]);
            isWaiting = !index && isPreparing && ['pages', 'folders'].some(kind => elsewhere(kind).length > 0);
            if (isWaiting) {
                recent.append(empty('wait'));
                showStart(0);
                tryThis.hidden = true;
                return;
            }

            const offered = kind => index ? elsewhere(kind).filter(id => index.offered[kind].has(id)).slice(0, mostRecent[kind]()) : [];
            const pages = offered('pages');
            const folders = offered('folders');
            const isNewHere = pages.length < FEWEST_RECENT_PAGES;
            if (pages.length > 0) {
                recent.append(drawRecent('recent-pages', pages.map(id => draw.recentPage(id, index.offered.pages.get(id))), true));
            }
            if (folders.length > 0) {
                recent.append(drawRecent('recent-folders', [draw.recentFolders(folders.map(code => index.offered.folders.get(code)))], pages.length === 0));
            }
            showStart(isNewHere ? Infinity : 0, pages);
            tryThis.hidden = !isNewHere;
        }

        function drawSection({ kind, rows: found, all }, typed) {
            const section = empty(kind);
            section.append(...found.map(row => draw[row.kind](row, false, typed, index, mostBalls)));
            const link = part(section, 'all');
            if (!link) return section;
            if (all) Object.assign(link, { href: all.to, textContent: say(all.isOfSongs ? link.dataset.songs : link.dataset.text, written(all.count, index)) });
            else link.remove();
            return section;
        }

        function drawWhyNobodyIsThere() {
            const section = empty('people');
            section.append(empty(people === null ? 'offline' : 'wait'));
            return section;
        }

        function drawAnswer(answer, typed) {
            const row = draw[answer.kind](answer, true, typed, index, mostBalls);
            row.dataset.answer = '';
            return row;
        }

        function show(addsPeople) {
            const typed = text();
            emptyTheBox.hidden = !input.value;
            tryThis.hidden = Boolean(typed);
            nothing.hidden = true;
            recent.replaceChildren();
            isWaiting = Boolean(typed) && !index && isPreparing;
            if (!typed) {
                found.replaceChildren();
                showWhereYouWere();
                return 0;
            }
            if (!index) {
                found.replaceChildren(...isWaiting ? [empty('wait')] : []);
                showStart(0);
                return 0;
            }

            const { mixes, answer, sections, isClosest, isNowhereHere, isNothing } = index.ask(typed, people, elsewhere);
            const parts = [
                ...mixes.map(mix => () => draw.mix(mix)),
                ...answer ? [() => drawAnswer(answer, typed)] : [],
                ...isNowhereHere ? [() => empty('nothing-here')] : [],
                ...sections.map(section => () => drawSection(section, typed)),
                ...people ? [] : [drawWhyNobodyIsThere]
            ];
            const staying = addsPeople ? Math.max(0, found.children.length - 1) : 0;
            for (const part of [...found.children].slice(staying)) part.remove();
            found.append(...parts.slice(staying).map(part => part()));
            const nobodyKnows = isNothing && people !== null;
            showStart(nobodyKnows ? PAGES_WHEN_NOTHING_IS_FOUND : 0);
            if (isClosest || nobodyKnows) {
                const [before, after] = (elsewhere?.hasFailed ? nothing.dataset.onTheMix : nothing.dataset.text).split('{0}');
                const name = document.createElement('b');
                const closest = document.createElement('span');
                name.textContent = typed;
                closest.textContent = nothing.dataset.closest;
                nothing.replaceChildren(before, name, ...isClosest ? [`${after} `, closest] : [after]);
                nothing.hidden = false;
            }
            return mixes.length;
        }

        function whatItSays() {
            if (!nothing.hidden) return 'nothing';
            return found.querySelector('[role=option]') ? 'answers' : null;
        }

        function redraw(keepsTheMark, addsPeople = false) {
            const kept = [marked, ball];
            const at = first = show(addsPeople);
            countRows(addsPeople);
            mark(...keepsTheMark ? kept : [at]);
            light(Boolean(text()));
            tally.see(text(), whatItSays());
        }

        function take(row = rows[marked]) {
            (ballsOf(row)[ball === NONE ? Number(row.dataset.wanted ?? NONE) : ball] ?? linkOf(row)).click();
        }

        function forget(row) {
            if (!row?.dataset.recent) return false;
            const at = rows.indexOf(row);
            recents.forget('pages', row.dataset.recent);
            redraw(false);
            mark(Math.min(at, rows.length - 1));
            return true;
        }

        function forgetEverything() {
            recents.clear();
            redraw(false);
            input.focus();
        }

        function lookForPeople() {
            clearTimeout(pause);
            asking?.abort();
            people = undefined;
            const name = text();
            if (!name) return;
            const mine = asking = new AbortController();
            pause = setTimeout(async () => {
                const answer = await askForPeople(name, mine.signal).catch(() => null);
                if (mine.signal.aborted) return;
                people = answer;
                redraw(true, true);
            }, PAUSE_BEFORE_ASKING_FOR_PEOPLE);
        }

        function begin(files) {
            const takesOne = takesTheFirst;
            index = files;
            isPreparing = false;
            takesTheFirst = false;
            if (!isWaiting) return;
            redraw(false);
            const hasTheFirst = text() || recent.hasChildNodes();
            if (takesOne && hasTheFirst && rows[marked]) take();
            else takesTheFirst = takesOne && Boolean(elsewhere?.isComing);
        }

        function drawWhatIsElsewhere(file) {
            const [row, was, takesOne] = [rows[marked], ball, takesTheFirst];
            const hasTheFocus = Boolean(row) && row === document.activeElement;
            const stays = row && (hasTheFocus || marked !== first || ball !== NONE) && linkOf(row).href;
            elsewhere = file;
            if (!index || !text()) return;
            takesTheFirst = false;
            redraw(false);
            const at = stays ? rows.findIndex(each => linkOf(each).href === stays) : NONE;
            if (at !== NONE) mark(at, was);
            if (hasTheFocus) rows[marked]?.focus({ preventScroll: true });
            if (takesOne && rows[marked]) take();
        }

        function bringWhatIsElsewhere() {
            if (!elsewhere || elsewhere.isComing || elsewhere.others) return;
            elsewhere = { isComing: true };
            readElsewhere().catch(() => ({ hasFailed: true })).then(file => {
                const arrive = () => drawWhatIsElsewhere(file);
                if (isPressed) afterThePress = arrive;
                else arrive();
            });
        }

        function letGo() {
            if (!isPressed) return;
            isPressed = false;
            setTimeout(() => {
                if (isPressed) return;
                afterThePress?.();
                afterThePress = null;
            }, TIME_FOR_A_PRESS_TO_LAND);
        }

        function prepare() {
            if (index || isPreparing) return;
            isPreparing = true;
            readFiles().then(begin, () => begin(null));
        }

        function typed() {
            hasMoved = false;
            takesTheFirst = false;
            prepare();
            if (text()) bringWhatIsElsewhere();
            lookForPeople();
            redraw(false);
        }

        function write(words) {
            if (!words) tally.leave();
            input.value = words;
            typed();
        }

        function move(by) {
            if (rows.length === 0) return;
            const from = rows[marked] ? marked : by > 0 ? -1 : rows.length;
            hasMoved = true;
            mark((from + by + rows.length) % rows.length);
            rows[marked].scrollIntoView({ block: 'nearest' });
        }

        function moveBall(by, atTheEnd) {
            const balls = ballsOf(rows[marked]);
            if (balls.length === 0 || !(hasMoved || ball !== NONE || by > 0 && atTheEnd)) return false;
            const from = ball === NONE ? Number(rows[marked].dataset.wanted) : ball;
            mark(marked, from === NONE && by < 0 ? balls.length - 1 : (from + by + balls.length) % balls.length);
            return true;
        }

        function onKey(event) {
            if (isUnfinished(event) || event.ctrlKey || event.metaKey || event.altKey) return;
            const isInTheBox = event.target === input;
            if (!isInTheBox && event.target !== rows[marked]) return;
            const keys = {
                ArrowDown: () => move(1),
                ArrowUp: () => move(-1),
                ArrowRight: () => moveBall(1, !isInTheBox || input.selectionStart === input.value.length),
                ArrowLeft: () => moveBall(-1),
                Enter: () => {
                    if (rows[marked]) take();
                    else takesTheFirst = isWaiting || Boolean(text() && elsewhere?.isComing);
                },
                Delete: () => !input.value && forget(rows[marked])
            };
            if (!keys[event.key] || keys[event.key]() === false) return;
            event.preventDefault();
            if (!isInTheBox) rows[marked]?.focus();
        }

        input.addEventListener('input', typed);
        box.addEventListener('pointerover', prepare);
        input.addEventListener('focus', prepare);
        box.addEventListener('keydown', onKey);
        answers.addEventListener('keydown', onKey);
        answers.addEventListener('mousedown', event => event.preventDefault());
        answers.addEventListener('pointerdown', () => { isPressed = true; });
        for (const end of ['pointerup', 'pointercancel']) window.addEventListener(end, letGo);
        theImport?.addEventListener('mousedown', event => {
            if (!isTextBox(event.target)) event.preventDefault();
        });
        answers.addEventListener('pointermove', event => {
            const row = event.pointerType === 'mouse' && isAtLeast(DESKTOP) && event.target.closest('[role=option]');
            if (row && row !== rows[marked]) mark(rows.indexOf(row), NONE, true);
        });
        answers.addEventListener('click', event => {
            const row = event.target.closest('[role=option]');
            if (event.target.closest('[data-part=clear]')) forgetEverything();
            else if (event.target.closest('[data-part=forget]')) forget(row);
            else if (row && !event.target.closest('a')) linkOf(row).click();
            else if (row) tally.take();
        });
        answers.addEventListener('auxclick', event => {
            if (event.button === MIDDLE && event.target.closest('[role=option] a')) tally.take();
        });
        emptyTheBox.addEventListener('click', () => {
            write('');
            input.focus();
        });
        piece('level', answers).addEventListener('click', event => {
            write(event.currentTarget.textContent.trim());
            input.focus();
        });

        return { input, write, redraw, isEmpty: () => !input.value };
    }

    function panelOf({ panel, menuButton, box, opened = () => {}, ...limits }) {
        const search = searchIn({ box, answers: piece('answers', panel), menu: piece('pages', panel), theImport: piece('import', panel), ...limits });
        const { input } = search;
        const isOpen = () => knowsPopovers ? panel.matches(':popover-open') : panel.hasAttribute('data-stands-open');
        let isReady = false;

        function sayWhetherItIsOpen() {
            for (const each of [menuButton, input]) each.setAttribute('aria-expanded', String(isOpen()));
        }

        function stand(isIt) {
            if (knowsPopovers) panel.togglePopover(isIt);
            else {
                panel.toggleAttribute('data-stands-open', isIt);
                sayWhetherItIsOpen();
            }
        }

        function open(words = input.value) {
            const isNew = !isReady;
            if (isNew) {
                isReady = true;
                if (knowsPopovers) for (const float of bar.querySelectorAll('.piu-float:popover-open')) float.hidePopover();
                stand(true);
                bringTheImportTo(panel);
                search.write(words);
            }
            input.focus({ preventScroll: true });
            if (isNew) opened();
        }

        function close() {
            if (!isOpen()) return;
            isReady = false;
            stand(false);
            input.blur();
            search.write('');
        }

        function toggle() {
            if (isOpen()) close();
            else open();
        }

        function onEscape() {
            if (!isOpen()) return false;
            if (search.isEmpty()) close();
            else {
                search.write('');
                input.focus();
            }
            return true;
        }

        panel.addEventListener('toggle', sayWhetherItIsOpen);
        menuButton.addEventListener('click', event => {
            event.preventDefault();
            toggle();
        });
        input.addEventListener('focus', () => open());
        input.addEventListener('input', () => open());
        box.addEventListener('click', event => {
            if (!event.target.closest('button, .piu-float')) open();
        });

        return { ...search, isOpen, open, close, toggle, onEscape, sayWhetherItIsOpen };
    }

    function foldersOnADesktop() {
        if (isAtLeast(1360)) return 7;
        return isAtLeast(1060) ? 6 : 5;
    }

    function ballsOnAPhone(lacksTheLevel) {
        if (isAtLeast(TABLET)) return 9;
        return lacksTheLevel && !isAtLeast(390) ? 2 : 4;
    }

    const desktop = panelOf({
        panel: piece('panel'), menuButton: piece('menu'), box: piece('box'),
        mostBalls: lacksTheLevel => lacksTheLevel && !isAtLeast(1360) ? 2 : 4,
        mostRecent: { pages: () => 5, folders: foldersOnADesktop }
    });

    const sheet = piece('sheet', document);
    const scroller = piece('scroll', sheet);
    const phone = panelOf({
        panel: sheet, menuButton: piece('open', document), box: piece('box', sheet), isImportFirst: true,
        mostBalls: ballsOnAPhone,
        mostRecent: { pages: () => isAtLeast(TABLET) ? 5 : 4, folders: () => isAtLeast(TABLET) ? 5 : 6 },
        opened() {
            scroller.scrollTop = 0;
            makeItAStep();
        }
    });

    function keepTheCursorInThePanel() {
        let last = null;
        liveImport.addEventListener('focusin', event => { last = event.target; });
        new MutationObserver(() => {
            if (!last || last.isConnected) return;
            last = null;
            if (document.activeElement === document.body && inView().isOpen()) inView().input.focus({ preventScroll: true });
        }).observe(liveImport, { childList: true, subtree: true });
    }

    if (liveImport) keepTheCursorInThePanel();

    const isOnScreen = () => bar.getClientRects().length > 0;
    const inView = () => isAtLeast(DESKTOP) ? desktop : phone;

    function makeItAStep() {
        if (history.state?.piuDialog) return;
        history.scrollRestoration = 'manual';
        history.pushState({ ...history.state, piuDialog: location.href }, '');
        history.scrollRestoration = 'auto';
    }

    window.addEventListener('popstate', event => {
        if (phone.isOpen()) {
            event.stopImmediatePropagation();
            if (question()) {
                question().close();
                makeItAStep();
                return;
            }
            history.replaceState(history.state, '', address);
            setTimeout(() => { history.scrollRestoration = 'auto'; });
            phone.close();
        } else arrive();
    }, true);

    piece('back', sheet).addEventListener('click', event => {
        event.preventDefault();
        phone.close();
    });

    function stayAboveTheKeyboard() {
        const { height, offsetTop, scale } = window.visualViewport;
        const isUp = isTextBox(document.activeElement) && sheet.contains(document.activeElement) && scale < ZOOMED_IN
            && document.documentElement.clientHeight - height > LOWEST_KEYBOARD;
        sheet.toggleAttribute('data-above-keyboard', isUp);
        sheet.style.setProperty('--sh-seen-from', `${offsetTop}px`);
        sheet.style.setProperty('--sh-seen', `${height}px`);
    }

    for (const change of ['resize', 'scroll']) window.visualViewport.addEventListener(change, stayAboveTheKeyboard);
    for (const change of ['focusin', 'focusout']) sheet.addEventListener(change, stayAboveTheKeyboard);

    let isByFinger = false;
    scroller.addEventListener('pointerdown', event => { isByFinger = event.pointerType !== 'mouse'; });
    for (const back of ['focus', 'keydown']) phone.input.addEventListener(back, () => { isByFinger = false; });
    phone.input.addEventListener('input', () => { scroller.scrollTop = 0; });
    scroller.addEventListener('mousedown', event => {
        if (!isTextBox(event.target)) event.preventDefault();
    });
    scroller.addEventListener('scroll', () => {
        if (isByFinger && phone.isEmpty() && scroller.scrollTop > SHORTEST_FLICK) phone.input.blur();
    }, { passive: true });

    const isTextBox = at => at.isContentEditable || at.matches('input, textarea, select');

    document.addEventListener('keydown', event => {
        if (event.defaultPrevented || isUnfinished(event) || !isOnScreen() || question()) return;
        const withControl = event.ctrlKey || event.metaKey;
        if (withControl && !event.altKey && !event.shiftKey && event.key.toLowerCase() === 'k') {
            event.preventDefault();
            inView().toggle();
        } else if (event.key === '/' && !withControl && !event.altKey && !isTextBox(event.target)) {
            event.preventDefault();
            inView().open();
        } else if (event.key === 'Escape') {
            const form = event.target.closest?.('[data-panel=import-form]');
            if (form) closeTheForm(form);
            if (form || inView().onEscape()) event.preventDefault();
        }
    });

    document.addEventListener('pointerdown', event => {
        if (!event.target.closest('[data-panel=panel], [data-panel=box], [data-panel=menu], [data-panel=sheet], [data-panel=slots]')) inView().close();
    }, true);
    document.addEventListener('focusin', event => {
        const dialog = event.target.closest('dialog, [role=dialog], .mud-dialog-container');
        if (dialog && !dialog.closest('[data-panel=panel], [data-panel=sheet]')) inView().close();
    });
    bar.addEventListener('beforetoggle', event => {
        if (event.target.matches('.piu-float') && event.newState === 'open') inView().close();
    }, true);

    matchMedia(`(min-width: ${DESKTOP}px)`).addEventListener('change', () => {
        const left = [desktop, phone].find(each => each.isOpen());
        if (!left) return;
        const words = left.input.value;
        tally.drop();
        question()?.close();
        left.close();
        inView().open(words);
    });
    matchMedia(`(min-width: ${TABLET}px)`).addEventListener('change', () => {
        if (phone.isOpen()) phone.redraw(true);
    });

    const opensAnotherPage = link => link.origin === location.origin && !link.hasAttribute('download')
        && ['', '_self', '_top'].includes(link.target)
        && !(link.hash && link.pathname + link.search === location.pathname + location.search);

    window.addEventListener('click', event => {
        const link = event.target.closest?.('a[href]');
        if (!link || event.defaultPrevented || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return;
        inView().close();
        if (opensAnotherPage(link)) bar.dataset.leaving = '';
    });
    window.addEventListener('pageshow', () => delete bar.dataset.leaving);

    const importing = piece('importing');
    window.shell = {
        openSearch: () => inView().open(),
        setDockState(hasDock, isFullScreen) {
            document.documentElement.classList.toggle('has-dock', Boolean(hasDock));
            document.documentElement.classList.toggle('focus-mode', Boolean(isFullScreen));
        },
        putTheCursorIn(box) {
            liveImport.querySelector(`.piu-login input[name=${box}]`)?.focus({ preventScroll: true });
        },
        setImportPulse(isRunning) {
            if (importing) importing.hidden = !isRunning;
        }
    };
    document.addEventListener('DOMContentLoaded', () => {
        pageDock.watch();
        PIU.arrives('[data-panel=import-now]', tellTheImportItIsSeen);
    });

    for (const each of [desktop, phone]) {
        each.sayWhetherItIsOpen();
        if (each.isOpen() || each.input.value && each === inView() && isOnScreen()) each.open();
    }
})();
