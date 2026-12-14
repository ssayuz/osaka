// 『오사카, 사흘』 내지 조판 — A5(148×210) + 재단 여유 3mm, 글꼴은 Noto Serif KR만.
// dotnet run  →  ..\책\오사카_사흘_내지_A5.pdf
using System.Text.RegularExpressions;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Processing;
using SixLabors.ImageSharp.Formats.Jpeg;
using IContainer = QuestPDF.Infrastructure.IContainer;

QuestPDF.Settings.License = LicenseType.Community;
QuestPDF.Settings.ThrowOnMissingTextGlyphs = true; // Noto Serif KR에 없는 글자가 있으면 멈춘다

var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
foreach (var w in new[] { "Regular", "Bold" })
{
    QuestPDF.Drawing.FontManager.RegisterFontFromStream(File.OpenRead(Path.Combine(home, "Downloads", "ssayuz-factory", "fonts", $"NotoSerifKR-{w}.ttf")));
    // KR에 없는 일본 신자체 한자(税 등)만 같은 Noto Serif 가족의 JP로 채운다
    QuestPDF.Drawing.FontManager.RegisterFontFromStream(File.OpenRead(Path.Combine(home, "Downloads", "필사집", "fonts", $"NotoSerifJP-{w}.ttf")));
}

var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));
var photoDir = Path.Combine(root, "사진");
var cache = Path.Combine(root, "book", "cache");
var outDir = Path.Combine(root, "책");
Directory.CreateDirectory(cache);
Directory.CreateDirectory(outDir);

// ── 판형 ──
const float Bleed = 3, TrimW = 148, TrimH = 210;
const float Top = 20, Bottom = 20, Side = 18; // 재단선 기준 (부크크: 12mm 이상)
var PageA5 = new PageSize(TrimW + 2 * Bleed, TrimH + 2 * Bleed, Unit.Millimetre);
const string Ink = "#222222", Gray = "#8A8A8A", Rule = "#CFCFCF";
const string Font = "Noto Serif KR";

// ── 장 목록: 원고 파일, 여는 사진 ──
var chapters = new (string file, string opener)[]
{
    ("01_떠나기전.md",   "1일차/20261212_042236.jpg"),
    ("02_1일차.md",      "1일차/20261212_163224.jpg"),
    ("03_2일차.md",      "2일차/20261213_103633.jpg"),
    ("04_3일차.md",      "3일차/20261214_173547.jpg"),
    ("05_일본어노트.md", "1일차/20261212_132051.jpg"),
    ("06_돌아와서.md",   "3일차/20261214_170236.jpg"),
};

var parsed = chapters.Select((c, i) => Chapter.Load(Path.Combine(root, "원고", c.file), i + 1, c.opener)).ToList();

// ── 사진 준비 (방향 바로잡기, 크기 줄이기, 여는 사진은 판형대로 자르기) ──
string Prep(string rel, bool fullBleed)
{
    var src = Path.Combine(photoDir, rel.Replace('/', Path.DirectorySeparatorChar));
    var dst = Path.Combine(cache, (fullBleed ? "full_" : "in_") + Path.GetFileName(rel));
    if (File.Exists(dst) && File.GetLastWriteTimeUtc(dst) > File.GetLastWriteTimeUtc(src)) return dst;
    using var img = SixLabors.ImageSharp.Image.Load(src);
    img.Mutate(x => x.AutoOrient());
    if (fullBleed)
    {
        int w = (int)((TrimW + 2 * Bleed) / 25.4 * 300), h = (int)((TrimH + 2 * Bleed) / 25.4 * 300);
        img.Mutate(x => x.Resize(new ResizeOptions { Size = new SixLabors.ImageSharp.Size(w, h), Mode = ResizeMode.Crop }));
    }
    else
    {
        img.Mutate(x => x.Resize(new ResizeOptions { Size = new SixLabors.ImageSharp.Size(1500, 1500), Mode = ResizeMode.Max }));
    }
    img.Metadata.ExifProfile = null;
    img.SaveAsJpeg(dst, new JpegEncoder { Quality = 86 });
    return dst;
}

// ── 1차: 장마다 본문 쪽수 세기 ──
var bodyPages = parsed.Select(ch =>
{
    var bytes = Document.Create(d => BodyPages(d, ch, Prep, numbered: false)).GeneratePdf();
    return PdfPageCount(bytes);
}).ToList();

