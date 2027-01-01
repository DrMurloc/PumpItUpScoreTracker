window.siteSearch = (() => {
    const WHOLE = 0;
    const START = 1;
    const START_OF_A_WORD = 2;
    const ANY_ORDER = 3;
    const INSIDE_A_WORD = 4;
    const NO_MATCH = 9;

    const KOREAN_ENDINGS = 'ᄀ ᄁ ᄀᄉ ᄂ ᄂᄌ ᄂᄒ ᄃ ᄅ ᄅᄀ ᄅᄆ ᄅᄇ ᄅᄉ ᄅᄐ ᄅᄑ ᄅᄒ ᄆ ᄇ ᄇᄉ ᄉ ᄊ ᄋ ᄌ ᄎ ᄏ ᄐ ᄑ ᄒ'.split(' ');
    const JAPANESE_OR_CHINESE = /[\u30a1-\u30fa\u3400-\u9fff]/;
    const ENDS_IN_A_LEVEL = /(?:^|\s)(hd|sp|dp|[sdc])\s?(\d{1,2})$/i;

    const SIDES = { s: 's', sp: 's', d: 'd', dp: 'd', hd: 'd', coop: 'c' };
    const TYPES = { s: 'Single', sp: 'SinglePerformance', d: 'Double', dp: 'DoublePerformance', hd: 'HalfDouble', coop: 'CoOp' };

    const COUNTRIES_THE_SITE_NAMES_ITS_OWN_WAY = {
        'United States of America': { code: 'US', words: ['usa', 'us'] },
        Korea: { code: 'KR', words: ['한국'] },
        'Republic of South Africa': { code: 'ZA' },
        'Czech Republic': { code: 'CZ' },
        Hongkong: { code: 'HK' },
        Myanmar: { code: 'MM' }
    };

    const alphabetical = new Intl.Collator('en');

    function plain(character) {
        const code = character.codePointAt(0);
        if (code > 0x11a7 && code < 0x11c3) return KOREAN_ENDINGS[code - 0x11a8];
        if (code > 0x3040 && code < 0x3097) return String.fromCharCode(code + 96);
        return character.toLowerCase();
    }

    function fold(text) {
        const startsAWord = [];
        let letters = '';
        let start = true;
        for (const character of text.replace(/œ/gi, 'oe').replace(/æ/gi, 'ae').normalize('NFKD')) {
            if (!/[\p{L}\p{N}]/u.test(character)) {
                start ||= !/\p{M}/u.test(character);
                continue;
            }
            for (const letter of plain(character)) {
                letters += letter;
                startsAWord.push(start);
                start = false;
            }
        }
        return { letters, startsAWord, asTyped: text.trim().toLowerCase() };
    }

    function read(text) {
        const { letters, asTyped } = fold(text);
        return {
            letters,
            asTyped,
            words: text.trim().split(/\s+/).map(word => fold(word).letters),
            enoughInsideAWord: JAPANESE_OR_CHINESE.test(letters) ? 2 : 3
        };
    }

    function find(letters, name) {
        let best = NO_MATCH;
        for (let at = name.letters.indexOf(letters); at >= 0; at = name.letters.indexOf(letters, at + 1)) {
            if (name.startsAWord[at]) return at === 0 ? START : START_OF_A_WORD;
            best = INSIDE_A_WORD;
        }
        return best;
    }

    function matchSigns(typed, name) {
        if (!typed.asTyped || !name.asTyped.includes(typed.asTyped)) return NO_MATCH;
        return typed.asTyped === name.asTyped ? WHOLE : INSIDE_A_WORD;
    }

    function match(typed, name) {
        if (!typed.letters) return matchSigns(typed, name);
        if (typed.letters === name.letters) return WHOLE;
        const found = find(typed.letters, name);
        if (found < INSIDE_A_WORD) return found;
        const words = typed.words.filter(Boolean);
        if (words.length > 1 && words.every(word => find(word, name) <= START_OF_A_WORD)) return ANY_ORDER;
        return typed.letters.length >= typed.enoughInsideAWord ? found : NO_MATCH;
    }

    const best = (typed, names) => Math.min(NO_MATCH, ...names.map(name => match(typed, name)));
    const isOneOf = (typed, names) => Boolean(typed.letters) && names.some(name => name.letters === typed.letters);
    const isStartOfOne = (typed, names) => {
        const found = best(typed, names);
        return found <= START ? found : NO_MATCH;
    };

    const countedRows = [[], [], []];

    function lettersOff(typed, name) {
        const length = typed.letters.length;
        const most = length > 6 ? 2 : 1;
        const width = Math.min(name.letters.length, length + 2);
        if (length < 4 || length - width > most) return NO_MATCH;
        let [beforeLast, last, current] = countedRows;
        for (let column = 0; column <= width; column++) last[column] = column;
        let leastBefore = 0;
        for (let row = 1; row <= length; row++) {
            const letter = typed.letters[row - 1];
            let least = row;
            current[0] = row;
            for (let column = 1; column <= width; column++) {
                const other = name.letters[column - 1];
                let off = Math.min(last[column], current[column - 1]) + 1;
                off = Math.min(off, last[column - 1] + (letter === other ? 0 : 1));
                const isSwapped = row > 1 && column > 1
                    && letter === name.letters[column - 2] && typed.letters[row - 2] === other;
                if (isSwapped) off = Math.min(off, beforeLast[column - 2] + 1);
                current[column] = off;
                least = Math.min(least, off);
            }
            if (least > most && leastBefore > most) return NO_MATCH;
            leastBefore = least;
            [beforeLast, last, current] = [last, current, beforeLast];
        }
        const ends = [length - 1, length, length + 1].map(end => Math.min(end, width));
        if (width === name.letters.length) ends.push(width);
        const off = Math.min(...ends.map(end => last[end]));
        return off <= most ? off : NO_MATCH;
    }

    const matches = (entries, matchOf) =>
        entries.map(entry => ({ entry, match: matchOf(entry) })).filter(found => found.match < NO_MATCH);

    function readSong(song) {
        const [, , inView, name] = song.to.split('/');
        const charts = song.charts.split(' ').map(chart => {
            const isGhost = chart.startsWith('~');
            const [code, address = code, glow, home] = chart.slice(isGhost ? 1 : 0).split(':');
            const [mix, difficulty = address] = (home ?? inView).split('/');
            const [, type, level] = /^([a-z]+)(\d+)$/.exec(code);
            return {
                code, type, side: SIDES[type], level: Number(level), isGhost, glow,
                shown: address.replaceAll('-', ' '), to: `/Charts/${mix}/${name}/${difficulty}`
            };
        });
        return {
            row: { ...song, kind: 'song', charts },
            names: [song.name, song.korean].filter(Boolean).map(fold)
        };
    }

    function readPage(page) {
        const english = page.english ?? page;
        const words = [...new Set([...english.words, ...page.words])];
        const oldNames = page.oldNames ?? [];
        return {
            row: { ...page, kind: 'page' },
            names: [page.name, english.name].map(fold),
            oldNames: oldNames.map(name => ({ word: name, ...fold(name) })),
            fullName: page.under ? fold(`${page.under} ${english.name}`) : null,
            words: words.map(word => ({ word, ...fold(word) })),
            englishWords: english.words.filter(word => word.length > 4).map(fold),
            everything: fold([page.name, english.name, page.under, english.line, page.line, ...oldNames, ...words].join(' '))
        };
    }

    function readFolders(folders, tierListWords, types) {
        return folders.flatMap(({ side, to, levels, name, words, english }) => levels.map(level => {
            const code = `${side}${level}`;
            const codes = types.filter(type => SIDES[type] === side).map(type => `${type}${level}`);
            const at = text => text.replace('{0}', level);
            return {
                row: { kind: 'folder', code, side, level, name: at(name), to: at(to) },
                englishName: fold(at(english.name)),
                starts: [code, ...codes, at(name), ...words.map(word => `${word} ${level}`)].map(fold),
                exact: [
                    ...tierListWords.map(word => `${word} ${code}`), `${code} tier`, `${code} tier list`,
                    ...english.words.map(word => `${word} ${level}`)
                ].map(fold)
            };
        }));
    }

    function readCommunities(everybodys, own, language) {
        const regions = new Map();
        const english = new Intl.DisplayNames(['en'], { type: 'region' });
        const theirs = language.startsWith('en') ? null : new Intl.DisplayNames([language], { type: 'region' });
        const alphabet = [...'ABCDEFGHIJKLMNOPQRSTUVWXYZ'];
        if (theirs) {
            for (const code of alphabet.flatMap(first => alphabet.map(second => first + second))) {
                if (!regions.has(english.of(code))) regions.set(english.of(code), code);
            }
        }
        return [...new Set([...own, ...everybodys])].map(name => {
            const known = COUNTRIES_THE_SITE_NAMES_ITS_OWN_WAY[name];
            const code = known?.code ?? regions.get(name);
            return {
                row: { kind: 'community', name, to: `/Community/Leaderboard?CommunityName=${encodeURIComponent(name)}` },
                isOwn: own.includes(name),
                names: [name, theirs && code ? theirs.of(code) : ''].filter(Boolean).map(fold),
                words: (known?.words ?? []).map(fold)
            };
        });
    }

    function matchPage(typed, page) {
        let found = { match: best(typed, page.names) };
        if (found.match > ANY_ORDER && page.fullName) {
            found.match = Math.min(found.match, Math.max(ANY_ORDER, match(typed, page.fullName)));
        }
        for (const name of page.oldNames) {
            const its = match(typed, name);
            if (its < found.match) found = { match: its, word: name.word };
        }
        for (const word of page.words) {
            const itself = word.letters === typed.letters ? START : NO_MATCH;
            const its = typed.letters.length > 2 && word.letters.startsWith(typed.letters) ? START_OF_A_WORD : NO_MATCH;
            const match = Math.min(itself, its);
            if (match < found.match) found = { match, word: word.word };
        }
        const startsAWordOfIt = word => word.length > 1 && find(word, page.everything) <= START_OF_A_WORD;
        if (found.match > ANY_ORDER && typed.words.length > 1 && typed.words.every(startsAWordOfIt)) {
            found.match = ANY_ORDER;
        }
        return found;
    }

    function over({ songs, destinations, ownCommunities = [], levels = {} }) {
        const allSongs = songs.map(readSong);
        const allDifficulties = [...new Map(allSongs.flatMap(({ row }) => row.charts).map(chart => [chart.shown, chart])).values()];
        const allTypes = [...new Set(allDifficulties.map(chart => chart.type))];
        const allPages = destinations.pages.map(readPage);
        const allFolders = readFolders(destinations.folders, destinations.tierListWords, allTypes);
        const allCommunities = readCommunities(destinations.communities, ownCommunities, destinations.language);
        const allMixes = destinations.mixes.map(mix => ({
            row: { ...mix, kind: 'mix' },
            name: fold(mix.name),
            words: mix.words.map(fold)
        }));

        const levelsAway = (side, level) => Math.abs(level - (levels[side] ?? 0));

        function pagesFor(typed) {
            return allPages
                .map((entry, order) => ({ entry, order, ...matchPage(typed, entry) }))
                .filter(found => found.match < NO_MATCH)
                .sort((a, b) => a.match - b.match
                    || Number(Boolean(b.entry.row.inMenu)) - Number(Boolean(a.entry.row.inMenu))
                    || Number(Boolean(a.entry.row.under)) - Number(Boolean(b.entry.row.under))
                    || a.order - b.order);
        }

        function foldersFor(text, typed) {
            if (/^\d{1,2}$/.test(text)) {
                return allFolders.filter(({ row }) => row.side !== 'c' && row.level === Number(text))
                    .map(entry => ({ entry, match: START }));
            }
            if (/^co-?\s?op$/i.test(text)) {
                return allFolders.filter(({ row }) => row.side === 'c').map(entry => ({ entry, match: WHOLE }));
            }
            const nearest = ({ row }) => row.side === 'c' ? 0 : levelsAway(row.side, row.level);
            return matches(allFolders, folder => Math.min(
                match(typed, folder.englishName),
                isStartOfOne(typed, folder.starts),
                isOneOf(typed, folder.exact) ? WHOLE : NO_MATCH))
                .filter(found => found.match <= START_OF_A_WORD)
                .sort((a, b) => a.match - b.match || nearest(a.entry) - nearest(b.entry) || a.entry.row.level - b.entry.row.level);
        }

        function readLevel(text) {
            const ending = ENDS_IN_A_LEVEL.exec(text);
            const type = ending?.[1].toLowerCase();
            if (!ending || type.length > 1 && !allTypes.includes(type)) return null;
            const level = Number(ending[2]);
            return {
                rest: text.slice(0, ending.index).trim(),
                called: `${type}${level}`.toUpperCase(),
                isIt: chart => chart.level === level && (type.length > 1 ? chart.type : chart.side) === type
            };
        }

        const chartAt = (level, { row }) => level && row.charts.find(level.isIt);

        const bestThenShortestName = (a, b) => a.match - b.match
            || a.entry.row.name.length - b.entry.row.name.length
            || alphabetical.compare(a.entry.row.name, b.entry.row.name);

        function songsByDifficulty(text) {
            const words = text.toLowerCase().split(/\s+/);
            const found = words.flatMap((_, at) => {
                const name = words.slice(0, at).join(' ');
                const difficulty = words.slice(at).join(' ');
                const isCalledSo = /^\d+$/.test(difficulty)
                    ? chart => !name && String(chart.level).includes(difficulty)
                    : chart => ` ${chart.shown}`.includes(` ${difficulty}`);
                if (!allDifficulties.some(isCalledSo)) return [];
                const typed = read(name);
                return matches(allSongs, song => name ? best(typed, song.names) : ANY_ORDER)
                    .map(({ entry, match }) => ({ entry, match: Math.max(match, ANY_ORDER), chart: entry.row.charts.find(isCalledSo) }))
                    .filter(({ chart }) => chart);
            });
            return found.sort(bestThenShortestName);
        }

        function songsFor(typed, level) {
            if (!typed) {
                return allSongs.filter(song => chartAt(level, song)).map(entry => ({ entry, match: ANY_ORDER }));
            }
            const found = matches(allSongs, song => best(typed, song.names)).sort(bestThenShortestName);
            const having = found.filter(({ entry }) => chartAt(level, entry));
            if (having.length === 0) return found;
            const lacking = found.filter(({ entry }) => !chartAt(level, entry))
                .map(song => ({ ...song, match: Math.max(song.match + 1, START_OF_A_WORD) }));
            return [...having, ...lacking];
        }

        function communitiesFor(typed, pages) {
            const shown = new Set(pages.map(({ entry }) => entry.row.to));
            return matches(allCommunities.filter(({ row }) => !shown.has(row.to)), community =>
                isOneOf(typed, community.words) ? WHOLE : best(typed, community.names))
                .filter(found => found.match <= ANY_ORDER)
                .sort((a, b) => a.match - b.match || Number(b.entry.isOwn) - Number(a.entry.isOwn));
        }

        function closestSongs(typed) {
            return matches(allSongs, song => lettersOff(typed, song.names[0]))
                .sort((a, b) => a.match - b.match || a.entry.row.name.length - b.entry.row.name.length)
                .slice(0, 3);
        }

        function closestPages(typed) {
            return matches(allPages, page => Math.min(...[...page.names, ...page.oldNames, ...page.englishWords].map(name => lettersOff(typed, name))))
                .sort((a, b) => a.match - b.match
                    || Number(Boolean(b.entry.row.inMenu)) - Number(Boolean(a.entry.row.inMenu)))
                .slice(0, 3);
        }

        function allOnCharts(rest, level, found) {
            const listed = found.map(({ entry }) => entry.row.charts.filter(chart => !chart.isGhost));
            if (!rest) {
                const charts = listed.map(each => each.find(level.isIt)).filter(Boolean);
                if (charts.length === 0 || !found.every(({ entry }) => chartAt(level, entry))) return null;
                const types = [...new Set(charts.map(chart => TYPES[chart.type]))].join(',');
                return { count: charts.length, to: `/Charts?Type=${types}&LevelMin=${charts[0].level}&LevelMax=${charts[0].level}` };
            }
            const count = listed.filter(charts => charts.length > 0).length;
            const findsThemAll = found.every(({ entry }) => entry.row.name.toLowerCase().includes(rest.toLowerCase()));
            return count > 5 && findsThemAll ? { count, to: `/Charts?Song=${encodeURIComponent(rest)}` } : null;
        }

        function songsAndDifficultiesFor(text, rest, level) {
            if (!text) return [];
            const found = songsFor(rest && read(rest), level);
            const shown = new Set(found.map(({ entry }) => entry));
            for (const song of songsByDifficulty(text)) {
                if (!shown.has(song.entry)) found.push(song);
                shown.add(song.entry);
            }
            return level ? found : found.sort((a, b) => a.match - b.match);
        }

        function ask(text, people) {
            const wanted = text.trim();
            const typed = read(wanted);
            const level = readLevel(wanted);
            const rest = level ? level.rest : wanted;

            let pages = pagesFor(typed);
            const folders = foldersFor(wanted, typed);
            let songsFound = folders.length > 0 ? songsFor(rest && read(rest), level) : songsAndDifficultiesFor(wanted, rest, level);
            const all = songsFound.length > 0 ? allOnCharts(rest, level, songsFound) : null;
            const communities = communitiesFor(typed, pages);
            const mixes = allMixes.filter(mix => match(typed, mix.name) <= START || isOneOf(typed, mix.words));

            const nobody = people !== undefined && !people?.length;
            const foundNothing = [pages, folders, songsFound, communities].every(list => list.length === 0);
            if (foundNothing && nobody) {
                songsFound = closestSongs(read(rest));
                pages = closestPages(typed);
            }
            const isClosest = foundNothing && songsFound.length + pages.length > 0;

            const standsAlone = ({ entry }) => entry.row.inMenu || !entry.row.under;
            const candidates = isClosest ? [] : [
                ...folders, ...pages.filter(standsAlone), ...songsFound, ...communities, ...pages.filter(page => !standsAlone(page))
            ].filter(found => found.match <= ANY_ORDER);
            const answer = candidates.reduce((first, next) => !first || next.match < first.match ? next : first, null);
            const person = foundNothing && !isClosest && mixes.length === 0 ? people?.[0] : null;

            const dress = ({ entry, word, chart: called }) => {
                if (entry.row.kind === 'page') return { ...entry.row, word };
                if (entry.row.kind !== 'song') return entry.row;
                const chart = called ?? chartAt(level, entry) ?? null;
                return { ...entry.row, chart, without: level && rest && !chart ? level.called : null };
            };
            const section = (kind, found, most, more = null) => {
                const isWeak = !isClosest && found[0]?.match > ANY_ORDER;
                const rows = found.filter(each => each !== answer).slice(0, isWeak ? Math.min(2, most) : most).map(dress);
                return { kind, rows, all: more, isWeak };
            };
            const sections = [
                section('folders', folders, folders.length > 1 && /^co|^\d/i.test(wanted) ? 3 : 2),
                section('pages', pages, 3),
                section('songs', songsFound, 4, isClosest ? null : all),
                section('communities', communities, 2)
            ].filter(({ rows }) => rows.length > 0);
            const others = (people ?? []).filter(each => each !== person).slice(0, 3).map(each => ({ ...each, kind: 'person' }));

            return {
                mixes: mixes.map(({ row }) => row),
                answer: answer ? dress(answer) : person ? { ...person, kind: 'person' } : null,
                sections: [
                    ...sections.filter(({ isWeak }) => !isWeak),
                    ...sections.filter(({ isWeak }) => isWeak),
                    ...(others.length > 0 ? [{ kind: 'people', rows: others, all: null }] : [])
                ].map(({ kind, rows, all: more }) => ({ kind, rows, all: more })),
                isClosest,
                isNothing: foundNothing && nobody && !isClosest && mixes.length === 0
            };
        }

        function balls(song, room) {
            if (song.charts.length <= room) return { charts: song.charts, more: 0 };
            const away = chart => {
                if (chart === song.chart) return -1;
                if (song.chart) return Math.abs(chart.level - song.chart.level) + (chart.side === song.chart.side ? 0 : 0.5);
                return chart.side === 'c' ? 1 : levelsAway(chart.side, chart.level);
            };
            const nearest = [...song.charts].sort((a, b) => away(a) - away(b)).slice(0, room - 1);
            return { charts: song.charts.filter(chart => nearest.includes(chart)), more: song.charts.length - nearest.length };
        }

        const rows = entries => entries.map(({ row }) => row);
        return { ask, balls, pages: rows(allPages), folders: rows(allFolders), communities: rows(allCommunities) };
    }

    return { over };
})();
