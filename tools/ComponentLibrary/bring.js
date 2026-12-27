/* Brings a stylesheet of the mock into the library: the same rules, without the comments.
   bash tools/ComponentLibrary/node.sh tools/ComponentLibrary/bring.js press.css [another worktree]
   Then add it to LibraryFiles, in the order the mock loads them. It says which colors the file still names: those get a token in Palettes. */
const fs = require('fs'), path = require('path'), where = require('./where'), [name, tree = where.repo] = process.argv.slice(2), lib = path.join(where.epic(), 'mock/lib');
const from = path.join(lib, name), to = path.join(tree, 'ScoreTracker/ScoreTracker.Components/wwwroot', name);
/* the colors that stood in the mock's own styles, and the token each one has now */
const TOKENS = [[/--fg:#fff;--bg-over:#DB2F2F;--bg-press:#A51515/g, '--fg:var(--danger-ink);--bg-over:var(--danger-over);--bg-press:var(--danger-press)'], [/--fg:#2B1D00;--bg-over:#FFD468;--bg-press:#FFE5A3/g, '--fg:var(--warn-ink);--bg-over:var(--warn-over);--bg-press:var(--warn-press)'], [/(color-mix\(in srgb,var\(--mix-primary\) \d+%),#fff\)/g, '$1,var(--white))']];
/* two rules that reached every link and heading of a page. In the library they reach its own. And a bubble glows when its component says so, which knows its mix: no stylesheet asks for one (LIB-001) */
const OWN = [['[data-mix]{--glows:initial}[data-mix=phoenix2],.piu-bubble[data-glows]{--glows: }\n', ''], ['filter:var(--glows) drop-shadow(', 'filter:drop-shadow('], [':where(a:not([class])){', ':where([class*="piu-"] a:not([class])){'], [':where(h1,h2,h3,[tabindex="-1"]):focus{outline:0}', ':where([class*="piu-"] :is(h1,h2,h3),[class*="piu-"][tabindex="-1"],[class*="piu-"] [tabindex="-1"]):focus{outline:0}'],
  /* in Safari's engine a grid that's aligned by its baseline keeps its old widths when words change in place, as Blazor changes them, or when a font comes late: a row of facts broke in two for nothing */
  ['.piu-factrows{display:grid;grid-template-columns:fit-content(45%) minmax(0,1fr);align-items:baseline;', '.piu-factrows{display:grid;grid-template-columns:fit-content(45%) minmax(0,1fr);align-items:start;'],
  ['.piu-sectionhead[data-numbered]>.titles{grid-template-columns:auto minmax(0,1fr);column-gap:.5rem;align-items:baseline}', '.piu-sectionhead[data-numbered]>.titles{display:flex;flex-wrap:wrap;align-items:baseline;column-gap:.5rem}\n.piu-sectionhead[data-numbered]:not(:has(>.end>.piu-link))>.titles>.line{flex:1 1 0}'],
  /* what a play earned stood on a subgrid by its baseline, and there the list itself kept its old height as well: now both cells are the list's own */
  ['ul.piu-earned[data-words]{display:grid;grid-template-columns:fit-content(min(5.5rem,34%)) minmax(0,1fr);gap:0 .75rem;', 'ul.piu-earned[data-words]{display:grid;grid-template-columns:fit-content(calc(min(5.5rem,34%) + .75rem)) minmax(0,1fr);gap:0;'],
  ['ul.piu-earned[data-words]>li{display:grid;grid-template-columns:subgrid;grid-column:1/-1;align-items:baseline;padding:.4375rem 0;border-top:1px solid var(--line)}', 'ul.piu-earned[data-words]>li{display:contents}\nul.piu-earned[data-words]>li>*{padding-block:.4375rem;border-top:1px solid var(--line)}'],
  ['ul.piu-earned[data-words]>li:first-child{border-top:0}', 'ul.piu-earned[data-words]>li:first-child>*{border-top:0}'], ['ul.piu-earned[data-words] .mark{white-space:normal;line-height:1.2}', 'ul.piu-earned[data-words] .mark{white-space:normal;line-height:1.2;padding:calc(.4375rem + .1rem) .75rem .4375rem 0}'],
  /* "+3" on its grey was under 4.5 to 1. What a play earned opens in a Popover, which keeps its own classes. And a picture that stands alone, in a tile too, is a GameArt here, never the mock's x-grade */
  ['background:var(--fill-3);color:var(--mix-ink-muted)}\n/* the icon stands on the line', 'background:var(--fill-3);color:var(--ink-on-tint)}\n/* the icon stands on the line'], ['.piu-earned-all>.in{', '.piu-pop>.in:has(>.piu-earned[data-words]){'], ['button.piu-earned[aria-expanded=true]{', 'button.piu-earned:is([aria-expanded=true],[data-opened]){'],
  /* a gem and a name that's a button have a class of the library's only inside its parts */
  [/(^|[}\n])\.gem(?=[\[{>])/g, '$1:where([class*="piu-"]) .gem'], [/(^|[}\n])button\.name\{/g, '$1:where([class*="piu-"]) button.name{'],
  /* a jacket that doesn't come stays in the page, marked, so a card and a tile without one look as if they never had it */
  [':has(>.art)', ':has(>.art:not([data-lost]))'],
  /* the box behind your score is a Popover, which keeps its own classes */
  ['.piu-standing>.in{gap:0}', '.piu-standing{display:grid}'], ['.piu-standing>.in[data-flush]{', '.piu-pop>.in[data-flush]:has(>.piu-standing){'],
  /* and so does the panel of folders. Its arrow is an Icon's picture, without a class of its own */
  ['.piu-folders[data-sheet]', '.piu-pop[data-sheet] .piu-folders'], ['.piu-folderpicker>.piu-folders[data-inline]', '.piu-folderpicker>.piu-pop[data-inline]'], ['.piu-folderpicker .now>.chev{', '.piu-folderpicker .now>.piu-icon{'], ['[data-opened])>.chev{', '[data-opened])>.piu-icon{'],
  ['.piu-next>.all{', '.piu-next>.piu-link{'],
  /* a setting's name was such a grid as well. And a chip that's a link is on when it's the page you're on */
  ['.piu-setting>.words>.name{display:grid;grid-template-columns:minmax(min-content,max-content) minmax(0,1fr);align-items:baseline;gap:.5rem}', '.piu-setting>.words>.name{display:flex;align-items:baseline;gap:.5rem}\n.piu-setting>.words>.name>:is(b,label){flex:0 1 auto;min-width:min-content}\n.piu-setting>.words>.name>.said{flex:1 0 auto}'],
  ['.piu-setting[data-saved]>.words>.name{grid-template-columns:minmax(min-content,max-content) minmax(min-content,1fr)}\n', ''],
  ['.piu-chip[data-tick][data-tick]:has(:checked)', '.piu-chip[data-tick][data-tick]:is(:has(:checked),[aria-current])'], ['.piu-chip[data-tick]:active:not(:has(:disabled))', '.piu-chip[data-tick]:active:not(:has(:disabled),[aria-disabled=true])'], ['.piu-chip[data-zero]:not(:has(:checked))', '.piu-chip[data-zero]:not(:has(:checked),[aria-current])'],
  /* a list that shows its picked one's picture has the pictures in its box, behind the select, so each can fail like any other and its words stand in */
  ['.piu-box[data-select]>.piu-select[data-shows=picture]{background:no-repeat .75rem 50%/auto 1.75rem}\n', '.piu-box[data-select]>.pics{position:absolute;inset-inline-start:.75rem;display:flex;align-items:center;pointer-events:none}\n'],
  ['.piu-select[data-shows=picture][style*=background-image]{color:transparent}.piu-select[data-shows=picture][style*=background-image]>button>selectedcontent{opacity:0}.piu-select[data-shows=picture] option{', '.piu-box:has(>.pics>:not([hidden]))>.piu-select{color:transparent}.piu-box:has(>.pics>:not([hidden]))>.piu-select>button>selectedcontent{opacity:0}.piu-box:has(>.pics)>.piu-select option{'],
  ['@media(forced-colors:active){.piu-box[data-select]>.piu-select[data-shows=picture]{background-image:none!important;color:FieldText}}', '@media(forced-colors:active){.piu-box[data-select]>.pics{display:none}.piu-box:has(>.pics)>.piu-select>button>selectedcontent{opacity:1}}'],
  /* the slider says itself that its script is there: nothing is written on a page without one. And every level's bubble is drawn in the handle, one of them shown, so none is made while it's pulled */
  [/\[data-piu-range\] \.piu-range /g, '.piu-range[data-scripted] '], ['.piu-range[data-bubbles] .hand>.piu-bubble{', '.piu-range[data-bubbles] .hand>:not([hidden]){display:contents}\n.piu-range[data-bubbles] .hand .piu-bubble{'],
  /* a mix's logo is a GameArt here, as wide as its number says. Its button has every logo in it, one of them shown */
  ['.piu-mix .logo>img{display:block;height:1.375rem;width:auto;max-width:100%;object-fit:contain}', '.piu-mix .logo>.piu-art{--art:1.375rem;display:block;max-width:100%}\n.piu-mix [data-of][hidden],.piu-mix>.piu-menu>[aria-checked=false]>[data-check]{display:none}'], ['.piu-mix>.pill>.logo>img{height:1.25rem}', '.piu-mix>.pill>.logo>.piu-art{--art:1.25rem}'],
  /* a list drawn open on a page of the storybook lights its button as an open one does */
  ['.piu-mix>:is(.open,.pill)[aria-expanded=true]>.chev{', '.piu-mix>:is(.open,.pill):is([aria-expanded=true],[data-opened])>.chev{'], ['.piu-mix>.open:is(:focus-visible,[aria-expanded=true])', '.piu-mix>.open:is(:focus-visible,[aria-expanded=true],[data-opened])'], ['.piu-mix>.pill[aria-expanded=true]{', '.piu-mix>.pill:is([aria-expanded=true],[data-opened]){'],
  /* a Button keeps its own class, so the form for deleting a lot finds its button where it stands */
  [/\.piu-danger \.go\{/g, '.piu-danger>.foot>.piu-btn{'],
  /* a page without the bottom menu has no height for it: the save bar stands where the dock does */
  [/var\(--menu-h\)/g, 'var(--menu-h,min(3.25rem,18vw))'],
  /* with an address for each folder the two arrows are links */
  [/\.piu-folderpicker>\.in>button/g, '.piu-folderpicker>.in>:is(button,a)'],
  /* a card's "?" is a HelpTip, whose button keeps its own class. The way to its numbers comes last in that box, a row of its grid */
  ['>.title .ask{', '>.title [data-how]{'], ['.piu-help .turn{display:flex;width:max-content;margin-top:.625rem}', '.piu-help>.pad>.turn{display:flex;width:max-content;margin-top:.25rem}\n.piu-help>.pad>.turn:first-child{margin-top:.625rem}'], ['.piu-help .how{display:block}.piu-help .how:not(:last-child){margin-bottom:.125rem}\n', ''],
  ['.piu-stat .n>:is(.piu-grade,.piu-plate){height:.95em}', '.piu-stat .n>.piu-art{--art:.95em}'], ['.piu-stat .n:has(>:is(.piu-grade,.piu-plate)){', '.piu-stat .n:has(>.piu-art){']];
/* what the library has beside the mock's rules: To Do's blue, which the mock keeps with the charts, and the waiting mark in exactly the icon's room, so a button keeps its width */
const ADDED = {
  /* only a closing takes part in the transition of display. Shown again in the moment its closing has ended, Chrome has no box for it otherwise, and the script takes it for shut */
  'base.css': ['dialog.piu-dialog[open]{transition:opacity var(--base),translate var(--base) var(--ease)}', 'dialog.piu-dialog[open]::backdrop{transition:opacity var(--base)}', '[popover].piu-float:popover-open{transition:opacity var(--fast),scale var(--fast) var(--ease)}'],
  /* a picture that doesn't come: game.js marks it, and what the component drew right behind it takes its place. Its room is a number the component knows, the height times --wide, so nothing around it moves, neither when it comes nor when it doesn't */
  'game.css': ['img[data-lost],:not(img[data-lost])+[data-instead]{display:none!important}'],
  'scores.css': [':is(img.piu-grade,.piu-grade[data-instead]){width:calc(var(--g,var(--art,1.125rem)) * var(--wide,1.531));object-fit:contain}', ':is(img.piu-plate,.piu-plate[data-instead]){width:calc(var(--p,var(--art,1.125rem)) * var(--wide,2));object-fit:contain}', '.piu-score .piu-plate{max-width:var(--w)}', '.piu-grade[data-instead]{text-align:center}', '.piu-plate[data-instead]{height:var(--p,var(--art,1.125rem));line-height:var(--p,var(--art,1.125rem));text-align:center}',
    ':is(img.piu-art,.piu-art[data-instead]){width:calc(var(--art) * var(--wide,1.5));min-width:0;object-fit:contain}', '.piu-art[data-instead][data-kind=mix]{font-size:max(.6875rem,calc(var(--art)*.45))}', /* "Pass SSS+" on two lines, as the game's own picture has it */ '.piu-art[data-instead][data-kind=command]{display:inline-grid;align-content:center;font-size:max(.6875rem,calc(var(--art)*.4));line-height:.9;white-space:normal}',
    '.piu-score>.n[data-ended] .piu-art{--art:calc(max(var(--type-dense),calc(var(--n)*.72))*1.25);vertical-align:calc(var(--art)*-.2)}', '.piu-score>.n[data-ended] .piu-art[data-instead]{contain:layout;height:var(--art);margin-inline-end:calc(var(--art)*.2);font-size:max(.6875rem,calc(var(--art)*.4));line-height:.9;vertical-align:calc(var(--art)*-.2)}', '.piu-stat .n>.piu-art[data-instead]{font-size:1em;line-height:.95}',
    /* a grade that isn't reached yet is faint as a picture, and as a word it has to be read */ '.piu-art[data-words][data-off]{opacity:.55}',
    /* and on the ground it has while it's pressed or open, "+3" is under 4.5 again */ 'button.piu-earned:is(:hover,:active,[aria-expanded=true],[data-opened])>.more{color:var(--mix-ink)}'],
  'charts.css': [':is(img.piu-bubble,.piu-bubble[data-instead]){width:calc(var(--bubble,1.75rem) * var(--wide,1.212));object-fit:contain}', '.piu-bubble[data-instead]{display:grid}', '.piu-bubble[data-none]>b{font-size:max(.6875rem,calc(var(--bubble,1.75rem)*.46))}',
    /* the box behind your score stands beside it in the card, whose line pins and quiets everything but buttons */ '.piu-chart>.over>.line>.piu-float{position:fixed;pointer-events:auto}'],

  /* in a tile the tile says what the bar says */
  'layout.css': ['.piu-stat>.under>.piu-progress>.line{position:absolute;width:1px;height:1px;overflow:hidden;clip-path:inset(50%)}'],
  'press.css': ['.piu-btn:not([data-bare])>.piu-pad{margin-inline:-.1875rem .0625rem}', '.piu-btn[data-size=small]:not([data-bare])>.piu-pad{margin-inline:-.25rem 0}', '.piu-btn[data-size=large]:not([data-bare])>.piu-pad{margin-inline:-.0625rem .1875rem}', '.piu-todo{--pressed:var(--todo)}',
    /* a script only sets attributes and puts things behind what Blazor drew. So the check, the word that it's done and the waiting mark come last in the page and stand first by their order */
    ':is(.piu-btn,.piu-iconbtn)>:is([data-tick],[data-pad]){order:-1}', '.piu-btn[data-worded]>.label:not([data-said]){display:none}', '.piu-btn[data-worded]>[data-end]{order:1}',
    ':is(.piu-btn,.piu-iconbtn)[data-working]>.piu-icon:not([data-end]){display:none}', '.piu-confirm>.ask:not([data-failed]) .again,.piu-confirm>.ask[data-failed] .yes{display:none}',
    /* the count on a tab that isn't the open one, on the grey of a panel */ '.piu-tabs>:not([aria-current],[aria-selected=true],:hover)>.piu-count{color:var(--ink-on-tint)}'],
  /* a grey tile stands in a tile's frame, which has a hand under a mouse: nothing in a shape can be pressed */
  'feedback.css': ['.piu-loading>.shapes{pointer-events:none}', /* whoever asks is larger than on a page: the size is written on the picture itself */ '.piu-landing>.from>:is(.piu-monogram,.piu-face){--face:4.5rem!important}', /* the main button says it waits: the words stand beside its own, which Blazor drew, and only one of the two shows */ '.piu-btn[data-kind=primary]:has(>[data-line-mark])>:not([data-line-mark]),.piu-btn:not([data-kind=primary])>[data-line-mark]{display:none}'],
  /* a flag that doesn't come keeps its room: a name with a line under it is as high as its flag */
  'players.css': ['.piu-player>.flag[data-lost]{display:block!important;visibility:hidden}', /* facts in an opened row lie side by side, like the columns that went. In the box FactRows measures itself by they had no width */ '.piu-board>.row>.more>.piu-factsbox{display:contents}', '.piu-board>.row>.more .fact{grid-template-columns:none;align-items:start}', /* a dimmed board: who went down has to be read */ '.piu-boardbox:is([data-load=refreshing],[data-load=replacing]) .piu-delta:not([data-way=up]){color:var(--ink-on-tint)}'],
  /* the game's files of the gems have a wide empty margin, so the gem itself comes out as high as the stone that stood for it in the mock */
  'progress.css': [':where([class*="piu-"]) img.gem{scale:1.45}', /* a title's own color is a little light for 16 pixels, and a step you didn't look for has to be read while its square steps back */ '.piu-ladder[data-rare] .name{color:color-mix(in srgb,var(--rare) 78%,var(--mix-ink))}',
    '.piu-ladder .step[data-off]:not([aria-pressed=true]){--edge:var(--line);opacity:1;color:var(--mix-ink-muted)}', '.piu-ladder .step[data-off]:not([aria-pressed=true],:hover,:active){background:none}', '.piu-ladder .step[data-off]:not([aria-pressed=true])>:not(.n,.piu-hide){opacity:.28}', '.piu-ladder .step[data-off]:not([aria-pressed=true])>.n{opacity:.75}'],
  'folders.css': ['.piu-pop>.in>.piu-folders{display:grid;gap:.5rem;min-width:0}', /* a type that isn't picked, on the grey of the panel */ '.piu-folders .types>label:not(:has(:checked),:hover,:active){color:var(--ink-on-tint)}'],
  'choices.css': ['.piu-check>.text>i{font-style:normal;font-weight:500;color:var(--mix-ink-muted)}',
    /* an answer with an address is a link: a finger's room around it, and one that's off steps back as the others do */
    'a.piu-chip::after{content:"";position:absolute;inset:-7px -3px}', '.piu-seg[data-size=small]>a::after{content:"";position:absolute;inset:-6px 0}', '.piu-chip[aria-disabled=true]:not([data-stays]){opacity:.42}', '.piu-seg>a[aria-disabled=true]{opacity:.4}', ':is(.piu-chip,.piu-seg>a)[aria-disabled=true]{cursor:default}', '@media(hover:hover){.piu-chip[aria-current]:hover{border-color:var(--mix-primary)}}',
    /* a set that's off keeps its name as dark as it was: the chips say it */
    '.piu-field.piu-choices[data-off]>.label{color:var(--mix-ink)}',
    /* the last one was pressed: the line that says it stays takes the note's place, and is there from the start for a screen reader */
    '.piu-choices>.stays{position:absolute;margin:0;font-size:var(--type-note);line-height:1.45;color:var(--mix-ink-muted)}', '.piu-choices[data-staying]>.stays{position:static}', '.piu-choices:not([data-staying])>.stays>span,.piu-choices[data-staying]>.help{display:none}',
    /* Saved goes after two seconds by itself. Its room stays */
    '.piu-setting[data-live][data-saved=saved] .said{animation:piu-leave .01s 2s forwards}', '@media(prefers-reduced-motion:no-preference){.piu-setting[data-live][data-saved=saved] .said{animation:piu-said var(--fast) var(--ease),piu-leave var(--fast) 2s forwards}}',
    /* the part that was open, while the next one is on its way */
    ':is(.piu-tabs,.piu-tabline)~[role=tabpanel][data-load=replacing]{opacity:.6;transition:opacity var(--base) .15s}'],
  /* a picture in a row is a bubble or a GameArt here, and as wide as its number says */
  'fields.css': [/* a number in a sentence with no Field around it says itself what's wrong */ '.piu-innumber~.wrong{flex:1 1 100%;display:flex;gap:.375rem;font-size:var(--type-note);line-height:1.45;color:var(--danger)}', '.piu-innumber~.wrong>.piu-icon{width:1rem;height:1rem;margin-top:.0625rem}',
    /* what else a form can hold beside two boxes of half its width takes the whole of it */ '.piu-stack:has(>.piu-field[data-width=half])>:where(.piu-check,.piu-seg,.piu-why,.piu-setting){grid-column:1/-1}', '.piu-box[data-select]>.chev{display:flex}', ':is(.piu-select,.piu-options) .pic{display:inline-flex;flex:none}', ':is(.piu-select,.piu-options) .pic>.piu-bubble{--bubble:1.375rem;height:var(--bubble)}', ':is(.piu-select,.piu-options) .pic>.piu-art{height:var(--art)}', ':is(.piu-select,.piu-options) .pic>.piu-art:not([data-kind=flag]){--art:1.375rem}'],
  'pickers.css': ['.piu-mix .chev{display:flex}',
    /* the picture the script puts there, from the reader's own file, stands in front of what the page drew */ '.piu-drop .pic[data-given]>:not([data-mine]){display:none}',
    /* "choose one" in a box that's off or waits is no link: at half its strength its color can't be read */ '.piu-drop:is([data-off],:has(>.box>.file-in[data-waits])) .say u{color:inherit}',
    /* the save bar's question stands in the dialog the link was pressed in */ '.piu-dialog>.piu-savebar{margin:.75rem}',
    /* a file needs the line */ '.piu-drop:has(>.box>.file-in[data-waits]) :is(.pic,.words,.acts){opacity:.55}', '.piu-drop:has(>.box>.file-in[data-waits]) .file-in{cursor:default}',
    /* the list itself scrolls, not the box around it: a keyboard moves through a list it knows, and axe asks for that. It reaches the edges as the box did */
    '.piu-picker .hits:popover-open,.piu-picker[data-open=sheet] .hits{display:flex;flex-direction:column;overflow:hidden}', '.piu-picker .hits>.list{min-height:0;margin:-.375rem;padding:.375rem;overflow:auto;overscroll-behavior:contain}', '.piu-picker[data-open=sheet] .hits>.list{margin-inline:-.5rem;padding-inline:.5rem}',
    /* without the line no answer can come. The words are on the page from the start, and stand in the list's place for as long as it's down */
    '.piu-picker .none[data-line-down]{display:none;padding-bottom:.75rem}', '[data-offline] .piu-picker .hits>:is(.none,.list){display:none}', '[data-offline] .piu-picker .hits>.none[data-line-down]{display:block}'],
  'chartlists.css': ['.piu-columnpicker .foot:has(>[data-says]:empty){display:none}'],
  'overlays.css': [/* a row that copies
 brings the check for its menu's button, which shows it in place of its own picture */ '.piu-menu .piu-icon[data-tick]{display:none}', ':is(.piu-btn,.piu-iconbtn):not([data-done])>[data-tick],:is(.piu-btn,.piu-iconbtn)[data-done]>.piu-icon:not([data-tick],[data-end]){display:none}',
    '.piu-help .sum>[data-instead]{grid-row:1;--art:calc(var(--u)*1.5)}', /* what waits in a slot goes when its piece is there */ '[data-slot]:has(>[data-for])>:not([data-for]){display:none}', /* a song's name of one long word, in the title of a box on a phone */ '.piu-pop>.head>.titles{grid-template-columns:minmax(0,1fr)}', '.piu-pop>.head>.titles>b{overflow-wrap:break-word}'],
  /* the page of Tag says that the dot of a live one moves, and the mock's rule for it doesn't. And the pages of a waiting pager are still read */
  'lists.css': ['.piu-pager[aria-busy=true]>:not([aria-current]){opacity:.74}', '@media(prefers-reduced-motion:no-preference){.piu-tag[data-live]>.dot{animation:piu-skel 1.8s ease-in-out infinite}}'] };
/* Stack bar and Spread graph come with the page that needs them, and their styles with them: take a line out of here then */
const LATER = { 'graphs.css': css => css.replace(/\/\* -+ a crowd: rows with a scale[\s\S]*?(?=\/\* with hardly any room)/, '').replace(/\/\* upright, the marks of its key[\s\S]*?(?=\/\* -+ the card)/, '').replace(/\/\* -+ parts of a whole[\s\S]*$/, '')
  .replace(/:is\(\.piu-graph,\.piu-graphcard,\.piu-stackbar\)/g, ':is(.piu-graph,.piu-graphcard)').replace(/:is\(\.col,\.row,\.group\)/g, ':is(.col,.row)').replace(/:is\(\.row,\.group\)/g, '.row').replace(':is(.row>.tracks,.group>.track)', '.row>.tracks').split('\n')
  .filter(line => !/^ *\.piu-graph\[data-long\].*(\.groups|\.group>)|data-kind=spread|has\(>\[data-lies\]\)|\.mark>\.one\{|\[data-look=tier\]\)?>\.line|\.keys>(i|\[data-head\])\{/.test(line)).join('\n').replace('[data-look=rails],[data-look=you],[data-look=middle],[data-look=tier],[data-look=one],[data-look=faint]', '[data-look=rails],[data-look=you],[data-look=faint]').replace('.mark>rect:not(.half)', '.mark>rect') };
/* a comment, but not one inside a string or an address */
const bare = text => text.replace(/("(?:[^"\\]|\\.)*"|'(?:[^'\\]|\\.)*'|url\([^)]*\))|\/\*[\s\S]*?\*\//g, (_, kept) => kept || '').split('\n').map(l => l.replace(/\s+$/, '')).filter(Boolean).join('\n') + '\n';
if (!name.endsWith('.css')) { console.log('A script is brought by hand, with the parts your components need: its words come from the site, and Blazor owns the elements it draws.'); process.exit(1); }
let css = fs.readFileSync(from, 'utf8').replace(/\r/g, '');
/* the long wait came before the other events: its second half goes to feedback.css, where its first half is */
const WAIT = /\/\* -+ the long wait\.[\s\S]*?(?=\/\* a widget cuts what stands past its edge)/;
if (name === 'feedback.css') css += fs.readFileSync(path.join(lib, 'events.css'), 'utf8').replace(/\r/g, '').match(WAIT)[0]; if (name === 'events.css') css = css.replace(WAIT, '');
if (LATER[name]) css = LATER[name](css);
for (const [a, b] of [...TOKENS, ...OWN]) css = typeof a === 'string' ? css.split(a).join(b) : css.replace(a, b);
/* SonarQube reads 2*var(--x) as a function called "2*var" and fails the pull request over it */
css = css.replace(/(\S)\*var\(/g, '$1 * var(');
css = bare(css) + (ADDED[name] || []).map(rule => rule + '\n').join(''); fs.mkdirSync(path.dirname(to), { recursive: true }); fs.writeFileSync(to, css);
const named = [...css.matchAll(/#[0-9a-f]{3,8}\b|\b(?:rgb|hsl)a?\([^)]*\)/gi)].map(m => m[0]).filter(c => c !== '#000'); console.log(`${path.basename(to)}: ${css.split('\n').length} lines${named.length ? `. Still names a color: ${[...new Set(named)].join(', ')}` : ''}`);
