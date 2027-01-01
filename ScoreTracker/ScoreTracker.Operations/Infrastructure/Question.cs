namespace ScoreTracker.Operations.Infrastructure;

internal sealed record Question(string RecordedAs, int Days, string Query)
{
    public static readonly HttpRequestOptionsKey<string> Asked = new("question");

    public static readonly Question Pages = new("h14", 14,
        "requests | summarize rows_=count(), p95=percentile(duration,95), failed=countif(toint(resultCode)>=500) by bin(timestamp,1h)");

    public static readonly Question Timeouts = new("to14", 30,
        "exceptions | where outerMessage has 'Execution Timeout Expired' | summarize rows_=sum(itemCount) by bin(timestamp,1h)");

    public static readonly Question Machine = new("m14", 14,
        "performanceCounters | where name in ('% Processor Time Normalized','Private Bytes') | summarize m=max(value) by name, bin(timestamp,1h)");

    public static readonly Question OutOfMemory = new("kindhours", 1,
        "exceptions | where type has 'OutOfMemoryException' | summarize kept=sum(itemCount) by problemId, bin(timestamp,1m)");

    public static readonly Question Servers = new("o14", 1,
        "dependencies | where type startswith 'HTTP' and target in ('piugame.com','phoenix.piugame.com','am-pass.net','discord.com') | summarize rows_=count(), bad=countif(success==false), p95=percentile(duration,95) by target, bin(timestamp,1h)");

    public static readonly Question SlowestPages = new("pages", 14,
        "requests | where name startswith 'GET /' and name !has '_blazor' and name !has '_content' and name !has '_framework' and name !has '.' and name !has 'api/' | extend page=replace_regex(replace_regex(name,'[0-9a-f]{8}-[0-9a-f-]{27}','{id}'),'/Charts/.*','/Charts/{mix}/{song}/{chart}') | summarize rows_=count(), p50=percentile(duration,50), p95=percentile(duration,95) by page | where rows_>30 | order by rows_ desc | take 40");

    public static readonly Question Api = new("api", 7,
        "requests | where url has '/api/' and name !startswith 'GET /api' | summarize rows_=count(), bad=countif(toint(resultCode)>=400), p50=percentile(duration,50), p95=percentile(duration,95) by name | order by rows_ desc | take 25");

    public static readonly Question Tools = new("tools14", 14,
        "traces | where message startswith 'ApiRequest tool ' | extend tool=extract('^ApiRequest tool ([0-9a-f-]+) ',1,message), status=toint(extract(' ([0-9]+) [0-9]+$',1,message)), took=tolong(extract(' ([0-9]+)$',1,message)) | summarize rows_=count(), bad=countif(status>=400), p95=percentile(took,95) by tool");
}
