using System;
using System.Linq;
using UkrainianValley.Hyphenation;
float Width(string s) => s.Length;
string? LegacyWrap(string s,float w,Func<string,float> m,bool bind=false) => Hyphenator.TryWrap(s,w,m,bind,3,false);
string? LegacyPage(string s,float w,Func<string,float> m,bool bind=false) => Hyphenator.TryWrapPage(s,w,m,bind,3,false);
void Check(bool condition, string name){if(!condition){Console.Error.WriteLine("FAIL: "+name);Environment.Exit(1);}Console.WriteLine("PASS: "+name);}
string input="Можна використовувати";
string? wrapped=LegacyWrap(input, 12, Width);
Check(wrapped is not null && wrapped.Contains("-\n"), "discretionary break");
Check(LegacyWrap(input, 40, Width) is null,"wide line unchanged");
Check(LegacyWrap("Можна $h використовувати",12,Width) is null,"dialogue marker");
Check(LegacyWrap("Можна використовувати\nТест",12,Width) is null,"explicit line break");
Check(LegacyWrap("Можна абвгдежзик",12,Width) is null,"unknown word untouched");
Check(LegacyWrap("Можна «використовувати»",13,Width) is string q && q.Contains("«") && q.EndsWith("»"),"punctuation retained");
Check(LegacyWrap(input,3,Width) is null,"tiny width fallback");
Check(Hyphenator.SamePlainText(input,"Можна\nвикористовувати "),"original line breaks allowed");
Check(!Hyphenator.SamePlainText(input,"Інша можливість"),"modified vanilla result rejected");
Check(Hyphenator.DictionarySize==19421,"dictionary initialized");
var map=Hyphenator.BuildRevealMap(input,wrapped!);
Check(map is not null && map.Length==input.Length+1 && map[0]==0 && map[^1]==wrapped!.Length,"reveal map total length");
Check(Hyphenator.BuildRevealMap("А Б","А\nБ") is int[] m && m[2]==2,"map ordinary newline");
Check(Hyphenator.BuildRevealMap("А Б","А В") is null,"reject changed text");
Check(Hyphenator.BuildRevealMap("А Б","А Б-") is null,"reject unmatched inserted character");
string alex="Гей, ти, мабуть, добряче зміцнів, працюючи цілими днями на фермі.";
string? alexResult=LegacyWrap(alex,30,Width);
Console.WriteLine("Alex (synthetic width 30): "+alexResult?.Replace("\n"," | "));
Check(alexResult is not null && alexResult.Contains("зміц-\nнів"),"Alex regression");
Check(alexResult!.Split('\n').All(l=>l.Length<=30),"Alex width bound");
Check(Hyphenator.BuildRevealMap(alex,alexResult!) is not null,"Alex reveal map");
Check(!(LegacyWrap("Ми думаємо про тебе!",16,Width)??"").Contains("те-\nбе"),"short word not split");
Check(!(LegacyWrap("Він згадує саме мене.",17,Width)??"").Contains("ме-\nне"),"short pronoun not split");
Check(!(LegacyWrap("Ми знаємо про свято.",18,Width)??"").Contains("свя-\nто"),"five-letter word not split");
string longText="Ми створили українську локалізацію для улюбленої гри. Можна використовувати новий інструмент.";
for(int w=15;w<=45;w++){
    var t=LegacyWrap(longText,w,Width);
    if(t is null)continue;
    var lines=t.Split('\n');
    if(lines.Any(x=>x.Length>w)||Hyphenator.BuildRevealMap(longText,t) is null)throw new Exception("FAIL: width or reveal");
    for(int i=1;i<lines.Length;i++)if(lines[i-1].EndsWith('-')&&lines[i].EndsWith('-'))throw new Exception("FAIL: consecutive hyphens");
}
Check(true,"31-width sweep: bounds, reveal, no consecutive hyphens");
Check(LegacyWrap(input,12,_=>float.NaN) is null,"invalid measurement fallback");
string linus="Про деякі речі краще промовчати...";
string? linusResult=LegacyWrap(linus,28,Width);
Console.WriteLine("Linus (synthetic width 28): "+linusResult?.Replace("\n"," | "));
Check(linusResult is not null && linusResult.Contains("промов-\nчати"),"Linus final word split");
string maru="Мені скоро на роботу. Побачимося ввечері. Думатиму про тебе!";
string? maruResult=LegacyWrap(maru,29,Width);
Console.WriteLine("Maru (synthetic width 29): "+maruResult?.Replace("\n"," | "));
Check(maruResult is not null && maruResult.Contains("Побачи-\nмося"),"Maru fuller first line");
Check(maruResult is not null && !maruResult.Contains("те-\nбе"),"Maru short word intact");
Check(LegacyWrap("Він іде на ферму.",10,Width,true)=="Він іде\nна ферму.","bind preposition without discretionary hyphen");
Check(LegacyWrap("Ми йдемо у лісі.",10,Width,true)=="Ми йдемо\nу лісі.","bind one-letter preposition");
Check(LegacyPage(linus+"^^"+maru,28,Width) is string page && page.Contains("промов-^чати...") && page.Contains("^^"),"letter paragraph preservation");
Check(LegacyPage(linus+"^%item",28,Width) is null,"letter command fallback");
Check(LegacyPage("Короткий лист.",50,Width) is null,"letter no-op");

