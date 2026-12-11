// 오사카 여행 기록장 (A4, 20쪽, 열제본용) — dotnet run → ..\오사카_기록장_A4.pdf
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

QuestPDF.Settings.License = LicenseType.Community;

var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
foreach (var fp in new[] {
    Path.Combine(home, "Downloads", "ssayuz-factory", "fonts", "NotoSerifKR-Regular.ttf"),
    Path.Combine(home, "Downloads", "ssayuz-factory", "fonts", "NotoSerifKR-Bold.ttf"),
    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "yumin.ttf"),
})
    if (File.Exists(fp)) QuestPDF.Drawing.FontManager.RegisterFontFromStream(File.OpenRead(fp));

const string Accent = "#B5462E";
const string Line = "#C8C8C8";
const string Gray = "#7A7A7A";

var outPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "오사카_기록장_A4.pdf"));

Document.Create(doc =>
{
    // 1. 속표지
    Page(doc, null, c => c.Column(col =>
    {
        col.Item().Height(70, Unit.Millimetre);
        col.Item().AlignCenter().Text("大阪").FontSize(14).FontColor(Accent).LetterSpacing(0.4f);
        col.Item().Height(6, Unit.Millimetre);
        col.Item().AlignCenter().Text("오사카, 사흘").FontSize(36).Bold();
        col.Item().Height(4, Unit.Millimetre);
        col.Item().AlignCenter().Text("여행 기록장").FontSize(16).FontColor(Gray);
        col.Item().Height(60, Unit.Millimetre);
        col.Item().PaddingHorizontal(35, Unit.Millimetre).Column(f =>
        {
            Field(f, "이름");
            Field(f, "날짜", "2026.  12.  12.   —   2026.  12.        .");
            Field(f, "숙소");
        });
        col.Item().Height(25, Unit.Millimetre);
        col.Item().AlignCenter().Text("잊어버리기 전에, 그날 밤에 적는다.").FontSize(10).Italic().FontColor(Gray);
    }));

    // 2. 쓰는 법 + 일정
    Page(doc, "쓰는 법", c => c.Column(col =>
    {
        Title(col, "쓰는 법", "하루 10분, 자기 전에");
        foreach (var t in new[] {
            "잘 쓰려고 하지 않는다. 단어만 적어도 된다. 문장은 돌아와서 만든다.",
            "장면 셋은 ‘무엇을 했나’보다 ‘무엇이 보였나, 들렸나, 냄새가 났나’로.",
            "그때 든 생각은 한 줄이라도 꼭. 이게 책의 알맹이가 된다.",
            "일본어로 말한 것, 들은 것, 간판·메뉴에서 본 글자는 그 자리에서 바로.",
            "영수증·입장권·스티커는 버리지 말고 그날 자유 쪽에 붙인다.",
            "사진은 많이 찍는다. 고르는 건 나중에.",
        })
            col.Item().PaddingBottom(4, Unit.Millimetre).Row(r =>
            {
                r.ConstantItem(6, Unit.Millimetre).Text("·").FontColor(Accent).Bold();
                r.RelativeItem().Text(t).FontSize(11).LineHeight(1.5f);
            });

        col.Item().Height(8, Unit.Millimetre);
        Title(col, "사흘 일정", "미리 적어 두고, 바뀌면 고친다");
        for (int d = 1; d <= 3; d++)
        {
            col.Item().PaddingTop(3, Unit.Millimetre).Text($"{d}일차   12월      일 (    )").FontSize(11).Bold().FontColor(Accent);
            col.Item().Height(32, Unit.Millimetre).Element(Ruled);
        }
    }));

    // (떠나기 전은 기록장에 넣지 않음 — 출발 전날 Claude와 대화로 씀)

    // 4. 여행 일본어 수첩
    Page(doc, "여행 일본어", c => c.Column(col =>
    {
        Title(col, "여행 일본어 수첩", "말해 본 것에 ○ 표시하기");
        var phrases = new (string jp, string ko)[] {
            ("すみません", "저기요 / 실례합니다"),
            ("これをください", "이거 주세요"),
            ("いくらですか", "얼마예요?"),
            ("〜はどこですか", "~는 어디예요?"),
            ("〜までどうやって行きますか", "~까지 어떻게 가요?"),
            ("この電車は〜に止まりますか", "이 전철 ~에 서요?"),
            ("二人です / 一人です", "두 명이에요 / 한 명이에요"),
            ("おすすめは何ですか", "추천 메뉴는 뭐예요?"),
            ("韓国語のメニューはありますか", "한국어 메뉴 있어요?"),
            ("店内で / 持ち帰りで", "먹고 갈게요 / 포장이요"),
            ("カードで払えますか", "카드로 낼 수 있어요?"),
            ("袋はいりません", "봉투는 필요 없어요"),
            ("お会計お願いします", "계산 부탁합니다"),
            ("写真を撮ってもいいですか", "사진 찍어도 돼요?"),
            ("もう一度お願いします", "한 번 더 말해 주세요"),
            ("ゆっくり話してください", "천천히 말해 주세요"),
            ("大丈夫です", "괜찮아요"),
            ("ごちそうさまでした", "잘 먹었습니다"),
        };
        col.Item().Table(t =>
        {
            t.ColumnsDefinition(cd => { cd.ConstantColumn(8, Unit.Millimetre); cd.RelativeColumn(1.15f); cd.RelativeColumn(); });
            foreach (var (jp, ko) in phrases)
            {
                t.Cell().BorderBottom(0.5f).BorderColor(Line).PaddingVertical(2.2f, Unit.Millimetre).AlignMiddle()
                    .Width(4, Unit.Millimetre).Height(4, Unit.Millimetre).Border(0.7f).BorderColor(Gray);
                t.Cell().BorderBottom(0.5f).BorderColor(Line).PaddingVertical(2.2f, Unit.Millimetre).Text(jp).FontSize(11.5f);
                t.Cell().BorderBottom(0.5f).BorderColor(Line).PaddingVertical(2.2f, Unit.Millimetre).Text(ko).FontSize(10.5f).FontColor(Gray);
            }
        });
        col.Item().PaddingTop(7, Unit.Millimetre).Background("#F6EEEB").Padding(4, Unit.Millimetre).Column(b =>
        {
            b.Item().Text("오사카 말 (関西弁) — 들리면 □에 ○").FontSize(11).Bold().FontColor(Accent);
            b.Item().PaddingTop(2, Unit.Millimetre).Text(t =>
            {
                t.DefaultTextStyle(x => x.FontSize(10.5f).LineHeight(1.7f));
                t.Span("□ おおきに"); t.Span("  고마워요      ").FontColor(Gray);
                t.Span("□ めっちゃ"); t.Span("  엄청      ").FontColor(Gray);
                t.Span("□ ほんま"); t.Span("  정말\n").FontColor(Gray);
                t.Span("□ あかん"); t.Span("  안 돼      ").FontColor(Gray);
                t.Span("□ なんでやねん"); t.Span("  왜 그러는데 (태클)      ").FontColor(Gray);
                t.Span("□ 〜へん"); t.Span("  ~안 해 (〜ない)").FontColor(Gray);
            });
        });
    }));

    // 5–19. 하루 다섯 쪽 × 3
    for (int d = 1; d <= 3; d++)
    {
        var tag = $"{d}일차";

        // a. 하루 개요 + 동선
        Page(doc, tag, c => c.Column(col =>
        {
            col.Item().Text(t => { t.Span($"{d}").FontSize(40).Bold().FontColor(Accent); t.Span(" 일차").FontSize(18).Bold(); });
            col.Item().PaddingTop(3, Unit.Millimetre).Row(r =>
            {
                r.RelativeItem().Element(x => Box(x, "날짜", "12월      일 (    )"));
                r.ConstantItem(4, Unit.Millimetre);
                r.RelativeItem().Element(x => Box(x, "날씨", "맑음 · 흐림 · 비        °C"));
                r.ConstantItem(4, Unit.Millimetre);
                r.RelativeItem().Element(x => Box(x, "기분", "최고 · 좋음 · 보통 · 지침"));
            });
            col.Item().Height(7, Unit.Millimetre);
            Title(col, "오늘의 동선", "시간 · 장소 · 한마디");
            col.Item().Table(t =>
            {
                t.ColumnsDefinition(cd => { cd.ConstantColumn(20, Unit.Millimetre); cd.RelativeColumn(1); cd.RelativeColumn(1.6f); });
                foreach (var h in new[] { "시간", "장소", "한마디" })
                    t.Cell().BorderBottom(1).BorderColor(Accent).PaddingBottom(1.5f, Unit.Millimetre).Text(h).FontSize(9).FontColor(Gray);
                for (int i = 0; i < 14 * 3; i++)
                    t.Cell().Height(10.5f, Unit.Millimetre).BorderBottom(0.5f).BorderColor(Line)
                        .BorderLeft(i % 3 == 0 ? 0 : 0.5f).BorderColor(Line);
            });
        }));

        // b. 장면 셋
        Page(doc, tag, c => c.Column(col =>
        {
            Title(col, "오늘의 장면 셋", "보인 것, 들린 것, 냄새, 온도");
            for (int i = 1; i <= 3; i++)
            {
                col.Item().PaddingTop(2, Unit.Millimetre).Text(t =>
                {
                    t.Span($"장면 {i}   ").FontSize(11).Bold().FontColor(Accent);
                    t.Span("어디서 · 언제 : ").FontSize(9).FontColor(Gray);
                });
                col.Item().Height(42, Unit.Millimetre).Element(Ruled);
                col.Item().PaddingBottom(4, Unit.Millimetre).Row(r =>
                {
                    r.ConstantItem(26, Unit.Millimetre).PaddingTop(2, Unit.Millimetre).Text("→ 그때 든 생각").FontSize(9).FontColor(Accent);
                    r.RelativeItem().Height(16, Unit.Millimetre).Element(Ruled);
                });
            }
        }));

        // c. 먹은 것 · 산 것
        Page(doc, tag, c => c.Column(col =>
        {
            Title(col, "먹은 것", "가게 이름 · 메뉴 · 값 · 맛 한 줄");
            Grid(col, new[] { "가게", "메뉴", "값", "맛은?" }, new[] { 1f, 1f, 0.45f, 1.6f }, 8);
            col.Item().Height(8, Unit.Millimetre);
            Title(col, "산 것", "기념품, 편의점, 약국…");
            Grid(col, new[] { "무엇", "어디서", "값", "누구 줄 것 / 왜" }, new[] { 1f, 1f, 0.45f, 1.6f }, 6);
            col.Item().Height(8, Unit.Millimetre);
            col.Item().Row(r =>
            {
                r.RelativeItem().Element(x => Box(x, "오늘 쓴 돈", "¥"));
                r.ConstantItem(4, Unit.Millimetre);
                r.RelativeItem(2).Element(x => Box(x, "오늘 제일 맛있었던 것", ""));
            });
        }));

        // d. 일본어
        Page(doc, tag, c => c.Column(col =>
        {
            Title(col, "오늘의 일본어", "말한 것 · 들은 것 · 본 글자 (간판, 메뉴, 안내 방송)");
            col.Item().Table(t =>
            {
                t.ColumnsDefinition(cd => { cd.ConstantColumn(14, Unit.Millimetre); cd.RelativeColumn(1.5f); cd.RelativeColumn(1); cd.RelativeColumn(1.2f); });
                foreach (var h in new[] { "말/들/봄", "일본어 (그대로 옮겨 적기)", "뜻", "어디서, 어떤 상황" })
                    t.Cell().BorderBottom(1).BorderColor(Accent).PaddingBottom(1.5f, Unit.Millimetre).Text(h).FontSize(8.5f).FontColor(Gray);
                for (int i = 0; i < 15; i++)
                {
                    t.Cell().Height(11, Unit.Millimetre).BorderBottom(0.5f).BorderColor(Line).AlignMiddle().Text("말 들 봄").FontSize(7.5f).FontColor("#B0B0B0");
                    for (int k = 0; k < 3; k++) t.Cell().Height(11, Unit.Millimetre).BorderBottom(0.5f).BorderLeft(0.5f).BorderColor(Line);
                }
            });
            col.Item().PaddingTop(6, Unit.Millimetre).Text("못 알아들었거나 말하려다 막힌 것").FontSize(11).Bold();
            col.Item().Extend().Element(Ruled);
        }));

        // e. 하루 한 문장 + 붙이는 자리
        Page(doc, tag, c => c.Column(col =>
        {
            Title(col, "오늘을 한 문장으로", d == 3 ? "마지막 밤" : "자기 전에");
            col.Item().Height(22, Unit.Millimetre).Element(Ruled);
            col.Item().Height(6, Unit.Millimetre);
            col.Item().Extend().Border(0.8f).BorderColor(Line).Padding(4, Unit.Millimetre)
                .Text("영수증 · 표 · 스티커 · 낙서 붙이는 자리").FontSize(9).FontColor("#B0B0B0");
        }));
    }

    // 19. 여분 메모 (어느 날이든 넘칠 때)
    Page(doc, "여분 메모", c => c.Column(col =>
    {
        Title(col, "여분 메모", "모자란 날 이어 쓰기 —  ○일차");
        col.Item().Extend().Element(Ruled);
    }));

    // 20. 돌아오는 길
    Page(doc, "돌아오는 길", c => c.Column(col =>
    {
        Title(col, "돌아오는 길", "비행기 안이나 공항에서");
        foreach (var q in new[] { "가장 좋았던 순간", "생각과 달랐던 것", "다시 간다면 꼭 할 것 / 안 할 것", "떠나기 전의 나에게" })
            Question(col, q, 40);
        col.Item().PaddingTop(2, Unit.Millimetre).Text("이 여행을 한 단어로").FontSize(11).Bold();
        col.Item().Extend().Element(Ruled);
    }));
})
.GeneratePdf(outPath);

