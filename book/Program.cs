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

// ── 표지: dotnet run -- --cover ──
// 부크크 날개 있는 A5 표지: 뒷날개 100 | 뒷표지 148 | 책등 SPINE | 앞표지 148 | 앞날개 100, 사방 재단 여유 3mm
if (args.Contains("--cover"))
{
    float spine = float.Parse(Environment.GetEnvironmentVariable("OSAKA_SPINE") ?? "18.1", System.Globalization.CultureInfo.InvariantCulture);
    const float Flap = 100;
    float fullW = Bleed + Flap + TrimW + spine + TrimW + Flap + Bleed, fullH = TrimH + 2 * Bleed;
    float photoW = TrimW + spine + TrimW;                // 뒷표지~앞표지
    const string Deep = "#23463F", Paper = "#F4F1EA", Dark = "#1D2B33";

    // 오사카성 파노라마를 뒷표지·책등·앞표지 비율로 자른다 (천수각이 앞표지 오른쪽에 오도록)
    var pano = Path.Combine(photoDir, "2일차", "20261213_124700.jpg");
    var coverImg = Path.Combine(cache, "cover_pano.jpg");
    using (var img = SixLabors.ImageSharp.Image.Load(pano))
    {
        img.Mutate(x => x.AutoOrient());
        int cropW = (int)Math.Round(img.Height * photoW / fullH);
        int castleX = (int)(img.Width * 0.878);                 // 천수각 중심
        float frontRel = (TrimW + spine + TrimW * 0.64f) / photoW; // 앞표지 64% 지점
        int x0 = Math.Clamp((int)(castleX - frontRel * cropW), 0, img.Width - cropW);
        img.Mutate(x => x.Crop(new SixLabors.ImageSharp.Rectangle(x0, 0, cropW, img.Height)));
        img.Metadata.ExifProfile = null;
        img.SaveAsJpeg(coverImg, new JpegEncoder { Quality = 92 });
        Console.WriteLine($"파노라마 {cropW}×{img.Height}px → {photoW}×{fullH}mm ≈ {img.Height / (fullH / 25.4):0}dpi");
    }

    // 표지 글꼴: 나눔명조
    foreach (var w in new[] { "Regular", "Bold" })
        QuestPDF.Drawing.FontManager.RegisterFontWithCustomName("Nanum Myeongjo Cover", File.OpenRead(Path.Combine(home, "Downloads", "hangul-font", "ref", $"NanumMyeongjo-{w}.ttf")));

    var cover = Document.Create(d => d.Page(pg =>
    {
        pg.Size(new PageSize(fullW, fullH, Unit.Millimetre));
        pg.Margin(0);
        pg.DefaultTextStyle(x => x.FontFamily("Nanum Myeongjo Cover").FontColor(Dark));
        pg.Content().Row(row =>
        {
            // 뒷날개: 사흘의 길
            row.ConstantItem(Bleed + Flap, Unit.Millimetre).Background(Deep)
                .PaddingLeft(Bleed + 14, Unit.Millimetre).PaddingRight(12, Unit.Millimetre).PaddingTop(Bleed + 26, Unit.Millimetre)
                .Column(c =>
                {
                    c.Item().Text("사흘의 길").FontSize(12).Bold().FontColor(Paper);
                    c.Item().PaddingTop(3, Unit.Millimetre).PaddingBottom(7, Unit.Millimetre).Width(10, Unit.Millimetre).LineHorizontal(0.6f).LineColor(Paper);
                    foreach (var (day, route) in new[] {
                        ("1일차 · 12월 12일", "김해공항 → 간사이공항 → 난바 → 덴포잔 → 가이유칸"),
                        ("2일차 · 12월 13일", "구로몬 시장 → 오사카성 → 덴마바시 → 도톤보리"),
                        ("3일차 · 12월 14일", "에비스초 → 신사이바시 → 난바 → 간사이공항") })
                    {
                        c.Item().Text(day).FontSize(8.5f).FontColor("#B9CFC8");
                        c.Item().PaddingTop(1.5f, Unit.Millimetre).PaddingBottom(7, Unit.Millimetre).Text(route).FontSize(9.5f).LineHeight(1.7f).FontColor(Paper);
                    }
                });

            // 뒷표지 + 책등 + 앞표지: 파노라마 한 장
            row.ConstantItem(photoW, Unit.Millimetre).Layers(l =>
            {
                l.Layer().Image(coverImg).FitUnproportionally();
                l.PrimaryLayer().Row(r =>
                {
                    // 뒷표지: 하늘 쪽에 글
                    r.ConstantItem(TrimW, Unit.Millimetre).PaddingHorizontal(16, Unit.Millimetre).PaddingTop(Bleed + 20, Unit.Millimetre).Column(c =>
                    {
                        foreach (var line in new[] { "기록장 스무 쪽을 들고 갔다.", "한 글자도 쓰지 못하고 돌아왔다.", "쓸 시간이 없을 만큼 재미있었다.", "그게 증거다." })
                            c.Item().Text(line).FontSize(11.5f).Bold().LineHeight(1.75f);
                        c.Item().PaddingTop(6, Unit.Millimetre).Text("새벽 네 시의 캐리어, 내가 태어난 날의 신문, 고래상어 앞에서 나온 '와', 인형뽑기 가게의 3분. 사진 108장으로 되살린 오사카 사흘의 기록.")
                            .FontSize(8.8f).LineHeight(1.75f);
                    });
                    // 책등
                    r.ConstantItem(spine, Unit.Millimetre).Background(Deep).PaddingTop(Bleed + 22, Unit.Millimetre).AlignCenter()
                        .RotateRight().Text(t =>
                        {
                            t.Span("오사카, 사흘").FontSize(15).Bold().FontColor(Paper).LetterSpacing(0.12f);
                            t.Span("      이윤재").FontSize(10).FontColor(Paper);
                        });
                    // 앞표지: 왼쪽 위 하늘에 제목, 천수각은 오른쪽
                    r.ConstantItem(TrimW, Unit.Millimetre).PaddingLeft(15, Unit.Millimetre).PaddingTop(Bleed + 18, Unit.Millimetre).Column(c =>
                    {
                        c.Item().Text("OSAKA").FontSize(9.5f).LetterSpacing(0.4f);
                        c.Item().PaddingTop(3, Unit.Millimetre).Text("오사카,").FontSize(34).Bold().LineHeight(1.15f);
                        c.Item().Text("사흘").FontSize(34).Bold().LineHeight(1.15f);
                        c.Item().PaddingTop(4, Unit.Millimetre).Width(12, Unit.Millimetre).LineHorizontal(0.8f).LineColor(Dark);
                        c.Item().PaddingTop(4, Unit.Millimetre).Text("에세이 여행기").FontSize(10.5f);
                        c.Item().PaddingTop(2, Unit.Millimetre).Text("저자 이윤재").FontSize(10.5f);
                    });
                });
            });

            // 앞날개: 이 책에 대하여
            row.ConstantItem(Flap + Bleed, Unit.Millimetre).Background(Deep)
                .PaddingLeft(14, Unit.Millimetre).PaddingRight(Bleed + 14, Unit.Millimetre).PaddingTop(Bleed + 26, Unit.Millimetre)
                .Column(c =>
                {
                    c.Item().Text("이 책에 대하여").FontSize(12).Bold().FontColor(Paper);
                    c.Item().PaddingTop(3, Unit.Millimetre).PaddingBottom(7, Unit.Millimetre).Width(10, Unit.Millimetre).LineHorizontal(0.6f).LineColor(Paper);
                    foreach (var para in new[] {
                        "2026년 12월, 두 가족 일곱 명이 오사카에서 보낸 사흘.",
                        "매일 밤 쓰려고 만든 기록장은 끝내 비어 있었다. 그래서 휴대폰에 남은 사진 108장의 시간과 장소를 따라가며, 그 사흘을 다시 썼다.",
                        "갔던 곳마다 '알고 보니'를 붙여 오사카의 역사와 이야기를 담았다. 책 끝에는 여행에서 만난 일본어로 엮은 JLPT N3 공부 노트가 있다." })
                        c.Item().PaddingBottom(4, Unit.Millimetre).Text(para).FontSize(9.3f).LineHeight(1.75f).FontColor(Paper);
                });
        });
    }));
    var coverOut = Path.Combine(outDir, "오사카_사흘_표지_A5.pdf");
    cover.GeneratePdf(coverOut);
    Console.WriteLine($"{coverOut}\n표지 {fullW}×{fullH}mm, 책등 {spine}mm");
    return;
}