Check(LegacyWrap("Він іде на ферму.",10,Width) is null,"default permits native preposition break");
Check(LegacyWrap("Ми йдемо у лісі.",10,Width) is null,"default permits native one-letter preposition break");
Check(maruResult is not null && maruResult.Contains("Думатиму про\nтебе!"),"Maru default permits про at line end");
string? maruBound = LegacyWrap(maru,29,Width,true);
Check(maruBound is not null && maruBound.Contains("Думатиму\nпро тебе!"),"Maru optional binding");
Check(LegacyPage(maru,29,Width) is string freePage && freePage.Contains("Думатиму про^тебе!"),"mail default permits preposition break");
Check(LegacyPage(maru,29,Width,true) is string boundPage && boundPage.Contains("Думатиму^про тебе!"),"mail optional binding");

string? NewWrap(string s,float w) => Hyphenator.TryWrap(s,w,Width);
Check(NewWrap("Ми думаємо про тебе!",18) is string shortWord && shortWord.Contains("те-\nбе!"),"two-letter fragments: те-бе");
Check(NewWrap("Він згадує саме мене.",19) is string shortPronoun && shortPronoun.Contains("ме-\nне."),"two-letter fragments: ме-не");
Check(NewWrap("Ми знаємо про свято.",18) is string feast && feast.Contains("свя-\nто."),"five-letter word: свя-то");
string penny="Щороку ми влаштовуємо це свято, щоб губернатор скуштував усе, чим багата наша долина.";
for(int w=15;w<=45;w++){
    var t=NewWrap(penny,w);
    if(t is null)continue;
    Check(t.Split('\n').All(l=>l.Length<=w) && Hyphenator.BuildRevealMap(penny,t) is not null,"Penny width and reveal "+w);
}
string? consecutive = null; int consecutiveWidth = 0;
for(int w=15;w<=45;w++){
    var t=NewWrap(penny,w);
    if(t is not null && t.Contains("-\n") && t.Split('\n').Zip(t.Split('\n').Skip(1),(a,b)=>a.EndsWith('-')&&b.EndsWith('-')).Any(v=>v)){consecutive=t;consecutiveWidth=w;break;}
}
Check(consecutive is not null,"consecutive hyphens enabled by default");
Console.WriteLine("Penny (synthetic width "+consecutiveWidth+"): "+consecutive?.Replace("\n"," | "));
var noConsecutive=Hyphenator.TryWrap(penny,consecutiveWidth,Width,false,2,false);
Check(noConsecutive is null || !noConsecutive.Split('\n').Zip(noConsecutive.Split('\n').Skip(1),(a,b)=>a.EndsWith('-')&&b.EndsWith('-')).Any(v=>v),"consecutive hyphens optional off");
Check(Hyphenator.TryWrapPage("Ми думаємо про тебе!",18,Width) is string shortMail && shortMail.Contains("те-^бе!"),"mail two-letter fragments");
Check(Hyphenator.TryWrap("Ми думаємо про тебе!",18,Width,false,3,true) is not string strict || !strict.Contains("те-\nбе"),"minimum three optional");
string kent="Я на ногах із четвертої ранку... Іноді замислююся, чи зможу знову жити за звичним розпорядком.";
string? kentWrap=NewWrap(kent,28);
Console.WriteLine("Kent (synthetic width 28): "+kentWrap?.Replace("\n"," | "));
Check(kentWrap is not null && kentWrap.Contains("ран-\nку"),"Kent: ран-ку regression");
Check(kentWrap!.Split('\n').All(l=>l.Length<=28) && Hyphenator.BuildRevealMap(kent,kentWrap) is not null,"Kent bounds and reveal");
string report=Hyphenator.DescribeOverflow(kent,28,Width,2);
Console.WriteLine("Kent diagnostic: "+report);
Check(report.Contains("ран-ку")&&report.Contains("local fit"),"diagnostics list locally fitting cut");
Check(Hyphenator.DescribeOverflow(kent,24,Width,2).Contains("too wide"),"diagnostics report width rejection");
Check(Hyphenator.DescribeOverflow(kent,28,Width,3).Contains("fragment limit"),"diagnostics report fragment limit");
Check(Hyphenator.DescribeOverflow("Можна абвгдежзик",9,Width,2).Contains("no dictionary points"),"diagnostics report unknown word");