// 쪽 배치: 1 속표지, 2 빈 쪽, 3 차례 → 각 장: 여는 사진(왼쪽=짝수) + 본문(오른쪽=홀수에서 시작)
var plan = new List<(bool blankBefore, int openerPage, int startPage)>();
int p = 3;
for (int i = 0; i < parsed.Count; i++)
{
    bool blank = (p + 1) % 2 != 0; // 여는 사진은 짝수 쪽에
    if (blank) p++;
    int opener = p + 1, start = p + 2;
    plan.Add((blank, opener, start));
    p = start + bodyPages[i] - 1;
}

// ── 2차: 책 전체 ──
var doc = Document.Create(d =>
{
    // 1. 속표지
    d.Page(pg =>
    {
        Setup(pg, margins: true);
        pg.Content().Column(col =>
        {
            col.Item().Height(55, Unit.Millimetre);
            col.Item().AlignCenter().Text("大阪").FontSize(11).FontColor(Gray).LetterSpacing(0.5f);
            col.Item().Height(5, Unit.Millimetre);
            col.Item().AlignCenter().Text("오사카, 사흘").FontSize(26).Bold();
            col.Item().Height(4, Unit.Millimetre);
            col.Item().AlignCenter().Text("에세이 여행기").FontSize(10.5f).FontColor(Gray);
        });
    });
    Blank(d); // 2

    // 3. 차례
    d.Page(pg =>
    {
        Setup(pg, margins: true);
        pg.Content().Column(col =>
        {
            col.Item().Height(25, Unit.Millimetre);
            col.Item().PaddingBottom(9, Unit.Millimetre).Text("차례").FontSize(16).Bold();
            for (int i = 0; i < parsed.Count; i++)
            {
                var ch = parsed[i];
                col.Item().PaddingBottom(5, Unit.Millimetre).Row(r =>
                {
                    r.ConstantItem(9, Unit.Millimetre).Text($"{ch.Number}").FontSize(10).FontColor(Gray);
                    r.RelativeItem().Text(t =>
                    {
                        t.Span(ch.Label).FontSize(11).Bold();
                        if (ch.Sub != null) t.Span("   " + ch.Sub).FontSize(9.5f).FontColor(Gray);
                    });
                    r.ConstantItem(12, Unit.Millimetre).AlignRight().Text($"{plan[i].startPage}").FontSize(10);
                });
            }
        });
    });

    for (int i = 0; i < parsed.Count; i++)
    {
        var ch = parsed[i];
        if (plan[i].blankBefore) Blank(d);
        // 여는 사진 (재단 여유까지 꽉 채움)
        var full = Prep(ch.Opener, true);
        d.Page(pg =>
        {
            pg.Size(PageA5);
            pg.Margin(0);
            pg.Content().Image(full).FitArea();
        });
        BodyPages(d, ch, Prep, numbered: true);
    }
});

var outPath = Path.Combine(outDir, "오사카_사흘_내지_A5.pdf");
doc.GeneratePdf(outPath);
Console.WriteLine($"{outPath}\n쪽수 {p}  (장별 본문 {string.Join(", ", bodyPages)})");
for (int i = 0; i < parsed.Count; i++) Console.WriteLine($"  {parsed[i].Number}장 {parsed[i].Label}: 사진 {plan[i].openerPage}쪽, 본문 {plan[i].startPage}쪽부터");

// ───────── 쪽 만들기 ─────────

static void Setup(PageDescriptor pg, bool margins)
{
    pg.Size(new PageSize(TrimW + 2 * Bleed, TrimH + 2 * Bleed, Unit.Millimetre));
    if (margins)
    {
        pg.MarginTop(Top + Bleed, Unit.Millimetre);
        pg.MarginBottom(Bottom + Bleed - 6, Unit.Millimetre);
        pg.MarginHorizontal(Side + Bleed, Unit.Millimetre);
    }
    pg.DefaultTextStyle(x => x.FontFamily(Font, "Noto Serif JP").FontSize(9.8f).LineHeight(1.8f).FontColor(Ink));
}

static void Blank(IDocumentContainer d) => d.Page(pg => { Setup(pg, false); pg.Content().Text(""); });

