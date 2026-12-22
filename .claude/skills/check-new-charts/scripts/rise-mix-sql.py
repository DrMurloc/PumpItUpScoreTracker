"""check-new-charts, the RISE MIX path: RISE's half-doubles on the Phoenix 2 arcade, as one SQL script.

The arcade's RISE MIX opens RISE's own charts to a player with a linked RISE account. piugame keeps no score of its
half-doubles, so PIU Scores holds them as ghost charts (GHOST-001): a player logs a score on one by hand and compares
on its leaderboard, and it counts toward nothing (GHOST-002). This takes a list of them and emits the script that gives
each its Phoenix 2 row, on the chart RISE already has (CATALOG-005): a ghost, at RISE's level, with no note count (RISE
counts holds differently) and no version (with one, the chart's History would read Removed, then Revived). It adds no
song, no other chart and no channel, and refuses RISE's own Skill Up mixes. Every check THROWs, so a bad run writes
nothing; @WhatIf = 1 runs it all and rolls back; @Undo = 1 takes the list out again.

    python -I rise-mix-sql.py <list.txt> <out.sql>

list.txt - a song and its half-doubles on each line; a line that starts with # is a comment:
    Conflict HD18, HD21
    Bamboo HD*
HD* is every half-double RISE has on the song, for a source that names songs and no levels. Write the song as PIU
Scores does; where no song has that name, capitals, spaces and punctuation don't matter. fetch-notice.py writes a
patch's list off its notice (rise-mix-<version>.txt in the state dir), and one made at a cabinet has the same form.

rise-songs-sql.py folds this section into its own script (its spec's "riseMix"), so a batch is one SQL file.

Standard library only. Chart ids are the RISE catalog's own v5 ids (tools/RiseCatalog/build.py) and row ids are v5 ids
in rise-songs-sql.py's namespace; the script works both out, so it needs no copy of the catalog here. A second run
finds everything in place and changes nothing.
"""
import os, re, sys, unicodedata, uuid

sys.stdout.reconfigure(encoding='utf-8')
RISE = '8FF3F8AA-3870-4FFB-85F6-97340E091506'
P2 = 'A9B7D3C1-52E8-4F06-9B1A-2F8C33E01948'
CATALOG_NS = uuid.uuid5(uuid.NAMESPACE_URL, 'https://piuscores.arroweclip.se/rise-catalog')
OWN_NS = uuid.uuid5(uuid.NAMESPACE_URL, 'https://piuscores.arroweclip.se/phoenix2-rise-songs')
MIN_LEVEL, MAX_LEVEL = 1, 29
LINE = re.compile(r'(?i)(.+?)[\s,]+(HD(?:\d+|\*)(?:[\s,]+HD(?:\d+|\*))*)')


def norm(s):
    s = unicodedata.normalize('NFKC', str(s)).lower()
    return ''.join(c for c in s if c.isalnum())


def q(s):
    return "N'" + str(s).replace("'", "''") + "'"


def read_list(path):
    """[(song, level)] in the list's order, each once; the level is None for every half-double RISE has on the song."""
    wanted = {}
    with open(path, encoding='utf-8-sig') as fh:
        for number, line in enumerate(fh, 1):
            line = line.strip()
            if not line or line.startswith('#'):
                continue
            m = LINE.fullmatch(line)
            if not m:
                raise SystemExit(f'line {number}: {line!r} is not a song and its half-doubles - write it like "Conflict HD18, HD21"')
            for chart in re.findall(r'\d+|\*', m.group(2)):
                level = None if chart == '*' else int(chart)
                if level is not None and not MIN_LEVEL <= level <= MAX_LEVEL:
                    raise SystemExit(f'line {number}: HD{level} is not a level from {MIN_LEVEL} to {MAX_LEVEL}')
                wanted.setdefault((m.group(1).casefold(), level), (m.group(1), level))
    if not wanted:
        raise SystemExit(f'{path} lists no half-double')
    return list(wanted.values())


def v5(namespace, name):
    """uuid5(namespace, name) as T-SQL, for a varchar expression: a SHA-1's first half, its version and variant set."""
    sha1 = f"CONVERT(char(40), HASHBYTES('SHA1', 0x{namespace.hex.upper()} + CONVERT(varbinary(400), {name})), 2)"
    return ("(SELECT CONVERT(uniqueidentifier, CONCAT(SUBSTRING([Hex], 1, 8), '-', SUBSTRING([Hex], 9, 4), '-5', SUBSTRING([Hex], 14, 3), '-', "
            "TRANSLATE(SUBSTRING([Hex], 17, 1), '0123456789ABCDEF', '89AB89AB89AB89AB'), SUBSTRING([Hex], 18, 3), '-', SUBSTRING([Hex], 21, 12))) "
            f"FROM (SELECT {sha1} AS [Hex]) v5)")