// alpha.9: keep the literal stage direction and reject other markers.
string demetrius = "Я вже втомився, люба. Скоро підемо до столу з частуванням? *захекано*";
Check(Hyphenator.Eligible(demetrius), "Demetrius paired stage direction eligible");
Check(Hyphenator.IneligibleReason(demetrius) is null, "Demetrius eligibility diagnostic");
int demetriusWrapCount = 0;
for (int w=23; w<=35; w++)
{
    var t=NewWrap(demetrius,w);
    if(t is null) continue;
    Check(t.Split('\n').All(l=>l.Length<=w) && t.Contains("*захекано*") && Hyphenator.BuildRevealMap(demetrius,t) is not null, "Demetrius width, remark and reveal "+w);
    demetriusWrapCount++;
    Console.WriteLine("Demetrius (synthetic width "+w+"): "+t.Replace("\n"," | "));
}
Check(demetriusWrapCount > 0,"Demetrius full dialogue can be wrapped");
const string forcedCut = "Можна частуванням? *захекано*";
var cut = NewWrap(forcedCut,12);
Check(cut is not null && cut.Contains("часту-\nванням?") && cut.Contains("*захекано*") && cut.Split('\n').All(l=>l.Length<=12) && Hyphenator.BuildRevealMap(forcedCut,cut) is not null,"Demetrius: часту-ванням possible at controlled width");
foreach(string unsafeText in new[]{"Текст *захекано", "Текст захекано*", "Текст **захекано**", "Текст *два слова*", "Текст *захекано* $h", "Текст *захекано* #$b#", "Текст *захекано* ^ далі", "Текст *захекано* %item"})
    Check(!Hyphenator.Eligible(unsafeText) && Hyphenator.IneligibleReason(unsafeText) is not null, "reject marker: "+unsafeText);

