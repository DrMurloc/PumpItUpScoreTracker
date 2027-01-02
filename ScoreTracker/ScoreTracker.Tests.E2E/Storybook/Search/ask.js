window.askAll = ({ songs, destinations, elsewhere, ownCommunities, questions }) => {
    const search = siteSearch.over({
        songs: JSON.parse(songs), destinations: JSON.parse(destinations), ownCommunities, levels: { s: 22, d: 23 }
    });
    const rest = search.learn(JSON.parse(elsewhere));
    const codeOf = chart => chart.code.replace('coop', 'c');
    const say = {
        page: row => ({ kind: 'page', id: row.id, ...(row.signIn ? { signIn: true } : {}) }),
        folder: row => ({ kind: 'folder', code: row.code }),
        community: row => ({ kind: 'community', name: row.name }),
        person: row => ({ kind: 'player', name: row.name }),
        other: row => ({ kind: 'other', name: row.name, on: `${row.mix}, ${row.year}`, opens: row.page, ...(row.by ? { by: row.by } : {}) }),
        'song-artist': row => ({ kind: 'song-artist', name: row.name, songs: row.made, opens: row.to, ...(row.word ? { as: row.word } : {}) }),
        'step-artist': row => ({ kind: 'step-artist', name: row.name, charts: row.made, opens: row.to }),
        'mix-page': row => ({ kind: 'mix', name: row.name, opens: row.to }),
        song: row => {
            const { charts, more } = search.balls(row, 4);
            const without = row.without ? { without: row.without } : {};
            return { kind: 'song', name: row.name, opens: row.chart ? codeOf(row.chart) : row.page, balls: charts.map(codeOf), more, ...without };
        }
    };
    const sayRow = row => say[row.kind](row);
    return questions.map(({ typed, people }) => {
        const answer = search.ask(typed, people, rest);
        const saidOf = kind => answer.sections.filter(section => (section.kind === 'people') === (kind === 'people'));
        return {
            answer: JSON.stringify({
                switchTo: answer.mixes.map(mix => mix.name),
                enter: answer.answer && sayRow(answer.answer),
                closest: answer.isClosest,
                nothing: answer.isNothing,
                ...(answer.isNowhereHere ? { nowhereHere: true } : {}),
                sections: saidOf('found').map(({ kind, rows, all }) => ({
                    head: kind, rows: rows.map(sayRow), ...(all ? { seeAll: { n: all.count, to: all.to } } : {})
                })),
                players: saidOf('people').flatMap(({ rows }) => rows.map(row => row.name))
            })
        };
    });
};
