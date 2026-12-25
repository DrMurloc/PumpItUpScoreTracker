(() => {
    const bar = document.querySelector('[data-panel=bar]');
    if (!bar) return;

    const PAUSE_BEFORE_ASKING_FOR_PEOPLE = 250;
    const BALLS_IN_A_ROW = 4;
    const BALLS_BESIDE_A_MISSING_LEVEL = 2;
    const LONGEST_WAIT_FOR_A_FILE = 10_000;
    const PAGES_WHEN_NOTHING_IS_FOUND = 4;
    const NONE = -1;
    const TIER_LISTS = 'tier-lists';
    const FEWEST_RECENT_PAGES = 2;
    const FOLDER = /^[sdc]\d+$/;
    const FOLDER_ADDRESS = /^\/TierLists\/(Single|Double|CoOp)\/(\d+)\/?$/i;
    const HANGUL = /[ㄱ-힣ᄀ-ᇿ]/;
    const KEY_OF_AN_UNFINISHED_LETTER = 229;

    const isKorean = document.documentElement.lang === 'ko';
    const isNarrow = matchMedia('(max-width: 1359.98px)');
    const piece = (name, within = bar) => within.querySelector(`[data-panel=${name}]`);
    const facts = JSON.parse(piece('answers').dataset.known);
    const part = (row, name) => row.querySelector(`[data-part=${name}]`);
    const say = (text, ...holes) => holes.reduce((said, hole, at) => said.replace(`{${at}}`, () => hole), text);
    const isUnfinished = event => event.isComposing || event.keyCode === KEY_OF_AN_UNFINISHED_LETTER;
    const leavesTheSite = address => !address.startsWith('/');

    const recents = recentPages.of(facts.viewer);
    const here = {};

    function arriveAt(id) {
        const kind = FOLDER.test(id) ? 'folders' : 'pages';
        here[kind] = id;
        recents.keep(kind, id);
    }

    function followTheFolders(step) {
        const original = history[step];
        history[step] = function (...how) {
            original.apply(this, how);
            arriveAtTheFolder();
        };
    }

    function arriveAtTheFolder() {
        const [, side, level] = FOLDER_ADDRESS.exec(location.pathname) ?? [];
        if (side) arriveAt(`${side[0].toLowerCase()}${Number(level)}`);
    }

    const arrivedAt = piece('answers').dataset.here;
    if (arrivedAt) arriveAt(arrivedAt.toLowerCase());
    if (facts.hasFolders) {
        for (const step of ['pushState', 'replaceState']) followTheFolders(step);
        window.addEventListener('popstate', arriveAtTheFolder);
    }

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

    const pictures = JSON.parse(document.querySelector('template[data-empty=ball]').dataset.pictures);

    function drawBall({ type, level, name, to }) {
        const ball = empty('ball');
        const picture = part(ball, 'picture');
        const chip = part(ball, 'chip');
        chip.textContent = name;
        if (to) ball.href = to;
        const showChip = () => {
            picture.remove();
            chip.hidden = false;
        };
        if (!pictures[type]) {
            showChip();
            return ball;
        }
        chip.hidden = true;
        picture.alt = name;
        picture.addEventListener('error', showChip, { once: true });
        picture.src = say(pictures[type], level);
        return ball;
    }

    const ballOfChart = chart => drawBall({
        type: chart.shown === chart.code ? chart.type : null, level: chart.level, name: chart.shown.toUpperCase(), to: chart.to
    });

    const idOf = row => row.kind === 'community' ? `community:${row.name}` : row.id;

    const draw = {
        mix(mix) {
            const here = encodeURIComponent(location.pathname + location.search);
            return leadTo(empty(`mix-${mix.id}`), `/Mix/Set?mix=${mix.id}&redirectUrl=${here}`);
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
            part(row, 'ball').replaceWith(...drawBall({ type: `folder-${folder.side}`, level: folder.level, name: folder.code.toUpperCase() }).childNodes);
            fill(row, 'name', folder.name);
            row.dataset.id = TIER_LISTS;
            return leadTo(row, folder.to);
        },
        song(song, isAnswer, typed, index) {
            const row = empty('song');
            const { charts, more } = index.balls(song, song.without && isNarrow.matches ? BALLS_BESIDE_A_MISSING_LEVEL : BALLS_IN_A_ROW);
            part(row, 'jacket').src = song.picture;
            fill(row, 'name', song.name);
            fill(row, 'korean', (isKorean || HANGUL.test(typed)) && song.korean);
            fill(row, 'without', song.without && say(part(row, 'without').dataset.text, song.without));
            fill(row, 'more', more > 0 && `+${more}`);
            part(row, 'balls').prepend(...charts.map(ballOfChart));
            row.dataset.wanted = charts.indexOf(song.chart);
            return leadTo(row, (song.chart ?? charts[0]).to);
        },
        community(community) {
            const row = empty('community');
            fill(row, 'name', community.name);
            row.dataset.id = idOf(community);
            return leadTo(row, community.to);
        },
        person(person) {
            const row = empty('person');
            const name = part(row, 'name');
            part(row, 'face').src = person.picture;
            fill(row, 'name', person.name);
            fill(row, 'tag', person.tag);
            for (const mark of ['you', 'rival', 'community']) if (mark !== person.mark) part(row, mark).remove();
            if (person.flag) {
                name.classList.add('sh-flag');
                name.style.setProperty('--flag', `url(${JSON.stringify(person.flag)})`);
            }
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
            part(row, 'balls').append(...folders.map(({ side, level, code, to }) =>
                drawBall({ type: `folder-${side}`, level, name: code.toUpperCase(), to })));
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

    async function askForPeople(name, signal) {
        const answer = await fetch(facts.people, { method: 'POST', body: new URLSearchParams({ name }), signal });
        if (!answer.ok) throw new Error(`${facts.people} answered ${answer.status}`);
        return answer.json();
    }

    function searchIn({ box, answers, menu, mostRecent }) {
        const input = box.querySelector('input');
        const list = piece('list', answers);
        const recent = piece('recent', answers);
        const found = piece('found', answers);
        const start = piece('start', answers);
        const nothing = piece('nothing', answers);
        const tryThis = piece('try', answers);
        const emptyTheBox = piece('empty', box);

        let index = null;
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

        const text = () => input.value.trim();
        const ballsOf = row => [...row?.querySelectorAll('.sh-ball') ?? []];
        const isOfFolders = row => 'folders' in row.dataset;
        const linkOf = row => part(row, 'link') ?? ballsOf(row)[0];

        function mark(at, atBall = NONE, isPointedAt = false) {
            marked = at;
            ball = atBall;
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

        function countRows() {
            drawings += 1;
            mark(NONE);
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
            section.append(...found.map(row => draw[row.kind](row, false, typed, index)));
            if (kind !== 'songs') return section;
            if (all) Object.assign(part(section, 'all'), { href: all.to, textContent: say(part(section, 'all').dataset.text, all.count) });
            else part(section, 'all').remove();
            return section;
        }

        function drawWhyNobodyIsThere() {
            if (people) return [];
            const section = empty('people');
            section.append(empty(people === null ? 'offline' : 'wait'));
            return [section];
        }

        function show() {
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

            const { mixes, answer, sections, isClosest, isNothing } = index.ask(typed, people);
            const top = answer && draw[answer.kind](answer, true, typed, index);
            top?.setAttribute('data-answer', '');
            found.replaceChildren(...mixes.map(mix => draw.mix(mix)), ...(top ? [top] : []),
                ...sections.map(section => drawSection(section, typed)), ...drawWhyNobodyIsThere());
            const nobodyKnows = isNothing && people !== null;
            showStart(nobodyKnows ? PAGES_WHEN_NOTHING_IS_FOUND : 0);
            if (isClosest || nobodyKnows) {
                const [before, after] = nothing.dataset.text.split('{0}');
                const name = document.createElement('b');
                name.textContent = typed;
                nothing.replaceChildren(before, name, isClosest ? `${after} ${nothing.dataset.closest}` : after);
                nothing.hidden = false;
            }
            return mixes.length;
        }

        function redraw(keepsTheMark) {
            const kept = [marked, ball];
            const at = show();
            countRows();
            mark(...keepsTheMark ? kept : [at]);
            light(Boolean(text()));
        }

        function take(row = rows[marked]) {
            (ball === NONE ? linkOf(row) : ballsOf(row)[ball]).click();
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
                redraw(true);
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
            lookForPeople();
            redraw(false);
        }

        function write(words) {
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
                    else takesTheFirst = isWaiting;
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
        answers.addEventListener('pointermove', event => {
            const row = event.pointerType === 'mouse' && event.target.closest('[role=option]');
            if (row && row !== rows[marked]) mark(rows.indexOf(row), NONE, true);
        });
        answers.addEventListener('click', event => {
            const row = event.target.closest('[role=option]');
            if (event.target.closest('[data-part=clear]')) forgetEverything();
            else if (event.target.closest('[data-part=forget]')) forget(row);
            else if (row && !event.target.closest('a')) linkOf(row).click();
        });
        emptyTheBox.addEventListener('click', () => {
            write('');
            input.focus();
        });
        piece('level', answers).addEventListener('click', event => {
            write(event.currentTarget.textContent.trim());
            input.focus();
        });

        return { input, write, isEmpty: () => !input.value };
    }

    const box = piece('box');
    const panel = piece('panel');
    const menuButton = piece('menu');
    const isAtLeast = width => matchMedia(`(min-width: ${width}px)`).matches;
    const search = searchIn({
        box, answers: piece('answers'), menu: piece('pages'),
        mostRecent: { pages: () => 5, folders: () => isAtLeast(1360) ? 7 : isAtLeast(1060) ? 6 : 5 }
    });

    const isOnScreen = () => bar.getClientRects().length > 0;
    const isOpen = () => panel.matches(':popover-open');

    function setOpen(isIt) {
        menuButton.setAttribute('aria-expanded', String(isIt));
        search.input.setAttribute('aria-expanded', String(isIt));
    }

    function open() {
        if (!isOpen()) {
            for (const float of bar.querySelectorAll('.piu-float:popover-open')) float.hidePopover();
            panel.showPopover();
            search.write(search.input.value);
        }
        search.input.focus({ preventScroll: true });
    }

    function close() {
        if (!isOpen()) return;
        panel.hidePopover();
        search.input.blur();
        search.write('');
    }

    function onEscape() {
        if (!isOpen()) return false;
        if (search.isEmpty()) close();
        else {
            search.write('');
            search.input.focus();
        }
        return true;
    }

    const isTextBox = at => at.isContentEditable || at.matches('input, textarea, select');

    document.addEventListener('keydown', event => {
        if (event.defaultPrevented || isUnfinished(event) || !isOnScreen()) return;
        const withControl = event.ctrlKey || event.metaKey;
        if (withControl && !event.altKey && !event.shiftKey && event.key.toLowerCase() === 'k') {
            event.preventDefault();
            if (isOpen()) close();
            else open();
        } else if (event.key === '/' && !withControl && !event.altKey && !isTextBox(event.target)) {
            event.preventDefault();
            open();
        } else if (event.key === 'Escape' && onEscape()) event.preventDefault();
    });

    panel.addEventListener('toggle', event => setOpen(event.newState === 'open'));
    menuButton.addEventListener('click', event => {
        event.preventDefault();
        if (isOpen()) close();
        else open();
    });
    search.input.addEventListener('focus', open);
    search.input.addEventListener('input', open);
    box.addEventListener('click', event => {
        if (!event.target.closest('button, .piu-float')) open();
    });
    document.addEventListener('pointerdown', event => {
        if (!event.target.closest('[data-panel=panel], [data-panel=box], [data-panel=menu]')) close();
    }, true);
    bar.addEventListener('beforetoggle', event => {
        if (event.target !== panel && event.newState === 'open') close();
    }, true);
    matchMedia('(min-width: 960px)').addEventListener('change', close);

    const opensAnotherPage = link => link.origin === location.origin && !link.hasAttribute('download')
        && ['', '_self', '_top'].includes(link.target)
        && !(link.hash && link.pathname + link.search === location.pathname + location.search);

    window.addEventListener('click', event => {
        const link = event.target.closest?.('a[href]');
        if (!link || event.defaultPrevented || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return;
        if (bar.contains(link)) close();
        if (opensAnotherPage(link)) bar.dataset.leaving = '';
    });
    window.addEventListener('pageshow', () => delete bar.dataset.leaving);

    const importing = piece('importing');
    const { openSearch, setImportPulse } = shell;
    shell.openSearch = () => isOnScreen() ? open() : openSearch();
    shell.setImportPulse = isRunning => {
        setImportPulse(isRunning);
        if (importing) importing.hidden = !isRunning;
    };

    setOpen(isOpen());
    if (isOpen()) search.write(search.input.value);
    if (isOpen() || search.input.value && isOnScreen()) open();
})();