// alpha.11: explicit context allowlist, shop/choice exclusions, safe geometry.
Check(UiContext.CanParse(true,false,"item",false),"legacy item scope remains enabled");
Check(UiContext.CanParse(true,false,"QuestLog",true),"quest description scope");
Check(!UiContext.CanParse(true,false,null,true),"unscoped parseText rejected");
Check(!UiContext.CanParse(true,true,"item",true),"shop blocks nested item scope");
Check(!UiContext.CanParse(true,true,"QuestLog",true),"selection blocks nested UI scope");
Check(!UiContext.CanParse(false,false,"item",true),"locale/disabled guard");
Check(!UiContext.CanParse(true,false,"QuestLog",false),"expanded UI toggle");
Check(UiContext.CanDialogue(true,false,false,true,true,false,true),"legacy portrait dialogue");
Check(UiContext.CanDialogue(true,false,false,true,true,true,false),"nonportrait cutscene dialogue");
Check(UiContext.CanDialogue(true,false,true,true,true,true,false),"question prompt only");
Check(!UiContext.CanDialogue(true,false,true,true,false,true,false),"response geometry rejected even with identical text");
Check(!UiContext.CanDialogue(true,false,true,false,true,true,false),"response text rejected");
Check(!UiContext.CanDialogue(true,true,false,true,true,true,true),"excluded dialogue context");
Check(!UiContext.CanDialogue(true,false,false,true,true,false,false),"nonportrait disabled by UI toggle");
Check(UiContext.CanPage(true,false,true,false,true),"legacy mail page");
Check(UiContext.CanPage(true,false,false,true,true),"note and book page");
Check(!UiContext.CanPage(true,false,false,false,true),"note expansion disabled");
Check(!UiContext.CanPage(true,false,true,true,false),"nonbody text excluded");
Check(!UiContext.CanPage(true,true,true,true,true),"blocked page");
foreach(string name in new[]{"ShopMenu","PurchaseAnimalsMenu","ChooseFromListMenu","ChooseFromIconsMenu","ConfirmationDialog","CharacterCustomization","OptionsPage","OptionsElement","OptionsButton","OptionsInputListener","DigitEntryMenu"}) Check(UiContext.IsExcludedMenu(name),"excluded menu: "+name);
Check(!UiContext.IsExcludedMenu("QuestLog"),"quest log is not excluded");
// alpha.11: native collection previews, paragraph separators, width and line count.
string NativeWrap(string text, int width)
{
    var lines = new System.Collections.Generic.List<string>(); string line = "";
    foreach (string word in text.Split(' '))
    {
        string next = line.Length == 0 ? word : line + " " + word;
        if (next.Length > width && line.Length > 0) { lines.Add(line); line = word; }
        else line = next;
    }
    lines.Add(line); return string.Join("\n", lines);
}
string note = "Можна використовувати\n\nМи думаємо про тебе!";
string NoteNative(string t,int w) => string.Join("\n",t.Split('\n').Select(p=>NativeWrap(p,w)));
string nativeNote = NoteNative(note,18);
string? noteWrap = Hyphenator.TryWrapMultiline(note,nativeNote,18,Width,s=>NativeWrap(s,18));
Check(noteWrap is not null && noteWrap.Contains("те-\nбе!") && noteWrap.Contains("\n\n"), "collection paragraphs and blank line retained");
Check(noteWrap!.Split('\n').All(l=>l.Length<=18) && Hyphenator.LineCount(noteWrap)<=Hyphenator.LineCount(nativeNote), "collection width and line budget");
Check(Hyphenator.TryWrapMultiline(note.Replace("\n","\r\n"),nativeNote.Replace("\n","\r\n"),18,Width,s=>NativeWrap(s,18)) is string win && win.Contains("\r\n\r\n") && !win.Replace("\r\n", "").Contains('\n'),"collection CRLF separators");
Check(Hyphenator.TryWrapMultiline(note+" $h",nativeNote+" $h",18,Width,s=>NativeWrap(s,18)) is null,"collection reject game marker");
Check(Hyphenator.TryWrapMultiline(note,"not the same",18,Width,s=>NativeWrap(s,18)) is null,"collection reject changed native text");
Check(Hyphenator.TryWrapMultiline(note,NoteNative(note,100),100,Width,s=>NativeWrap(s,100)) is null,"collection wide text unchanged");
Check(Hyphenator.TryWrapMultiline(note,nativeNote,18,Width,s=>"altered") is null,"collection native paragraph mismatch rejected");
Check(Hyphenator.TryWrapMultiline(note,nativeNote,18,Width,s=>NativeWrap(s,18),false,3,true) is not string strictNote || !strictNote.Contains("те-\nбе"),"collection fragment setting respected");
string note7 = "Це сторінка якогось щоденника...\n\n...У містечку лише кілька «старших» холостяків, і жоден не ідеальний! Гарві був би відданим і вірним чоловіком, але він дуже тривожний і слабкий. Любить каву й мариновані овочі.\n\nВ Елліотта гарне підборіддя, але він трохи манірний і мелодраматичний. Любить крабові котлети й гранат.\n\nШейн неохайний і уникає спілкування. Але, гадаю, за грубістю він ховає від світу свою вразливість. Любить пиво, піцу й перцеві бомбочки.";
int note7Changed=0;
foreach(int width in new[]{32,36,40,44,48,52,56})
{
    string vanilla = NoteNative(note7,width);
    string? layout = Hyphenator.TryWrapMultiline(note7,vanilla,width,Width,t=>NativeWrap(t,width));
    if(layout is null)continue;
    var orig=note7.Split("\n\n",StringSplitOptions.None);
    var formatted=layout.Split("\n\n",StringSplitOptions.None);
    Check(orig.Length==formatted.Length && orig.Zip(formatted,(a,b)=>Hyphenator.BuildRevealMap(a,b) is not null).All(v=>v) && layout.Split('\n').All(l=>l.Length<=width) && Hyphenator.LineCount(layout)<=Hyphenator.LineCount(vanilla), "secret note 7 paragraph integrity at "+width);
    note7Changed++;
    if(width==48) Console.WriteLine("Note 7 synthetic preview: "+layout.Replace("\n"," | "));
}
Check(note7Changed>0,"secret note 7 can be wrapped");
// alpha.12: compact SpriteText spaces, no global offsets or unsafe pages.
Check(SpriteSpacing.Offset(' ',0,true)==-2,"compact internal space offset");
Check(SpriteSpacing.Offset(' ',0,false)==0,"native space outside body scope");
Check(SpriteSpacing.Offset('а',0,true)==0,"Cyrillic glyph unchanged");
Check(SpriteSpacing.Offset('і',-1,true)==-1,"existing glyph offset unchanged");
Check(SpriteSpacing.Offset(' ', -1,true)==-1,"existing nonzero space offset left alone");
Check(SpriteSpacing.Verified(24,12,3),"spacing probe zoom 3");
Check(SpriteSpacing.Verified(16,8,2),"spacing probe zoom 2");
Check(!SpriteSpacing.Verified(24,24,3),"spacing probe rejects unchanged metric");
Check(!SpriteSpacing.Verified(15,3,3),"spacing probe rejects alternate font");
Check(!SpriteSpacing.Verified(24,12,float.NaN),"spacing probe rejects invalid zoom");
Check(SpriteSpacing.GlyphOffset('і',0,true)==-1,"alpha23 compact lowercase і");
Check(SpriteSpacing.GlyphOffset('і',0,false)==0,"alpha23 disabled glyph correction");
Check(SpriteSpacing.GlyphOffset('і',-1,true)==-1,"alpha23 preserves native nonzero offset");
Check(SpriteSpacing.GlyphOffset('і',1,true)==1,"alpha23 preserves native positive offset");
Check("iIлм ".All(c=>SpriteSpacing.GlyphOffset(c,0,true)==0),"alpha23 other glyphs untouched");
Check(SpriteSpacing.VerifiedGlyph(48,42,42,3),"alpha23 measured correction at zoom 3");
Check(SpriteSpacing.VerifiedGlyph(32,28,28,2),"alpha23 measured correction at zoom 2");
Check(!SpriteSpacing.VerifiedGlyph(48,48,42,3),"alpha23 reject inactive hook");
Check(!SpriteSpacing.VerifiedGlyph(42,36,42,3),"alpha23 reject no native excess");
Check(!SpriteSpacing.VerifiedGlyph(48,42,45,3),"alpha23 reject narrower than Latin reference");
Check(!SpriteSpacing.VerifiedGlyph(48,42,42,float.NaN),"alpha23 reject invalid zoom");
Check(!SpriteSpacing.VerifiedGlyph(48,42,42,0),"alpha23 reject zero zoom");
Check(SpriteSpacing.SafePage("Вітаю!^^  -Мер Льюїс"),"spacing page with paragraph and signature");
Check(!SpriteSpacing.SafePage("Лист %item"),"spacing page rejects item marker");
Check(!SpriteSpacing.SafePage("Лист $h"),"spacing page rejects dialogue marker");
Check(!SpriteSpacing.SafePage("Лист\nдалі"),"spacing page rejects unsupported newline");
// alpha.13: diagnostic routing and page detail.
var menuIdentity = new object();
var frame = new InspectionFrame { Menu=menuIdentity, Letter="current letter", Ui="old collection", Dialogue="other dialogue" };
Check(frame.Report(menuIdentity,"GameMenu").Contains("current letter") && !frame.Report(menuIdentity,"GameMenu").Contains("old collection"), "inspect prioritizes letter in same frame");
Check(!frame.Report(new object(),"OtherMenu").Contains("current letter"), "inspect rejects stale menu");
Check(!new InspectionFrame { Menu=menuIdentity }.Report(menuIdentity,"GameMenu").Contains("current letter"), "inspect does not reuse prior frame");
Check(new InspectionFrame { Menu=menuIdentity, Dialogue="current dialogue", Ui="collection" }.Report(menuIdentity,"GameMenu").Contains("current dialogue"), "inspect prioritizes dialogue");
Check(new InspectionFrame { Menu=menuIdentity, Ui="current UI" }.Report(menuIdentity,"GameMenu").Contains("current UI"), "inspect UI only when observed");
string pageReport = PageInspection.Describe("Про деякі речі краще промовчати...^  -Мер Льюїс", "Про деякі речі краще промов-^чати...^  -Мер Льюїс", 28,28,Width,false,2,true);
Check(pageReport.Contains("Original page") && pageReport.Contains("промов-чати") && pageReport.Contains("local fit"), "page report includes original and overflow points");
Check(pageReport.Contains("[28/28 px]") && pageReport.Contains("Candidate"), "page report includes measured candidate lines");
Check(pageReport.Contains("  -Мер Льюїс"), "page report preserves indented signature");
Check(PageInspection.Describe("Текст $h",null,28,28,Width,false,2,true).Contains("unsupported character"), "page report identifies marker rejection");
Check(PageInspection.Describe("Про деякі речі краще промовчати...",null,100,100,Width,false,2,true).Contains("no whole-word overflow"), "page report distinguishes no overflow");
// alpha.14: original whitespace preserved, including letter signatures.
string news = "Вітаю, Serj.^З радістю повідомляємо вам, що ваша ферма буде представлена в рубриці 'Перспективи' наступного тижня в Газеті Долини Стардью! Приміть наші вітання. Ми вражені вашим швидким прогресом. ^   -ГДС";
string newsBody = news.Split('^')[1];
Check(Hyphenator.Eligible(newsBody), "news trailing space eligible");
int newsCount=0;
for(int w=36;w<=60;w++) {
    var a=Hyphenator.TryWrap(newsBody,w,Width);
    if(a is null) continue;
    Check(a.EndsWith(". ") && Hyphenator.BuildRevealMap(newsBody,a) is not null && a.Split('\n').All(l=>l.Length<=w), "news whitespace and width "+w);
    if(a.Contains("пред-\nставлена") || a.Contains("предс-\nтавлена") || a.Contains("представ-\nлена") || a.Contains("представле-\nна")) newsCount++;
}
Check(newsCount>0,"news представлена can split");
var newsPage = Hyphenator.TryWrapPage(news,48,Width);
Check(newsPage is not null && newsPage.EndsWith(". ^   -ГДС") && newsPage.StartsWith("Вітаю, Serj.^"), "news page signature and trailing space retained");
string spaced="  Можна  використовувати  ";
var spacedWrap=Hyphenator.TryWrap(spaced,14,Width);
Check(spacedWrap is not null && spacedWrap.StartsWith("  ") && spacedWrap.EndsWith("  ") && Hyphenator.BuildRevealMap(spaced,spacedWrap) is not null && spacedWrap.Split('\n').All(l=>l.Length<=14),"leading repeated trailing spaces preserved");
Check(Hyphenator.TryWrap("Можна  $h використовувати ",14,Width) is null,"whitespace does not bypass markers");
Check(Hyphenator.TryWrapPage(linus+"^   ^  -ГДС",28,Width) is string spacedPage && spacedPage.EndsWith("^   ^  -ГДС"),"space-only paragraph and signature preserved");
string multi=spaced+"\n\n"+linus;
string multiNative=NoteNative(multi,14);
var multiWrap=Hyphenator.TryWrapMultiline(multi,multiNative,14,Width,t=>NativeWrap(t,14));
Check(multiWrap is not null && multiWrap.Contains("\n\n") && multiWrap.StartsWith("  ") && multiWrap.Contains("  \n\n") && multiWrap.Split('\n').All(l=>l.Length<=14),"collection whitespace and empty paragraph preserved");
Check(UiContext.ScaledWidth(100, 0.75f) == 75, "mobile item scale below one");
Check(UiContext.ScaledWidth(100, 1.25f) == 125, "mobile item scale above one");
Check(float.IsPositiveInfinity(UiContext.ScaledWidth(100, float.NaN)), "invalid scale rejected");
Check(!UiContext.AcceptLineCount(6, 6, true), "mobile item equal-height discretionary wrapping rejected");
Check(UiContext.AcceptLineCount(5, 6, true), "mobile item genuine line saving accepted");
Check(!UiContext.AcceptLineCount(7, 6, true), "mobile item taller candidate rejected");
Check(UiContext.AcceptLineCount(6, 6, false), "non-item equal-height policy retained");
Check(UiContext.IsNativeSingleLine("обмежень!", "обмежень! "), "native single line accepted");
Check(!UiContext.IsNativeSingleLine("обмежень!", "обме-\nжень!"), "native extra wrapping rejected");
Check(!UiContext.IsNativeSingleLine("обмежень!", "інший текст"), "native changed text rejected");
string signedBoard = "Текст оголошення.\n\n– М. Расмодіус";
Check(UiContext.PreserveBoardSignature(signedBoard, 40, Width, t=>NativeWrap(t,40)) == signedBoard, "board blank line and atomic signature preserved");
Check(UiContext.PreserveBoardSignature(signedBoard, 10, Width, t=>NativeWrap(t,10)) is null, "board overwide signature fails closed");
Check(UiContext.PreserveBoardSignature("Текст оголошення.\n\nІнший абзац", 40, Width, t=>NativeWrap(t,40)) is null, "board unsigned paragraph remains native");
Check(UiContext.CatalogueDescriptionKey("(F)1308") == @"Strings\Objects:CatalogueDescription", "standard catalogue exact id");
Check(UiContext.CatalogueDescriptionKey("(F)1226") == @"Strings\Objects:FurnitureCatalogueDescription", "furniture catalogue exact id");
Check(UiContext.CatalogueDescriptionKey("(F)WizardCatalogue") is null && UiContext.CatalogueDescriptionKey("(O)1308") is null, "unrelated items excluded");
var history = new RecentInspection(2);
history.Add("first"); history.Add("second"); history.Add("first"); history.Add("third");
Check(history.Report().Contains("first") && history.Report().Contains("third") && !history.Report().Contains("second"), "persistent trace is bounded and deduplicated");
history.Clear(); Check(!history.Report().Contains("third"), "persistent trace explicit clear");
Check(UiContext.StrictItemScope("item"), "universal item scope uses strict line saving");
Check(!UiContext.StrictItemScope("CollectionsPage") && !UiContext.StrictItemScope(null), "non-item scopes unchanged");
Check(!UiContext.AcceptLineCount(3, 3, UiContext.StrictItemScope("item")), "desktop weapon equal-height candidate rejected");
Check(UiContext.AcceptLineCount(2, 3, UiContext.StrictItemScope("item")), "desktop weapon true line saving allowed");
var automatic = new DiagnosticDedup(2);
Check(automatic.TryAdd("first"), "automatic diagnostics first observation");
Check(!automatic.TryAdd("first"), "automatic diagnostics suppress duplicate");
Check(automatic.TryAdd("second") && !automatic.TryAdd("third"), "automatic diagnostics bounded per session");
Check(UiContext.InventoryWeaponDescriptionWidth(272,396)==440, "universal: observed Android 488 outer width reserves 48px");
Check(UiContext.InventoryWeaponDescriptionWidth(272,100)==272, "never reduce native description width");
Check(UiContext.InventoryWeaponDescriptionWidth(450,396)==450, "preserve larger native width");
Check(UiContext.InventoryWeaponDescriptionWidth(272,float.NaN)==272, "invalid stat metric fails closed");
Check(UiContext.InventoryWeaponDescriptionWidth(272,0)==272, "empty metric fails closed");
Check(UiContext.InventoryWeaponDescriptionWidth(272,800)==512, "experimental width capped");
Check(UiContext.InventoryWeaponDescriptionWidth(272, 400) == 444, "desktop equivalent six-label geometry reserves padding");
Check(UiContext.InventoryWeaponDescriptionWidth(272, float.PositiveInfinity) == 272, "infinite width fails closed");
Check(UiContext.InventoryWeaponDescriptionWidth(0, 396) == 0, "invalid native width fails closed");