Console.WriteLine(outPath);

// ───────── helpers ─────────

static void Page(IDocumentContainer doc, string? header, Action<IContainer> body) => doc.Page(p =>
{
    p.Size(PageSizes.A4);
    p.MarginVertical(18, Unit.Millimetre);
    p.MarginHorizontal(22, Unit.Millimetre); // 열제본: 양쪽 22mm (단면·양면 어느 쪽으로 뽑아도 안전)
    p.DefaultTextStyle(x => x.FontFamily("Noto Serif KR", "Yu Mincho").FontSize(10.5f).FontColor("#222222"));
    if (header != null)
        p.Header().PaddingBottom(5, Unit.Millimetre).Row(r =>
        {
            r.RelativeItem().Text("오사카, 사흘").FontSize(8).FontColor(Gray);
            r.RelativeItem().AlignRight().Text(header).FontSize(8).FontColor(Accent);
        });
    p.Content().Element(body);
    p.Footer().PaddingTop(3, Unit.Millimetre).AlignCenter().Text(t => t.CurrentPageNumber().FontSize(8).FontColor(Gray));
});

static void Title(ColumnDescriptor col, string title, string sub) =>
    col.Item().PaddingBottom(3, Unit.Millimetre).BorderBottom(1.2f).BorderColor(Accent).PaddingBottom(1.5f, Unit.Millimetre).Row(r =>
    {
        r.AutoItem().Text(title).FontSize(15).Bold();
        r.RelativeItem().AlignBottom().AlignRight().Text(sub).FontSize(8.5f).FontColor(Gray);
    });