// ── 장 목록: 원고 파일, 여는 사진 ──
var chapters = new (string file, string opener)[]
{
    ("01_떠나기전.md",   "1일차/20261212_042236.jpg"),
    ("02_1일차.md",      "1일차/20261212_163224.jpg"),
    ("03_2일차.md",      "2일차/20261213_103633.jpg"),
    ("04_3일차.md",      "3일차/20261214_173547.jpg"),
    ("05_돌아와서.md",   "3일차/20261214_170236.jpg"),
    // 부록: 여는 사진 없이 홀수 쪽에서 시작
    ("10_부록_사흘의시간표.md", ""),
    ("11_부록_일본어노트.md", ""),
    ("17_부록_여행회화.md", ""),
    ("12_부록_여행단어장.md", ""),
    ("18_부록_동사활용표.md", ""),
    ("13_부록_문법노트.md", ""),
    ("14_부록_한자노트.md", ""),
    ("19_부록_가타카나노트.md", ""),
    ("15_부록_연습문제.md", ""),
    ("16_부록_정답과풀이.md", ""),
    ("20_부록_연습문제2.md", ""),
    ("21_부록_N3단어.md", ""),
};
const int TargetPages = 300; // 사용자 요청: 정확히 300쪽

int chapNo = 0, appNo = 0;
var parsed = chapters.Select(c =>
{
    bool app = c.opener == "";
    var ch = Chapter.Load(Path.Combine(root, "원고", c.file), app ? ++appNo : ++chapNo, c.opener);
    ch.Kicker = app ? $"부록 {ch.Number}" : $"{ch.Number}장";
    return ch;
}).ToList();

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
    bool hasOpener = parsed[i].Opener != "";
    // 여는 사진은 짝수 쪽, 본문은 홀수 쪽에서
    bool blank = hasOpener ? (p + 1) % 2 != 0 : (p + 1) % 2 == 0;
    if (blank) p++;
    int opener = hasOpener ? p + 1 : 0, start = hasOpener ? p + 2 : p + 1;
    plan.Add((blank, opener, start));
    p = start + bodyPages[i] - 1;
}