// alpha.24: exact desktop portrait-name scope.
Check(SpriteSpacing.SafePortraitName("Емілі",999999,-1,999999,false,99999),"portrait Emily allowed");
Check(SpriteSpacing.SafePortraitName("Лія",999999,-1,999999,false,99999),"portrait Leah allowed");
Check(!SpriteSpacing.SafePortraitName("Пем",999999,-1,999999,false,99999),"portrait without і unchanged");
Check(!SpriteSpacing.SafePortraitName("Емілі$h",999999,-1,999999,false,99999),"portrait marker rejected");
Check(!SpriteSpacing.SafePortraitName("Емілі^Лія",999999,-1,999999,false,99999),"portrait line break rejected");
Check(!SpriteSpacing.SafePortraitName("Емілі",5,-1,999999,false,99999),"portrait reveal mode rejected");
Check(!SpriteSpacing.SafePortraitName("Емілі",999999,100,999999,false,99999),"portrait bounded width rejected");
Check(!SpriteSpacing.SafePortraitName("Емілі",999999,-1,100,false,99999),"portrait bounded height rejected");
Check(!SpriteSpacing.SafePortraitName("Емілі",999999,-1,999999,true,99999),"portrait Junimo rejected");
Check(!SpriteSpacing.SafePortraitName("Емілі",999999,-1,999999,false,100),"portrait bounded centering rejected");