def section(wanted, undo=False):
    """The half-doubles as a script section: runs inside the caller's transaction and expects @Rise, @Phoenix2, @n and
    @msg to be declared, and @Undo where undo is on. THROWs 50030 to 50033."""
    rows = [f"({q(song)}, {q(norm(song))}, {'NULL' if level is None else level})" for song, level in wanted]
    # one INSERT takes a thousand rows of VALUES at most
    listed = '\n'.join('INSERT INTO @Listed ([Song], [Key], [Level]) VALUES\n    ' + ',\n    '.join(rows[i:i + 1000]) + ';'
                       for i in range(0, len(rows), 1000))
    catalog_id = v5(CATALOG_NS, "CONVERT(varchar(400), CONCAT(N'chart|', l.[Key], N'|HalfDouble|', h.[CatalogLevel]) COLLATE Latin1_General_100_CI_AS_SC_UTF8)")
    names = "STRING_AGG(CONVERT(nvarchar(max), CONCAT(g.[Song], N' HD', g.[Level])), N', ') WITHIN GROUP (ORDER BY g.[Song], g.[Level])"
    row_id = v5(OWN_NS, "CONCAT('chartmix|Phoenix2|', CONVERT(char(36), g.[ChartId]))")
    put_in = f"""INSERT INTO [scores].[ChartMix] ([Id], [ChartId], [MixId], [Level], [NoteCount], [AddedInVersionId], [IsGhost])
SELECT {row_id},
       g.[ChartId], @Phoenix2, g.[Level], NULL, NULL, 1
FROM @Ghosts g WHERE g.[WasThere] = 0;
SET @n = @@ROWCOUNT;

SET @msg = (SELECT {names} FROM @Ghosts g WHERE NOT EXISTS
            (SELECT 1 FROM [scores].[ChartMix] p WHERE p.[ChartId] = g.[ChartId] AND p.[MixId] = @Phoenix2 AND p.[IsGhost] = 1 AND p.[Level] = g.[Level]));
IF @msg IS NOT NULL BEGIN SET @msg = CONCAT(N'On Phoenix 2 before, as an ordinary chart or at another level than RISE has: ', @msg); THROW 50031, @msg, 1; END
SET @msg = (SELECT {names} FROM @Ghosts g WHERE 1 < (SELECT COUNT(*) FROM [scores].[ChartMix] p JOIN [scores].[Chart] c ON c.[Id] = p.[ChartId]
            WHERE p.[MixId] = @Phoenix2 AND p.[Level] = g.[Level] AND c.[SongId] = g.[SongId] AND c.[Type] = 'HalfDouble'));
IF @msg IS NOT NULL BEGIN SET @msg = CONCAT(N'Phoenix 2 would hold two half-doubles of one song at one level: ', @msg); THROW 50032, @msg, 1; END
PRINT CONCAT(@n, ' half-doubles are new ghost charts on Phoenix 2.');
"""
    take_out = f"""-- a score left on a chart Phoenix 2 no longer holds breaks its player's Download Scores
SET @msg = (SELECT {names} FROM @Ghosts g
            WHERE EXISTS (SELECT 1 FROM [scores].[PhoenixRecord] x WHERE x.[ChartId] = g.[ChartId] AND x.[MixId] = @Phoenix2)
               OR EXISTS (SELECT 1 FROM [scores].[ScoreEventJournal] x WHERE x.[ChartId] = g.[ChartId] AND x.[MixId] = @Phoenix2));
IF @msg IS NOT NULL BEGIN SET @msg = CONCAT(N'Somebody has a score on these, so nothing was taken out: ', @msg); THROW 50033, @msg, 1; END
DELETE p FROM [scores].[ChartMix] p JOIN @Ghosts g ON g.[ChartId] = p.[ChartId] WHERE p.[MixId] = @Phoenix2 AND p.[IsGhost] = 1;
PRINT CONCAT(@@ROWCOUNT, ' half-doubles are off Phoenix 2 again.');
"""
    change = f'IF @Undo = 1\nBEGIN\n{take_out}END\nELSE\nBEGIN\n{put_in}END\n' if undo else put_in
    state = "IIF(g.[WasThere] = 1, 'was there', 'new')"
    if undo:
        state = f"CASE WHEN @Undo = 0 THEN {state} WHEN g.[WasThere] = 1 THEN 'taken out' ELSE 'was not there' END"
    return f"""-- ===================================================================== RISE's half-doubles, as ghost charts
-- What is asked for: a song, its name's letters and digits alone, and a level - NULL for every half-double RISE has on it.
DECLARE @Listed TABLE ([Song] nvarchar(128) NOT NULL, [Key] nvarchar(128) NOT NULL, [Level] int NULL, [SongId] uniqueidentifier NULL);
{listed}

DECLARE @HalfDoubles TABLE ([ChartId] uniqueidentifier NOT NULL PRIMARY KEY, [SongId] uniqueidentifier NOT NULL, [Song] nvarchar(450) NOT NULL,
                            [Level] int NOT NULL, [CatalogLevel] int NOT NULL, [IsGhost] bit NOT NULL);
INSERT INTO @HalfDoubles ([ChartId], [SongId], [Song], [Level], [CatalogLevel], [IsGhost])
SELECT c.[Id], c.[SongId], s.[Name], r.[Level], c.[Level], r.[IsGhost]
FROM [scores].[Chart] c JOIN [scores].[Song] s ON s.[Id] = c.[SongId] JOIN [scores].[ChartMix] r ON r.[ChartId] = c.[Id] AND r.[MixId] = @Rise
WHERE c.[Type] = 'HalfDouble';

-- The song: the one of that name, or else the one whose half-doubles carry the ids the RISE catalog makes from the name.
-- An ordinary song comes before a Skill Up mix that shares its name.
UPDATE l SET [SongId] = f.[SongId] FROM @Listed l
CROSS APPLY (SELECT TOP 1 h.[SongId] FROM @HalfDoubles h WHERE h.[Song] = l.[Song] ORDER BY h.[IsGhost]) f;
UPDATE l SET [SongId] = f.[SongId] FROM @Listed l
CROSS APPLY (SELECT TOP 1 h.[SongId] FROM @HalfDoubles h WHERE h.[ChartId] =
                {catalog_id}
             ORDER BY h.[IsGhost]) f
WHERE l.[SongId] IS NULL;

DECLARE @Refused TABLE ([Listed] nvarchar(140) NOT NULL, [Why] nvarchar(400) NOT NULL);
INSERT INTO @Refused ([Listed], [Why])
SELECT CONCAT(l.[Song], N' HD', ISNULL(CONVERT(nvarchar(2), l.[Level]), N'*')),
       CASE WHEN l.[SongId] IS NULL THEN N'RISE has no half-double on a song of that name'
            WHEN EXISTS (SELECT 1 FROM @HalfDoubles h WHERE h.[SongId] = l.[SongId] AND h.[IsGhost] = 1) THEN N'one of RISE''s own Skill Up mixes'
            ELSE CONCAT(N'RISE has that song at ', (SELECT STRING_AGG(CONCAT(N'HD', h.[Level]), N', ') WITHIN GROUP (ORDER BY h.[Level])
                                                    FROM @HalfDoubles h WHERE h.[SongId] = l.[SongId])) END
FROM @Listed l
WHERE NOT EXISTS (SELECT 1 FROM @HalfDoubles h WHERE h.[SongId] = l.[SongId] AND h.[IsGhost] = 0 AND h.[Level] = ISNULL(l.[Level], h.[Level]));
SET @n = @@ROWCOUNT;
IF @n <> 0
BEGIN
    SELECT [Listed], [Why] FROM @Refused ORDER BY [Listed];
    SET @msg = (SELECT CONCAT(@n, N' of the half-doubles listed cannot go in, so nothing was written: ',
                              STRING_AGG(CONVERT(nvarchar(max), CONCAT([Listed], N' (', [Why], N')')), N', ') WITHIN GROUP (ORDER BY [Listed])) FROM @Refused);
    THROW 50030, @msg, 1;
END

DECLARE @Ghosts TABLE ([ChartId] uniqueidentifier NOT NULL PRIMARY KEY, [SongId] uniqueidentifier NOT NULL, [Song] nvarchar(450) NOT NULL, [Level] int NOT NULL, [WasThere] bit NOT NULL);
INSERT INTO @Ghosts ([ChartId], [SongId], [Song], [Level], [WasThere])
SELECT DISTINCT h.[ChartId], h.[SongId], h.[Song], h.[Level], IIF(EXISTS (SELECT 1 FROM [scores].[ChartMix] p WHERE p.[ChartId] = h.[ChartId] AND p.[MixId] = @Phoenix2), 1, 0)
FROM @Listed l JOIN @HalfDoubles h ON h.[SongId] = l.[SongId] AND h.[IsGhost] = 0 AND h.[Level] = ISNULL(l.[Level], h.[Level]);

{change}
SELECT g.[Song], CONCAT('HD', g.[Level]) AS HalfDouble, {state} AS State FROM @Ghosts g ORDER BY g.[Song], g.[Level];
"""


