using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

// Stores measurements from completed real rounds, including partial results if a test fails.
internal static class ShootingRangeBotReport
{
    public const float TimeScale = 4f;
    private const string Folder = "Assets/Tests/Editor/Results";
    private static readonly CultureInfo Format = CultureInfo.InvariantCulture;

    public static void Write(IReadOnlyList<RangeBotRunResult> results, bool completed)
    {
        Directory.CreateDirectory(Folder);
        var csv = new StringBuilder("Scenario,Bot,Seed,MinTargets,MaxTargets,GreenChance,WaveDelay,GreenPenalty,RequiredScore,InitialTime,ElapsedGameSeconds,PenaltySeconds,Score,Shots,RedHits,GreenHits,ObservedWaves,Passed\n");
        foreach (var r in results)
        {
            object[] cells = { r.Scenario, r.Bot, r.Seed, r.MinTargets, r.MaxTargets, r.GreenChance,
                r.WaveDelay, r.GreenPenalty, r.RequiredScore, r.InitialTime, r.ElapsedGameSeconds,
                r.PenaltySeconds, r.FinalScore, r.Shots, r.RedHits, r.GreenHits, r.ObservedWaves, r.Passed };
            csv.AppendLine(string.Join(",", cells.Select(c => System.Convert.ToString(c, Format))));
        }
        File.WriteAllText(Path.Combine(Folder, "ShootingRangeBotResults.csv"), csv.ToString(), new UTF8Encoding(false));

        var report = new StringBuilder("# בדיקות בוטים במטווח — סצנת המשחק האמיתית\n\n");
        report.AppendLine(completed ? "**מצב: ההרצה הושלמה וכל בדיקות התקינות עברו.**\n" : "**מצב: תוצאות חלקיות — ההרצה טרם הושלמה או נעצרה.**\n");
        report.AppendLine("הבוטים מפעילים את המטרות בסצנת `ShootingRangeMG`, עם ה־`WaveSpawner`, ה־`ShootingRangeTimer`, הניקוד, הקנסות והניקוי המקוריים. אין שעון מדומה או יצירת גלים חלופית.\n");
        report.AppendLine("מרווח הירי של שני הבוטים הוא 0.35 שניות משחק. כל סבב מתחיל ב־30 שניות; פגיעות בירוקות מקצרות אותו לפי ההגדרה האמיתית של הרמה. שעון Unity מואץ פי 4 בזמן הבדיקה בלבד. הגרלות: 17, 42, 91. הגדרות הרמות נקראות מהסצנה; ניסויי הביניים משנים רק את הסצנה הזמנית בזיכרון.\n");
        report.AppendLine("שירות הגדרות הרשת והצלילים מושבתים בהרצות הניסוי בלבד. תוצאות אינן מוענקות כ־XP, והתקדמות השחקן משוחזרת בסיום הבדיקות.\n");
        report.AppendLine("| תרחיש | בוט | הרצות | טווח מטרות | סיכוי ירוקה | השהיית גל | קנס זמן | יעד | ניקוד ממוצע | הצלחה | ירוקות בממוצע | זמן קנס ממוצע |\n|---|---|---:|---|---:|---:|---:|---:|---:|---:|---:|---:|");
        foreach (var group in results.GroupBy(r => new { r.Scenario, r.Bot }))
        {
            var first = group.First();
            report.AppendLine(string.Format(Format,
                "| {0} | {1} | {2} | {3}–{4} | {5:P0} | {6:0.00} | {7:0.0} | {8} | {9:0.0} | {10:P0} | {11:0.0} | {12:0.0} |",
                first.Scenario, first.Bot, group.Count(), first.MinTargets, first.MaxTargets,
                first.GreenChance, first.WaveDelay, first.GreenPenalty, first.RequiredScore,
                group.Average(r => r.FinalScore), group.Average(r => r.Passed ? 1.0 : 0.0),
                group.Average(r => r.GreenHits), group.Average(r => r.PenaltySeconds)));
        }
        report.AppendLine("\n## פירוש התוצאות\n");
        report.AppendLine("שלוש הרמות הראשונות משתמשות בערכים השמורים במשחק. תרחישי Medium-LessGreen ו־Medium-MoreGreen בוחנים את הסתברות המטרה הירוקה, ו־Medium-LongerDelay בוחן את ההשהיה בין גלים; שאר ערכי הרמה הבינונית נשארים זהים.\n");
        report.AppendLine("יש להשוות ניקוד, שיעור מעבר וזמן שאבד לקנסות, ולא רק לבדוק מי הבוט המנצח. התוצאות מתייחסות לשתי אסטרטגיות בקצב ירי קבוע ולשלוש הגרלות לכל תנאי; הן אינן אומדן של שחקן אנושי ממוצע ואינן מוכיחות לבדן ערך אופטימלי.\n");
        report.AppendLine("בקובץ `ShootingRangeBotResults.csv` מופיעה כל הרצה בנפרד. סכום זמן המשחק שחלף וקנסות הזמן נבדק מול 30 שניות, ונבדק שהטיימר המקורי מנקה את כל המטרות בסיום.\n");
        File.WriteAllText(Path.Combine(Folder, "ShootingRangeBotSummary.md"), report.ToString(), new UTF8Encoding(false));
    }
}