// alpha.26: independent glyph masks and measured diaeresis advances.
Check(SpriteSpacing.GlyphOffset('ї',0,GlyphMask.Yi)==-1,"alpha26 lowercase ї");
Check(SpriteSpacing.GlyphOffset('Ї',0,GlyphMask.UpperYi)==-1,"alpha26 uppercase Ї");
Check(SpriteSpacing.GlyphOffset('ї',0,GlyphMask.I)==0,"alpha26 failed ї does not affect і");
Check(SpriteSpacing.GlyphOffset('Ї',0,GlyphMask.Yi)==0,"alpha26 independent uppercase verification");
Check(SpriteSpacing.GlyphOffset('і',0,GlyphMask.Yi)==0,"alpha26 isolated probe does not change і");
Check(SpriteSpacing.GlyphOffset('ї',-1,GlyphMask.All)==-1,"alpha26 preserve nonzero native");
Check(SpriteSpacing.GlyphOffset('Ї',1,GlyphMask.All)==1,"alpha26 preserve positive native");
Check("iIлм ".All(c=>SpriteSpacing.GlyphOffset(c,0,GlyphMask.All)==0),"alpha26 unrelated glyphs unchanged");
Check(SpriteSpacing.GlyphOffset('ї',0,GlyphMask.None)==0,"alpha26 disabled policy");
Check(SpriteSpacing.VerifiedDiaeresis(72,66,96,84,66,48,3),"alpha26 valid pair at zoom 3");
Check(SpriteSpacing.VerifiedDiaeresis(48,44,64,56,44,32,2),"alpha26 valid pair at zoom 2");
Check(!SpriteSpacing.VerifiedDiaeresis(72,72,96,96,66,48,3),"alpha26 inactive width hook");
Check(!SpriteSpacing.VerifiedDiaeresis(72,66,96,90,66,48,3),"alpha26 inconsistent repeated glyph");
Check(!SpriteSpacing.VerifiedDiaeresis(72,66,96,84,69,48,3),"alpha26 narrower than reference");
Check(!SpriteSpacing.VerifiedDiaeresis(72,66,96,84,66,64,3),"alpha26 insufficient interior advance");
Check(!SpriteSpacing.VerifiedDiaeresis(72,66,100,88,66,48,3),"alpha26 inconsistent pair advance");
Check(!SpriteSpacing.VerifiedDiaeresis(72,66,96,84,66,48,float.NaN),"alpha26 invalid zoom");
Check(SpriteSpacing.SafePortraitName("Їжак",999999,-1,999999,false,99999),"alpha26 uppercase Ї portrait");
Check(SpriteSpacing.SafePortraitName("Мар'їна",999999,-1,999999,false,99999),"alpha26 lowercase ї portrait");
Check(!SpriteSpacing.SafePortraitName("Їжак$h",999999,-1,999999,false,99999),"alpha26 portrait controls rejected");
Check(SpriteSpacing.HasCompactGlyph("до її спальні") && SpriteSpacing.HasCompactGlyph("Її"),"alpha26 body eligibility");