static void BodyPages(IDocumentContainer d, Chapter ch, Func<string, bool, string> prep, bool numbered) => d.Page(pg =>
{
    Setup(pg, true);
    pg.Footer().Height(9, Unit.Millimetre).AlignBottom().AlignCenter()
        .Text(t => { if (numbered) t.CurrentPageNumber().FontSize(8).FontColor(Gray); else t.Span(" ").FontSize(8); });
    pg.Content().Column(col =>
    {
        // 장 제목
        col.Item().Height(18, Unit.Millimetre);
        col.Item().Text($"{ch.Number}장").FontSize(9).FontColor(Gray).LetterSpacing(0.15f);
        col.Item().PaddingTop(2, Unit.Millimetre).Text(ch.Label).FontSize(20).Bold().LineHeight(1.3f);
        if (ch.Sub != null) col.Item().PaddingTop(1, Unit.Millimetre).Text(ch.Sub).FontSize(12).FontColor(Gray).LineHeight(1.4f);
        col.Item().PaddingTop(6, Unit.Millimetre).PaddingBottom(9, Unit.Millimetre).Width(14, Unit.Millimetre).LineHorizontal(0.8f).LineColor(Ink);

        foreach (var b in ch.Blocks) Render(col, b, ch, prep);
    });
});

static void Render(ColumnDescriptor col, Block b, Chapter ch, Func<string, bool, string> prep)
{
    switch (b)
    {
        case Heading h when h.Level == 2:
            col.Item().EnsureSpace(75).PaddingTop(7, Unit.Millimetre).PaddingBottom(3, Unit.Millimetre)
                .Text(h.Text).FontSize(12).Bold().LineHeight(1.4f);
            break;
        case Heading h:
            col.Item().EnsureSpace(60).PaddingTop(5, Unit.Millimetre).PaddingBottom(1.5f, Unit.Millimetre)
                .Text(t => Inline(t, h.Text, 10.5f, bold: true));
            break;
        case Para para:
            col.Item().PaddingBottom(2.6f, Unit.Millimetre).Text(t => { t.Justify(); Inline(t, para.Text, 9.8f); });
            break;
        case Bullets bl:
            col.Item().PaddingBottom(2.6f, Unit.Millimetre).Column(c =>
            {
                foreach (var (lvl, txt) in bl.Items)
                    c.Item().PaddingLeft(lvl * 4, Unit.Millimetre).Row(r =>
                    {
                        r.ConstantItem(4, Unit.Millimetre).Text("·").FontColor(Gray);
                        r.RelativeItem().Text(t => Inline(t, txt, 9.3f));
                    });
            });
            break;
        case Quote q:
            col.Item().PaddingVertical(2, Unit.Millimetre).BorderLeft(1.2f).BorderColor(Rule).PaddingLeft(4, Unit.Millimetre).Column(c =>
            {
                foreach (var qb in q.Inner)
                    if (qb is Bullets qbl)
                        foreach (var (lvl, txt) in qbl.Items)
                            c.Item().PaddingLeft(lvl * 4, Unit.Millimetre).Row(r =>
                            {
                                r.ConstantItem(4, Unit.Millimetre).Text("·").FontColor(Gray);
                                r.RelativeItem().Text(t => Inline(t, txt, 8.8f, color: "#555555"));
                            });
                    else if (qb is Para qp)
                        c.Item().PaddingBottom(1.2f, Unit.Millimetre).Text(t => Inline(t, qp.Text, 8.8f, color: "#555555"));
            });
            break;
        case TableB tb:
            col.Item().PaddingVertical(2, Unit.Millimetre).Table(t =>
            {
                t.ColumnsDefinition(cd => { foreach (var w in tb.Widths) cd.RelativeColumn(w); });
                foreach (var hcell in tb.Head)
                    t.Cell().BorderBottom(0.8f).BorderColor(Ink).PaddingVertical(1.2f, Unit.Millimetre).PaddingRight(1.5f, Unit.Millimetre)
                        .Text(hcell).FontSize(7.8f).FontColor(Gray).LineHeight(1.3f);
                foreach (var row in tb.Rows)
                    foreach (var cell in row)
                        t.Cell().BorderBottom(0.4f).BorderColor(Rule).PaddingVertical(1.4f, Unit.Millimetre).PaddingRight(1.5f, Unit.Millimetre)
                            .Text(x => Inline(x, cell, 8.3f, lineHeight: 1.4f));
            });
            break;
        case Rule_:
            col.Item().PaddingVertical(4, Unit.Millimetre).AlignCenter().Text("·  ·  ·").FontColor(Gray);
            break;
        case Photo ph when ph.File != ch.Opener:
            var path = prep(ph.File, false);
            col.Item().PaddingTop(2, Unit.Millimetre).PaddingBottom(4, Unit.Millimetre).ShowEntire().Column(c =>
            {
                c.Item().MaxHeight(92, Unit.Millimetre).AlignCenter().Image(path).FitArea();
                if (ph.Caption.Length > 0)
                    c.Item().PaddingTop(1.5f, Unit.Millimetre).AlignCenter().Text(ph.Caption).FontSize(7.5f).FontColor(Gray);
            });
            break;
    }
}

