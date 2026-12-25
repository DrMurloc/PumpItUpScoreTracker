window.askAll = ({ songs, destinations, ownCommunities, questions, within }) => {
    const search = siteSearch.over({
        songs: JSON.parse(songs), destinations: JSON.parse(destinations), ownCommunities, levels: { s: 22, d: 23 }
    });
    const codeOf = chart => chart.code.replace('coop', 'c');
    const say = {
        page: row => ({ kind: 'page', id: row.id, ...(row.signIn ? { signIn: true } : {}) }),
        folder: row => ({ kind: 'folder', code: row.code }),
        community: row => ({ kind: 'community', name: row.name }),
        person: row => ({ kind: 'player', name: row.name }),
        song: row => {
            const { charts, more } = search.balls(row, 4);
            const without = row.without ? { without: row.without } : {};
            return { kind: 'song', name: row.name, opens: codeOf(row.chart ?? charts[0]), balls: charts.map(codeOf), more, ...without };
        }
    };
    const sayRow = row => say[row.kind](row);
    const fastestOf = (typed, people) => {
        let fastest = Infinity;
        for (let tries = 0; tries < 10 || (fastest >= within && tries < 500); tries++) {
            const start = performance.now();
            search.ask(typed, people);
            fastest = Math.min(fastest, performance.now() - start);
        }
        return fastest;
    };
    return questions.map(({ typed, people }) => {
        const answer = search.ask(typed, people);
        const saidOf = kind => answer.sections.filter(section => (section.kind === 'people') === (kind === 'people'));
        return {
            milliseconds: within ? fastestOf(typed, people) : 0,
            answer: JSON.stringify({
                switchTo: answer.mixes.map(mix => mix.name),
                enter: answer.answer && sayRow(answer.answer),
                closest: answer.isClosest,
                nothing: answer.isNothing,
                sections: saidOf('found').map(({ kind, rows, all }) => ({
                    head: kind, rows: rows.map(sayRow), ...(all ? { seeAll: { n: all.count, to: all.to } } : {})
                })),
                players: saidOf('people').flatMap(({ rows }) => rows.map(row => row.name))
            })
        };
    });
};
