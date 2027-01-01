using ScoreTracker.Operations.Domain;

namespace ScoreTracker.Operations.Infrastructure;

internal sealed record Question(string RecordedAs, int Days, string Query)
{
    public const int MostNobodyKnows = 200;
    public const int MostOfACause = 10;

    public static readonly HttpRequestOptionsKey<string> Asked = new("question");

    private const string FromTheServer = "client_Type!='Browser'";

    private const string WhatWasRefused =
        "let pages=toscalar(requests | where toint(resultCode) between (200 .. 299) | summarize make_set(tolower(extract('^[A-Z]+ /([^/ ]*)',1,name)))); " +
        "requests | where toint(resultCode) between (400 .. 599) and toint(resultCode)!=499 | extend k=case(" +
        "name has 'StepChart/Payload','steps', " +
        "name matches regex @'\\.[a-z0-9]{10}\\.(js|css)','oldfile', " +
        "name has 'Mix/Set','mixset', " +
        "url has '/api/' and name !contains ' /',tostring(split(name,' [')[0]), " +
        "name matches regex @'(?i)(apple-touch|favicon|traffic-advice)','', " +
        "name matches regex @'(?i)(\\.env|appsettings|config\\.|\\.aspx|\\.axd|wp-|\\.php|/ipfs/|graphql|env\\.js|hangfire|\\.git)','doors', " +
        "resultCode=='404' and name matches regex '^[A-Z]+ /' and not(set_has_element(pages,tolower(extract('^[A-Z]+ /([^/ ]*)',1,name)))),'doors', " +
        "'') | where k!='' ";

    private static readonly string TheMostFrequentErrors =
        "let logged=exceptions | where tostring(customDimensions.CategoryName) !startswith 'MassTransit' " +
        $"| extend itskind=extract('([^.]*)$',1,type), place=extract(' at (.*)',1,problemId) | extend cause=case({string.Join(", ", KnownCause.All.Select(known => $"{FitOf(known)}, '{known.Cause}'"))}, '') " +
        "| extend problemId=strcat(problemId,'\\n',hash(replace_regex(replace_regex(extract(@'^[^\\r\\n]*',0,outerMessage),'[0-9a-fA-F]{8}-[0-9a-fA-F-]{27}','{id}'),'[0-9]+','#'))); " +
        "let most=logged | summarize lately=countif(timestamp>ago(14d)) by cause, problemId | sort by cause asc, lately desc, problemId asc | extend at=row_number(1,cause!=prev(cause)) " +
        $"| where at<=iff(cause=='',{MostNobodyKnows},{MostOfACause}) | project problemId; ";

    public static readonly Question Pages = new("h14", 15,
        "requests | summarize rows_=count(), p95=percentile(duration,95), failed=countif(toint(resultCode)>=500) by bin(timestamp,1h)");

    public static readonly Question Timeouts = new("to14", 30,
        $"exceptions | where {FromTheServer} and type in ('System.ComponentModel.Win32Exception','Microsoft.Data.SqlClient.SqlException') and outerMessage startswith 'Execution Timeout Expired' | summarize rows_=sum(itemCount) by bin(timestamp,1h)");

    public static readonly Question Machine = new("m14", 14,
        "performanceCounters | where name in ('% Processor Time Normalized','Private Bytes') | summarize m=max(value) by name, bin(timestamp,1h)");

    public static readonly Question OutOfMemory = new("kindhours", 1,
        $"exceptions | where {FromTheServer} and type=='System.OutOfMemoryException' | summarize kept=sum(itemCount) by problemId=type, bin(timestamp,1m)");

    public static readonly Question Servers = new("o14", 1,
        $"dependencies | where {FromTheServer} and type startswith 'HTTP' and target in ('piugame.com','phoenix.piugame.com','am-pass.net','discord.com') | summarize rows_=count(), bad=countif(success==false), p95=percentile(duration,95) by target, bin(timestamp,1h)");

    public static readonly Question SlowestPages = new("pages", 14,
        "requests | where name startswith 'GET /' and name !has '_blazor' and name !has '_content' and name !has '_framework' and name !has '.' and name !has 'api/' | extend page=replace_regex(replace_regex(name,'[0-9a-f]{8}-[0-9a-f-]{27}','{id}'),'/Charts/.*','/Charts/{mix}/{song}/{chart}') | summarize rows_=count(), p50=percentile(duration,50), p95=percentile(duration,95) by page | where rows_>30 | order by rows_ desc | take 40");

    public static readonly Question Api = new("api", 7,
        "requests | where url has '/api/' and name !contains ' /' | summarize rows_=count(), bad=countif(toint(resultCode)>=400), p50=percentile(duration,50), p95=percentile(duration,95) by name | top 500 by rows_");

    public static readonly Question Tools = new("tools14", 14,
        "traces | where message startswith 'ApiRequest tool ' | extend tool=extract('^ApiRequest tool ([0-9a-f-]+) ',1,message), status=toint(extract(' ([0-9]+) [0-9]+$',1,message)), took=tolong(extract(' ([0-9]+)$',1,message)) | summarize rows_=count(), bad=countif(status>=400), p95=percentile(took,95) by tool | top 500 by rows_");

    public static readonly Question Errors = new("allkinds", 30,
        TheMostFrequentErrors + "logged | where problemId in (most) | extend msg=substring(outerMessage,0,260), cat=tostring(customDimensions.CategoryName) | summarize arg_min(timestamp,msg,cat) by problemId, type");

    public static readonly Question ErrorHours = new("kindhours", 30,
        TheMostFrequentErrors + "logged | where problemId in (most) | summarize kept=count() by problemId, bin(timestamp,1h) | union (logged | where problemId !in (most) | summarize kept=count() by problemId=cause, bin(timestamp,1h))");

    public static readonly Question RefusedHours = new("reqhours", 30, WhatWasRefused + "| summarize kept=count() by k, bin(timestamp,1h) | top 100000 by kept");

    public static readonly Question RefusedFrom = new("from", 14, WhatWasRefused + "| summarize kept=count() by k, country=client_CountryOrRegion | top 5000 by kept");

    public static readonly Question RefusedCallers = new("callers", 7,
        "traces | where message startswith 'ApiRequest ' | extend status=toint(extract(' ([0-9]+) [0-9]+$',1,message)), k=tostring(split(operation_Name,' [')[0]), caller=extract('^ApiRequest (tool [0-9a-f-]+|[a-z]+) ',1,message) | where status between (400 .. 499) and k !contains ' /' | summarize kept=count() by k, caller | top 5000 by kept");

    private static string FitOf(KnownCause known)
    {
        string?[] all =
        [
            known.Kinds.Length == 0 ? null : $"itskind in ({string.Join(',', known.Kinds.Select(kind => $"'{kind}'"))})", AnyOf("outerMessage startswith", known.Begins), AnyOf("place contains", known.Places)
        ];
        return string.Join(" and ", all.OfType<string>());

        static string? AnyOf(string fits, IReadOnlyList<string> words) => words.Count == 0 ? null : $"({string.Join(" or ", words.Select(each => $"{fits} \"{each}\""))})";
    }
}