static void Question(ColumnDescriptor col, string q, float h)
{
    col.Item().PaddingTop(2, Unit.Millimetre).Text(q).FontSize(11).Bold();
    col.Item().Height(h, Unit.Millimetre).Element(Ruled);
}

static void Field(ColumnDescriptor col, string label, string hint = "") =>
    col.Item().PaddingBottom(4, Unit.Millimetre).BorderBottom(0.6f).BorderColor(Gray).PaddingBottom(1, Unit.Millimetre).Row(r =>
    {
        r.ConstantItem(18, Unit.Millimetre).Text(label).FontSize(10).FontColor(Gray);
        r.RelativeItem().Text(hint).FontSize(10).FontColor("#B0B0B0");
    });

static void Box(IContainer c, string label, string hint) =>
    c.Border(0.8f).BorderColor(Line).Padding(3, Unit.Millimetre).Height(16, Unit.Millimetre).Column(b =>
    {
        b.Item().Text(label).FontSize(8.5f).FontColor(Accent);
        b.Item().PaddingTop(1.5f, Unit.Millimetre).Text(hint).FontSize(10).FontColor("#A0A0A0");
    });

static void Grid(ColumnDescriptor col, string[] heads, float[] widths, int rows) =>
    col.Item().Table(t =>
    {
        t.ColumnsDefinition(cd => { foreach (var w in widths) cd.RelativeColumn(w); });
        foreach (var h in heads)
            t.Cell().BorderBottom(1).BorderColor(Accent).PaddingBottom(1.5f, Unit.Millimetre).Text(h).FontSize(8.5f).FontColor(Gray);
        for (int i = 0; i < rows * heads.Length; i++)
            t.Cell().Height(10.5f, Unit.Millimetre).BorderBottom(0.5f).BorderLeft(i % heads.Length == 0 ? 0 : 0.5f).BorderColor(Line);
    });

// 줄 노트: 영역을 8mm 간격 가로줄로 채움
static void Ruled(IContainer c) => c.Svg(size =>
{
    float gap = 8 * 72 / 25.4f;
    var sb = new System.Text.StringBuilder($"<svg xmlns='http://www.w3.org/2000/svg' width='{size.Width}' height='{size.Height}'>");
    for (float y = gap; y <= size.Height + 0.1f; y += gap)
        sb.Append($"<line x1='0' y1='{y:0.##}' x2='{size.Width:0.##}' y2='{y:0.##}' stroke='{Line}' stroke-width='0.5'/>");
    return sb.Append("</svg>").ToString();
});