def asked(wanted):
    def count(n, what):
        return f'{n} {what}' + ('' if n == 1 else 's')
    levels = sum(level is not None for _, level in wanted)
    every = len(wanted) - levels
    return ' and '.join(([count(levels, 'half-double')] if levels else [])
                        + ([f"every half-double of {count(every, 'song')}"] if every else []))


def main():
    if len(sys.argv) != 3:
        raise SystemExit(__doc__)
    list_path, out_path = sys.argv[1], sys.argv[2]
    wanted = read_list(list_path)
    sql = f"""/*
  RISE's half-doubles on Phoenix 2, as ghost charts: {asked(wanted)}, from {os.path.basename(list_path)}.

  The arcade's RISE MIX opens these to a player with a linked RISE account. PIU Scores has each one already, on RISE.
  This gives it a Phoenix 2 row beside that: a ghost chart, at RISE's level, with no note count and no version. A
  player can log a score on one and compare on its leaderboard, and it counts toward nothing (GHOST-002). Nothing else
  is written, and no row that is there already changes.

  Run it with @WhatIf = 1 and read the list it prints, then with @WhatIf = 0, then Admin -> Clear Cache: the search finds
  them at once, and their own pages answer within the hour, or at once after a restart. Idempotent: a second run changes
  nothing. Every check THROWs, which rolls the whole script back. It needs the release that brought ghost charts; an
  older database refuses it with "Invalid column name 'IsGhost'".

  To undo it, run it with @Undo = 1 (with @WhatIf = 1 first, then 0), then Clear Cache. That takes every half-double
  listed here off Phoenix 2, and refuses once somebody has a score on one of them.
*/
SET XACT_ABORT ON;
SET NOCOUNT ON;

DECLARE @WhatIf bit = 1;             -- 1 = run everything, show the result, roll back. 0 = commit.
DECLARE @Undo bit = 0;               -- 1 = take the half-doubles listed here off Phoenix 2 again, instead of putting them on.

DECLARE @Rise uniqueidentifier = '{RISE}';
DECLARE @Phoenix2 uniqueidentifier = '{P2}';
DECLARE @n int, @msg nvarchar(2000);

BEGIN TRAN;

IF NOT EXISTS (SELECT 1 FROM [scores].[Mix] WHERE [Id] = @Rise) THROW 50000, N'No Rise mix row - this database has not had the RISE catalog applied', 1;
IF NOT EXISTS (SELECT 1 FROM [scores].[Mix] WHERE [Id] = @Phoenix2) THROW 50000, N'No Phoenix 2 mix row', 1;

{section(wanted, undo=True)}
IF @WhatIf = 1
BEGIN
    ROLLBACK;
    PRINT 'WhatIf: everything above ran and was rolled back. Set @WhatIf = 0 to commit.';
END
ELSE
BEGIN
    COMMIT;
    PRINT 'Committed. Now Admin -> Clear Cache. Chart pages follow within the hour, or at once after a restart.';
    IF @Undo = 0 PRINT 'To undo it while nobody has a score on one, run this again with @Undo = 1.';
END
"""
    with open(out_path, 'w', encoding='utf-8-sig', newline='\r\n') as fh:
        fh.write(sql)
    print(f'{asked(wanted)} -> {out_path}')
    print('Run it with @WhatIf = 1, read the list it prints, then with @WhatIf = 0, then Admin -> Clear Cache.')
    print('To undo it: the same file with @Undo = 1, then Clear Cache. It refuses once somebody has a score on one of them.')


if __name__ == '__main__':
    main()