// ── 2차: 책 전체 ──
int contentEnd = p, fix = 0;
Document MakeDoc() => Document.Create(d =>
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
        pg.DefaultTextStyle(x => x.FontFamily(Font, "Noto Serif JP").LineHeight(1.25f).FontColor(Ink));
        pg.Content().Column(col =>
        {
            col.Item().Height(4, Unit.Millimetre);
            col.Item().PaddingBottom(6, Unit.Millimetre).Text("차례").FontSize(16).Bold();
            for (int i = 0; i < parsed.Count; i++)
            {
                var ch = parsed[i];
                if (ch.Opener == "" && ch.Number == 1)
                    col.Item().PaddingTop(4, Unit.Millimetre).PaddingBottom(3, Unit.Millimetre).Text("부록 — 오사카에서 배우는 일본어").FontSize(9).FontColor(Gray);
                bool appx = ch.Opener == "";
                col.Item().PaddingBottom(appx ? 2.2f : 4f, Unit.Millimetre).Row(r =>
                {
                    r.ConstantItem(9, Unit.Millimetre).Text(ch.Opener == "" ? "" : $"{ch.Number}").FontSize(10).FontColor(Gray);
                    r.RelativeItem().Text(t =>
                    {
                        t.Span(ch.Label).FontSize(appx ? 9.5f : 11).Bold();
                        if (ch.Sub != null && !appx) t.Span("   " + ch.Sub).FontSize(9).FontColor(Gray);
                    });
                    r.ConstantItem(12, Unit.Millimetre).AlignRight().Text($"{plan[i].startPage}").FontSize(appx ? 9 : 10);
                });
            }
            col.Item().PaddingTop(3, Unit.Millimetre).Row(r =>
            {
                r.ConstantItem(9, Unit.Millimetre).Text("");
                r.RelativeItem().Text("나의 기록").FontSize(9.5f).Bold();
                r.ConstantItem(12, Unit.Millimetre).AlignRight().Text($"{contentEnd + 1}").FontSize(9);
            });
        });
    });

    for (int i = 0; i < parsed.Count; i++)
    {
        var ch = parsed[i];
        if (plan[i].blankBefore) Blank(d);
        if (ch.Opener != "")
        {
            // 여는 사진 (재단 여유까지 꽉 채움)
            var full = Prep(ch.Opener, true);
            d.Page(pg =>
            {
                pg.Size(PageA5);
                pg.Margin(0);
                pg.Content().Image(full).FitArea();
            });
        }
        BodyPages(d, ch, Prep, numbered: true);
    }
    // 정확히 300쪽: 남는 쪽은 '나의 기록' 줄 노트로 채운다 (비어 있던 기록장의 두 번째 기회)
    int memo = TargetPages - contentEnd - 1 + fix; // 마지막 쪽은 판권
    if (memo < 0) throw new Exception($"본문이 {p}쪽으로 {TargetPages}쪽을 넘는다");
    for (int k = 0; k < memo; k++)
    {
        bool first = k == 0;
        d.Page(pg =>
        {
            Setup(pg, true);
            pg.Footer().Height(9, Unit.Millimetre).AlignBottom().AlignCenter().Text(t => t.CurrentPageNumber().FontSize(8).FontColor(Gray));
            pg.Content().Column(col =>
            {
                if (first)
                {
                    col.Item().Text("나의 기록").FontSize(14).Bold();
                    col.Item().PaddingTop(2, Unit.Millimetre).PaddingBottom(4, Unit.Millimetre)
                        .Text("기록장은 비어 있었다. 다음 여행에서는 여기에 쓴다.").FontSize(8.5f).FontColor(Gray);
                }
                else col.Item().Height(10, Unit.Millimetre).Text("날짜 ____________   장소 ________________").FontSize(8).FontColor(Gray);
                for (int ln = 0; ln < (first ? 16 : 18); ln++)
                    col.Item().Height(8.5f, Unit.Millimetre).AlignBottom().LineHorizontal(0.4f).LineColor(Rule);
            });
        });
    }
    // 300. 판권
    d.Page(pg =>
    {
        Setup(pg, true);
        pg.Content().AlignBottom().Column(col =>
        {
            col.Item().PaddingBottom(5, Unit.Millimetre).Text("오사카, 사흘").FontSize(13).Bold();
            col.Item().PaddingBottom(4, Unit.Millimetre).Width(10, Unit.Millimetre).LineHorizontal(0.6f).LineColor(Ink);
            foreach (var (k, v) in new[] {
                ("초판 1쇄", "2026년 12월"),
                ("지은이", "이윤재"),
                ("여행", "2026년 12월 12~14일, 오사카"),
                ("글꼴", "본문 Noto Serif KR · Noto Serif JP, 표지 나눔명조"),
                ("만든 곳", "부크크 (bookk.co.kr)") })
                col.Item().PaddingBottom(1.2f, Unit.Millimetre).Row(r =>
                {
                    r.ConstantItem(20, Unit.Millimetre).Text(k).FontSize(8.5f).FontColor(Gray);
                    r.RelativeItem().Text(v).FontSize(8.5f);
                });
            col.Item().PaddingTop(5, Unit.Millimetre).Text("ⓒ 이윤재, 2026").FontSize(8.5f);
            col.Item().PaddingTop(1.5f, Unit.Millimetre).Text("이 책의 글과 사진은 저작권법의 보호를 받습니다. 저자의 허락 없이 옮겨 싣거나 복제할 수 없습니다.").FontSize(7.8f).FontColor(Gray).LineHeight(1.6f);
            col.Item().PaddingTop(1.5f, Unit.Millimetre).Text("책 속 '알고 보니'의 내용은 2026년 12월을 기준으로 정리했습니다. 요금과 운영 정보는 바뀔 수 있습니다.").FontSize(7.8f).FontColor(Gray).LineHeight(1.6f);
        });
    });
});
contentEnd = p;