// **굵게** 만 처리
static void Inline(TextDescriptor t, string s, float size, bool bold = false, string? color = null, float lineHeight = 1.8f)
{
    t.DefaultTextStyle(x => { x = x.FontSize(size).LineHeight(lineHeight); if (color != null) x = x.FontColor(color); return bold ? x.Bold() : x; });
    var parts = s.Split("**");
    for (int i = 0; i < parts.Length; i++)
    {
        if (parts[i].Length == 0) continue;
        var span = t.Span(parts[i]);
        if (i % 2 == 1) span.Bold();
    }
}

static int PdfPageCount(byte[] pdf)
{
    var s = System.Text.Encoding.Latin1.GetString(pdf);
    return Regex.Matches(s, @"/Type\s*/Page(?![s\w])").Count;
}

// ───────── 원고 읽기 (필요한 만큼의 마크다운) ─────────

abstract record Block;
record Heading(int Level, string Text) : Block;
record Para(string Text) : Block;
record Bullets(List<(int, string)> Items) : Block;
record Quote(List<Block> Inner) : Block;
record TableB(string[] Head, List<string[]> Rows, float[] Widths) : Block;
record Rule_ : Block;
record Photo(string File, string Caption) : Block;

class Chapter
{
    public int Number; public string Label = ""; public string? Sub; public string Opener = "";
    public List<Block> Blocks = new();

    public static Chapter Load(string path, int number, string opener)
    {
        var ch = new Chapter { Number = number, Opener = opener };
        var lines = File.ReadAllLines(path);
        ch.Blocks = Parse(lines, ch);
        return ch;
    }

    static List<Block> Parse(IList<string> lines, Chapter? ch)
    {
        var blocks = new List<Block>();
        for (int i = 0; i < lines.Count; i++)
        {
            var l = lines[i].TrimEnd();
            if (l.Length == 0) continue;
            if (l.StartsWith("# ") && ch != null)
            {
                var title = l[2..].Trim();
                var k = title.IndexOf(" — ");
                ch.Label = k < 0 ? title : title[..k];
                ch.Sub = k < 0 ? null : title[(k + 3)..];
            }
            else if (l.StartsWith("### ")) blocks.Add(new Heading(3, l[4..].Trim()));
            else if (l.StartsWith("## ")) blocks.Add(new Heading(2, l[3..].Trim()));
            else if (l == "---") blocks.Add(new Rule_());
            else if (l.StartsWith("[사진:"))
            {
                var m = Regex.Match(l, @"^\[사진:\s*([^\s\]]+)\s*(?:—\s*(.*))?\]$");
                var cap = Regex.Replace(m.Groups[2].Value, @"\s*\(.*?\)\s*$", "").Trim();
                blocks.Add(new Photo(m.Groups[1].Value + ".jpg", cap));
            }
            else if (l.StartsWith(">"))
            {
                var inner = new List<string>();
                while (i < lines.Count && lines[i].StartsWith(">")) { inner.Add(lines[i].TrimStart('>').TrimStart()); i++; }
                i--;
                blocks.Add(new Quote(Parse(inner, null)));
            }
            else if (l.StartsWith("|"))
            {
                var rows = new List<string[]>();
                while (i < lines.Count && lines[i].StartsWith("|"))
                {
                    var cells = lines[i].Trim().Trim('|').Split('|').Select(c => c.Trim()).ToArray();
                    if (!cells.All(c => Regex.IsMatch(c, @"^:?-+:?$"))) rows.Add(cells);
                    i++;
                }
                i--;
                var n = rows[0].Length;
                var widths = Enumerable.Range(0, n).Select(c => (float)Math.Clamp(rows.Max(r => c < r.Length ? r[c].Length : 0), 4, 22)).ToArray();
                blocks.Add(new TableB(rows[0], rows.Skip(1).ToList(), widths));
            }
            else if (Regex.IsMatch(l, @"^\s*- "))
            {
                var items = new List<(int, string)>();
                while (i < lines.Count && Regex.IsMatch(lines[i], @"^\s*- "))
                {
                    var lvl = (lines[i].Length - lines[i].TrimStart().Length) / 2;
                    items.Add((lvl, lines[i].TrimStart()[2..].Trim()));
                    i++;
                }
                i--;
                blocks.Add(new Bullets(items));
            }
            else blocks.Add(new Para(l.Trim()));
        }
        return blocks;
    }
}
