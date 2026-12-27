/* What the pull request's checks found: the state of each job, and each failed test with what it says. The pipeline can be read without signing in.
   bash tools/ComponentLibrary/node.sh tools/ComponentLibrary/pipeline.js <pull request number> [part of a job's name] [letters of each message, 700 without it]
   bash tools/ComponentLibrary/node.sh tools/ComponentLibrary/pipeline.js --who <part of a test's name> [how many builds]      which of the last builds had that test failing, on any branch */
const API = 'https://dev.azure.com/joneccker/2a5b9abc-024b-4e79-8eb4-33f51bbba280/_apis/build/builds', [what, part = '', letters = '700'] = process.argv.slice(2);
const read = async (url, type = 'application/json') => { const answer = await fetch(url, { headers: { Accept: type } }); if (!answer.ok) throw new Error(`${answer.status} for ${url}`); return type === 'text/plain' ? answer.text() : answer.json(); };
const linesOf = async record => (await read(record.log.url, 'text/plain')).split(/\r?\n/).map(line => line.replace(/^\d{4}-\d\d-\d\dT[\d:.]+Z ?/, ''));
const recordsOf = async id => (await read(`${API}/${id}/timeline?api-version=7.1`)).records;
const failed = records => records.filter(r => r.type === 'Task' && r.result === 'failed' && r.log && !r.name.startsWith('Publish'));
const FAILED = /^\s*Failed ScoreTracker\.\S/, NEXT = /^\s*(Failed|Passed|Skipped) ScoreTracker|^(Failed|Passed)!|^Test Run/;

(async () => {
  if (what === '--who') {
    for (const b of (await read(`${API}?$top=${letters === "700" ? 40 : letters}&queryOrder=queueTimeDescending&api-version=7.1`)).value.filter(b => b.result === 'failed')) {
      const found = []; for (const record of failed(await recordsOf(b.id))) found.push(...(await linesOf(record)).filter(line => FAILED.test(line) && line.includes(part)));
      if (found.length) console.log(b.id, b.finishTime.slice(0, 16), b.sourceBranch.replace('refs/', ''), found.map(line => line.trim().slice(0, 200)).join('\n   '));
    }
    return;
  }
  const [build] = (await read(`${API}?branchName=refs/pull/${what}/merge&$top=1&queryOrder=queueTimeDescending&api-version=7.1`)).value; if (!build) { console.log('No build for that pull request.'); return; }
  const records = await recordsOf(build.id), byId = new Map(records.map(r => [r.id, r])), jobOf = r => { while (r && r.type !== 'Job') r = byId.get(r.parentId); return r; };
  console.log(`build ${build.id}, ${build.status}, ${build.result ?? 'not over yet'}`);
  for (const r of records.filter(r => r.type === 'Job').sort((a, b) => a.name.localeCompare(b.name))) console.log(`  ${(r.result ?? r.state).padEnd(11)} ${r.name}`);
  for (const record of failed(records)) {
    const job = jobOf(record).name; if (!job.toLowerCase().includes(part.toLowerCase())) continue;
    const lines = await linesOf(record); console.log(`\n== ${job}: ${record.name}`);
    if (!lines.some(line => FAILED.test(line))) console.log(lines.filter(line => /error/i.test(line)).slice(0, 12).join('\n'));
    for (let at = 0; at < lines.length; at++) {
      if (!FAILED.test(lines[at])) continue;
      console.log(`\n-- ${lines[at].trim().slice(0, 260)}`); const says = [];
      while (++at < lines.length && !NEXT.test(lines[at]) && !/Stack Trace:|Aria snapshot:/.test(lines[at])) if (lines[at].trim() && !/^\[xUnit/.test(lines[at])) says.push(lines[at]);
      const where = []; for (let on = at; on < lines.length && !NEXT.test(lines[on]); on++) { const hit = /(\w+\.cs):line (\d+)/.exec(lines[on]); if (hit && !/AssertionsBase|Connection|Frame\.cs/.test(hit[1])) where.push(`${hit[1]}:${hit[2]}`); }
      console.log(says.join('\n').slice(0, +letters)); if (where.length) console.log(`   at ${where[0]}`); at--;
    }
  }
})();