var outPath = Path.Combine(outDir, "오사카_사흘_내지_A5.pdf");
// 장별로 따로 센 쪽수와 합친 쪽수가 어긋날 수 있어서, 정확히 300쪽이 될 때까지 노트 쪽 수를 고친다
byte[] pdfBytes = MakeDoc().GeneratePdf();
for (int tries = 0; tries < 3 && PdfPageCount(pdfBytes) != TargetPages; tries++)
{
    fix += TargetPages - PdfPageCount(pdfBytes);
    pdfBytes = MakeDoc().GeneratePdf();
}
File.WriteAllBytes(outPath, pdfBytes);
p = PdfPageCount(pdfBytes);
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
    pg.DefaultTextStyle(x => x.FontFamily(Font, "Noto Serif JP").FontSize(10.3f).LineHeight(1.85f).FontColor(Ink));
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
        col.Item().Text(ch.Kicker).FontSize(9).FontColor(Gray).LetterSpacing(0.15f);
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
            col.Item().PaddingBottom(2.6f, Unit.Millimetre).Text(t => { t.Justify(); Inline(t, para.Text, 10.3f, lineHeight: 1.85f); });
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
                        .Text(hcell).FontSize(8f).FontColor(Gray).LineHeight(1.3f);
                foreach (var row in tb.Rows)
                    foreach (var cell in row)
                        t.Cell().BorderBottom(0.4f).BorderColor(Rule).PaddingVertical(1.4f, Unit.Millimetre).PaddingRight(1.5f, Unit.Millimetre)
                            .Text(x => Inline(x, cell, 8.7f, lineHeight: 1.45f));
            });
            break;
        case Box bx:
            col.Item().EnsureSpace(110).PaddingTop(2, Unit.Millimetre).PaddingBottom(4.5f, Unit.Millimetre).Background("#F1EEE6")
                .Padding(4.5f, Unit.Millimetre).Column(c =>
            {
                c.Item().Text("알고 보니").FontSize(7.2f).FontColor("#8A7A5C").LetterSpacing(0.15f);
                c.Item().PaddingTop(0.8f, Unit.Millimetre).PaddingBottom(2, Unit.Millimetre).Text(bx.Title).FontSize(10.2f).Bold().LineHeight(1.35f);
                foreach (var ib in bx.Inner)
                    if (ib is Para ip)
                        c.Item().PaddingBottom(1.8f, Unit.Millimetre).Text(t => { t.Justify(); Inline(t, ip.Text, 9.2f, lineHeight: 1.8f); });
                    else Render(c, ib, ch, prep);
            });
            break;
        case Gallery g:
            var gp = prep(g.File, false);
            col.Item().PageBreak();
            col.Item().Height(6, Unit.Millimetre);
            col.Item().Height(140, Unit.Millimetre).AlignMiddle().AlignCenter().Image(gp).FitArea();
            if (g.Caption.Length > 0)
                col.Item().PaddingTop(4, Unit.Millimetre).AlignCenter().Text(g.Caption).FontSize(8.5f).FontColor(Gray);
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
record Box(string Title, List<Block> Inner) : Block;
record Gallery(string File, string Caption) : Block;

class Chapter
{
    public int Number; public string Kicker = ""; public string Label = ""; public string? Sub; public string Opener = "";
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
            else if (l.StartsWith(":::") && l.Length > 3)
            {
                var title = Regex.Replace(l[3..].Trim(), @"^알고 보니\s*", "");
                var inner = new List<string>();
                i++;
                while (i < lines.Count && lines[i].Trim() != ":::") { inner.Add(lines[i]); i++; }
                blocks.Add(new Box(title, Parse(inner, null)));
            }
            else if (l.StartsWith("[화보:"))
            {
                var m = Regex.Match(l, @"^\[화보:\s*([^\s\]]+)\s*(?:—\s*(.*))?\]$");
                blocks.Add(new Gallery(m.Groups[1].Value + ".jpg", m.Groups[2].Value.Trim()));
            }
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
                static int W(string x) => x.Sum(ch => ch > 0x2E80 ? 2 : 1);
                var widths = Enumerable.Range(0, n).Select(c => (float)Math.Clamp(rows.Max(r => c < r.Length ? W(r[c]) : 0), 6, 40)).ToArray();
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
            else blocks.Add(new Para(Regex.Replace(l.Trim(), @"^(\d+)\\\.", "$1.")));
        }
        return blocks;
    }
}