Console.WriteLine("All alpha.26 typography regression tests passed.");

// alpha.27: global locale gating and asymmetric terminal measurement.
Check(SpriteSpacing.GlyphOffset('І',0,GlyphMask.UpperI)==-1,"alpha27 uppercase І");
Check(SpriteSpacing.GlyphOffset('І',0,GlyphMask.I)==0,"alpha27 uppercase independent");
Check(SpriteSpacing.GlobalMask(true,true,true,GlyphMask.All)==GlyphMask.All,"alpha27 global Ukrainian scope");
Check(SpriteSpacing.GlobalMask(true,false,true,GlyphMask.All)==GlyphMask.None,"alpha27 non-Ukrainian unchanged");
Check(SpriteSpacing.GlobalMask(false,true,true,GlyphMask.All)==GlyphMask.None,"alpha27 disabled unchanged");
Check(SpriteSpacing.GlobalMask(true,true,false,GlyphMask.All)==GlyphMask.None,"alpha27 missing hook unchanged");
Check(SpriteSpacing.GlobalMask(true,true,true,GlyphMask.Yi)==GlyphMask.Yi,"alpha27 partial verification preserved");
Check(SpriteSpacing.VerifiedEdges(6,3,9,6,3),"alpha27 native edge accounting zoom 3");
Check(SpriteSpacing.VerifiedEdges(4,2,6,4,2),"alpha27 native edge accounting zoom 2");
Check(!SpriteSpacing.VerifiedEdges(3,3,9,6,3),"alpha27 leading insufficient");
Check(!SpriteSpacing.VerifiedEdges(6,6,9,6,3),"alpha27 trailing incorrect");
Check(!SpriteSpacing.VerifiedEdges(6,3,6,6,3),"alpha27 repeated insufficient");
Check(!SpriteSpacing.VerifiedEdges(6,3,9,3,3),"alpha27 punctuation insufficient");
Check(!SpriteSpacing.VerifiedEdges(6,3,9,6,float.NaN),"alpha27 invalid zoom");
Check(SpriteSpacing.HasCompactGlyph("Іван"),"alpha27 uppercase detection");
Console.WriteLine("All alpha.27 typography regression tests passed.");

// alpha.28: contextual left edge punctuation and global interior spaces.
foreach(string t in new[]{"Ти отримуєш","15 насінин","тобі, щоб","Емілі ще","«Це допоможе"})
{
    int i=t.IndexOf(' ');
    Check(SpriteSpacing.ContextOffset(t,i,0,true,true,GlyphMask.All)==-2,"alpha28 left interior "+t);
    Check(SpriteSpacing.ContextOffset(t,i,0,false,true,GlyphMask.All)==-2,"alpha28 right interior "+t);
}
foreach(string t in new[]{" аа","аа ","а  а","а ^а","а^ а","а $h","а %item","а\t а"," "})
{
    for(int i=0;i<t.Length;i++) if(t[i]==' ')
        Check(SpriteSpacing.ContextOffset(t,i,0,true,true,GlyphMask.All)==0,"alpha28 preserved padding "+t);
}
foreach(char c in new[]{'і','І','ї','Ї'})
foreach(char punct in new[]{',','.'})
{
    string t="а"+c+punct+"а";
    Check(SpriteSpacing.ContextOffset(t,2,-2,true,false,GlyphMask.All)==-3,"alpha28 left pair "+t);
    Check(SpriteSpacing.ContextOffset(t,2,-2,false,false,GlyphMask.All)==-2,"alpha28 right pair untouched "+t);
    Check(SpriteSpacing.ContextOffset(t,2,-2,true,false,GlyphMask.None)==-2,"alpha28 disabled pair "+t);
    Check(SpriteSpacing.ContextOffset(t,2,-1,true,false,GlyphMask.All)==-1,"alpha28 alternate native unchanged "+t);
}
Check(SpriteSpacing.ContextOffset("ба,а",2,-2,true,true,GlyphMask.All)==-2,"alpha28 ordinary comma untouched");
Check(SpriteSpacing.ContextOffset("і ,",2,-2,true,true,GlyphMask.All)==-2,"alpha28 literal space not a pair");
Check(SpriteSpacing.ContextOffset("і:а",1,0,true,true,GlyphMask.All)==0,"alpha28 colon unchanged until verified");
Check(SpriteSpacing.ContextOffset("і!а",1,-1,true,true,GlyphMask.All)==-1,"alpha28 exclamation native");
Check(SpriteSpacing.ContextOffset("а а",1,-1,true,true,GlyphMask.All)==-1,"alpha28 alternate space offset unchanged");
Check(SpriteSpacing.ContextOffset("а а",1,0,true,false,GlyphMask.All)==0,"alpha28 spaces disabled");
Check(SpriteSpacing.VerifiedPair(60,57,3),"alpha28 one edge zoom 3");
Check(SpriteSpacing.VerifiedPair(40,38,2),"alpha28 one edge zoom 2");
Check(!SpriteSpacing.VerifiedPair(60,54,3),"alpha28 reject double reduction");
Check(!SpriteSpacing.VerifiedPair(60,60,3),"alpha28 reject missing hook");
Check(!SpriteSpacing.VerifiedPair(60,57,float.NaN),"alpha28 invalid zoom");
Console.WriteLine("All alpha.28 typography regression tests passed.");

// Alpha.29: independent shadow policy. Runtime IL hooks require real-game testing.
Check(TextShadowPolicy.ShouldSuppress(true,true,"uk"),"alpha29 Ukrainian shadow suppression");
Check(TextShadowPolicy.ShouldSuppress(true,true,"UK"),"alpha29 case insensitive locale");
Check(!TextShadowPolicy.ShouldSuppress(false,true,"uk"),"alpha29 master disabled");
Check(!TextShadowPolicy.ShouldSuppress(true,false,"uk"),"alpha29 shadows restored");
Check(!TextShadowPolicy.ShouldSuppress(true,true,"en"),"alpha29 English untouched");
Check(!TextShadowPolicy.ShouldSuppress(true,true,"ru"),"alpha29 Russian untouched");
Check(!TextShadowPolicy.ShouldSuppress(true,true,null),"alpha29 uninitialized locale untouched");
Check(!TextShadowPolicy.ShouldSuppress(true,true,""),"alpha29 empty locale untouched");
Console.WriteLine("All alpha.29 source policy tests passed.");
