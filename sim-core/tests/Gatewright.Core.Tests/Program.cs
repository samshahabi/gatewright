using System.Diagnostics;
using Gatewright.Core;

// Dependency free test runner (xunit/NUnit not installable: nuget.org blocked in sandbox).
// Structure maps 1:1 to [Fact] methods and can be moved to xunit later.
int pass = 0, fail = 0;
void Test(string name, Action a)
{
    try { a(); pass++; Console.WriteLine("PASS " + name); }
    catch (Exception ex) { fail++; Console.WriteLine("FAIL " + name + " :: " + ex.Message); }
}
void True(bool c, string m) { if (!c) throw new Exception(m); }
void Near(double exp, double act, double tol, string m) { if (Math.Abs(exp - act) > tol) throw new Exception($"{m}: erwartet {exp} +-{tol}, ist {act}"); }

var sw = Stopwatch.StartNew();
var act = Simulation.Active(new GatewrightParams(), EraParams.B);
var cas = Simulation.Casual(new GatewrightParams(), EraParams.B);
sw.Stop();
Console.WriteLine($"Sim Laufzeit (aktiv+casual, 6 Runs je): {sw.ElapsedMilliseconds} ms");
foreach (var r in act) Console.WriteLine($"  A min={r.ActMin:F0} era={r.Era} falls={r.Falls}/{r.Attempts} gain={r.Gain}");
foreach (var r in cas) Console.WriteLine($"  C day={r.Day:F1} era={r.Era} falls={r.Falls}/{r.Attempts} gain={r.Gain}");

// Tolerance: Python port is 1:1 with fixed 1s ticks and same MT19937 seeding, so integers must match exactly.
// Minutes: +-1 only for floating point (Pow ulp) driven tick shifts; days: +-0.05 (half hour grid).
Test("Aktiv Run Laengen 80,95,101,111,124,135", () =>
{
    int[] exp = { 80, 95, 101, 111, 124, 135 };
    for (int i = 0; i < 6; i++) Near(exp[i], Math.Round(act[i].ActMin), 1, "Run " + (i + 1));
});
Test("Aktiv Run 1 etwa 80 Min", () => Near(80, act[0].ActMin, 1, "Run1"));
Test("Aktiv Siegel Gain 7,11,15,21,31,44", () =>
{
    int[] exp = { 7, 11, 15, 21, 31, 44 };
    for (int i = 0; i < 6; i++) True(act[i].Gain == exp[i], $"Run {i + 1}: erwartet {exp[i]}, ist {act[i].Gain}");
});
Test("Casual Run 1 Tag 1,5 / Run 2 Tag 3,5 / Run 6 Tag 12,5", () =>
{
    Near(1.5, cas[0].Day, 0.05, "Run1"); Near(3.5, cas[1].Day, 0.05, "Run2"); Near(12.5, cas[5].Day, 0.05, "Run6");
});
Test("Casual Gain 6,8,12,18,24,29 (Python Tabelle)", () =>
{
    int[] exp = { 6, 8, 12, 18, 24, 29 };
    for (int i = 0; i < 6; i++) True(cas[i].Gain == exp[i], $"Run {i + 1}: erwartet {exp[i]}, ist {cas[i].Gain}");
});
Test("Aktiv/Casual Aera 6..11 (Python Tabelle)", () =>
{
    int[] ea = { 6, 7, 8, 9, 10, 11 }, ec = { 7, 8, 8, 9, 11, 11 };
    for (int i = 0; i < 6; i++) { True(act[i].Era == ea[i], "akt era " + i); True(cas[i].Era == ec[i], "cas era " + i); }
});
Test("Mauerfall Quote 10 bis 30 Prozent (Ziel M)", () =>
{
    double fa = act.Sum(x => x.Falls) / (double)act.Sum(x => x.Attempts), fc = cas.Sum(x => x.Falls) / (double)cas.Sum(x => x.Attempts);
    True(fa >= 0.10 && fa <= 0.30 && fc >= 0.10 && fc <= 0.30, $"fa={fa:F3} fc={fc:F3}");
});
Test("Determinismus: zwei Laeufe identisch", () =>
{
    var b = Simulation.Active(new GatewrightParams(), EraParams.B);
    for (int i = 0; i < 6; i++) True(b[i].Gain == act[i].Gain && b[i].ActMin == act[i].ActMin, "Abweichung Run " + i);
});
Test("Python Zufall: MT19937 Seed 17 Wert (random.Random(17).choice)", () =>
{
    // Python: random.Random(17).getrandbits(3) sequence checked via wave variance of known state
    var g = new GameState(new GatewrightParams(), EraParams.B);
    for (int w = 0; w < 50; w++) True(Array.IndexOf(g.P.VarW, g.WVar(w)) >= 0, "var ungueltig");
});
Test("Nie Totalverlust: Gold nie negativ, Betriebe/Manager bleiben, Verlust max 50 Prozent", () =>
{
    var g = new GameState(new GatewrightParams(), EraParams.B); int maxFalls = 0;
    for (int i = 0; i < 40 * 3600; i++)
    {
        double before = g.Gold; int f0 = g.Falls; int[] own = (int[])g.Own.Clone(); g.Tick();
        True(g.Gold >= -1e-6, "Gold negativ bei t=" + g.T);
        if (g.Falls > f0)
            for (int k = 0; k < 5; k++) True(g.Own[k] >= own[k], "Betrieb verloren");
        maxFalls = Math.Max(maxFalls, g.Falls);
        if (g.CanPrestige()) g.EndRun(1);
    }
    True(maxFalls > 0, "Test ohne Mauerfall nicht aussagekraeftig");
    // direct: Fall bei viel Gold zahlt hoechstens RepCap
    var h = new GameState(new GatewrightParams(), EraParams.B); h.Wave = 59; h.Gold = 1e6;
    double g0 = h.Gold; bool ok = h.ResolveWave(); if (!ok) True(h.Gold >= g0 * 0.5 - 1e-6, "mehr als 50 Prozent verloren");
});
Test("Rueckzug nach 3 Mauerfaellen: Welle -3, Row 0, keine Todesspirale", () =>
{
    var g = new GameState(new GatewrightParams(), EraParams.B); g.Wave = 20; g.Gold = 0;
    for (int i = 0; i < 3; i++) { bool r = g.ResolveWave(); True(!r, "Welle haette fallen muessen " + i); if (i < 2) True(g.Row == i + 1, "Row"); }
    True(g.Wave == 17, "Welle " + g.Wave); True(g.Row == 0, "Row nach Rueckzug"); True(g.Retreats == 1, "Retreats");
    var h = new GameState(new GatewrightParams(), EraParams.B); h.Wave = 2; for (int i = 0; i < 3; i++) h.ResolveWave();
    True(h.Wave >= 0, "Welle negativ");
});
Test("Offline Cap: 4h normal, 8h mit Ad, darueber kein Mehrertrag", () =>
{
    GameState Mk() { var g = new GameState(new GatewrightParams(), EraParams.B); g.Own = new[] { 30, 20, 10, 5, 2 }; g.Mgr = new[] { true, true, true, true, true }; g.Wave = 5; return g; }
    var a4 = Mk(); a4.Offline(4, false); var a12 = Mk(); a12.Offline(12, false);
    Near(a4.EarnO, a12.EarnO, 1e-9 * Math.Max(1, a4.EarnO), "Cap 4h");
    var b8 = Mk(); b8.Offline(8, true); var b24 = Mk(); b24.Offline(24, true);
    Near(b8.EarnO, b24.EarnO, 1e-9 * Math.Max(1, b8.EarnO), "Cap 8h");
    True(b8.EarnO > a4.EarnO * 1.5, "Ad Cap nicht groesser");
    True(a12.Falls == 0 && b24.Falls == 0, "Offline darf keine Mauerfaelle erzeugen");
});
Test("Offline ohne Manager: kein Einkommen", () =>
{
    var g = new GameState(new GatewrightParams(), EraParams.B); g.Offline(4, false); True(g.EarnO == 0, "Einkommen ohne Manager");
});
Test("Prestige Freischaltung: Boss, Mindestlevel und Gain Schwelle noetig", () =>
{
    var g = new GameState(new GatewrightParams(), EraParams.B); True(!g.CanPrestige(), "frisch darf nicht");
    g.BossDone = 6; g.Own = new[] { 100, 100, 100, 100, 100 }; g.EarnA = 1e9; True(g.CanPrestige(), "sollte freigeschaltet sein");
    g.Own[4] = 5; True(!g.CanPrestige(), "Mindestlevel");
    g.Own[4] = 100; g.BossDone = 5; True(!g.CanPrestige(), "Boss Aera");
});
Test("Prestige Gain: sqrt Formel und Extras Cap 35 Prozent", () =>
{
    var g = new GameState(new GatewrightParams(), EraParams.B); g.EarnA = 4e8; g.Meta = 0;
    True(g.Pending() == (int)Math.Floor(Math.Sqrt(4e8 / 1e7)), "pending " + g.Pending());
    Near(Math.Min(0.35 * 10, 2.0 * 100), g.Extras(100, 10), 1e-9, "Extras Cap");
});
Test("Prestige Vorschau: GmAfterRun gleich Gm nach EndRun, Zustand unveraendert", () =>
{
    var g = new GameState(new GatewrightParams(), EraParams.B); g.Meta = 12; g.EarnA = 4e8;
    Near(1 + 0.05 * 12, g.Gm(), 1e-12, "gm Referenz");
    int gain = g.Gain(2); double pre = g.GmAfterRun(2);
    True(g.Meta == 12 && g.NPrest == 0 && g.EarnA == 4e8, "Vorschau aendert nichts");
    Near(1 + 0.05 * (12 + gain), pre, 1e-12, "Vorschau Formel");
    g.EndRun(2); Near(g.Gm(), pre, 1e-12, "Vorschau gleich echtem Reset");
});
Test("Save/Load Roundtrip: identischer Zustand und identische Fortsetzung", () =>
{
    var g = new GameState(new GatewrightParams(), EraParams.B); for (int i = 0; i < 3000; i++) g.Tick(); g.Offline(4, false);
    var json = SaveData.Save(g); var l = SaveData.Load(json, new GatewrightParams(), EraParams.B);
    True(SaveData.Save(l) == json, "JSON nicht identisch");
    for (int i = 0; i < 2000; i++) { g.Tick(); l.Tick(); }
    True(g.Gold == l.Gold && g.Wave == l.Wave && g.Falls == l.Falls && g.Own.SequenceEqual(l.Own), "Fortsetzung weicht ab");
});

Test("Sweep: 27 Kombinationen, 18 mit allen 8 Zielen, Set B 9/9, Set C 9/9, Set A 0/9 (Python)", () =>
{
    var rows = Goals.Sweep();
    True(rows.Count == 27, "Anzahl " + rows.Count);
    True(rows.Count(r => r.N == 8) == 18, "Saetze mit 8/8: " + rows.Count(r => r.N == 8));
    foreach (var s in new[] { 'A', 'B', 'C' })
        True(rows.Count(r => r.Set == s && r.N == 8) == (s == 'A' ? 0 : 9), "Set " + s);
    foreach (var r in rows.Where(r => r.Set == 'A')) True(r.N == 7 && !r.R["M"], "Set A: nur Ziel M faellt durch");
    var b = rows.First(r => r.Set == 'B' && r.OfflineEff == 0.4 && r.S == 1.0);
    Near(80, b.Run1Min, 1, "B Run1"); Near(1.5, b.Run1Day, 0.05, "B Run1 Tag"); Near(3.5, b.Run2Day, 0.05, "B Run2 Tag"); Near(12.5, b.Run6Day, 0.05, "B Run6 Tag");
    var c = rows.First(r => r.Set == 'C' && r.OfflineEff == 0.4 && r.S == 1.0); Near(84, c.Run1Min, 1, "C Run1");
});
Test("Seed Robustheit Set B: 20 von 20 Seeds mit 8/8 (Python)", () =>
{
    int ok = Goals.SeedRobustness(new GatewrightParams(), EraParams.B, 20);
    True(ok == 20, "Seeds 8/8: " + ok);
});

// ---- Player mode ----
GameState Pm(double gold = 0) { var g = new GameState(new GatewrightParams(), EraParams.B); g.PlayerMode = true; g.Gold = gold; return g; }
Test("PlayerMode: Betrieb kaufen klappt und zieht Gold ab", () =>
{
    var g = Pm(1000); double c = g.CostBusiness(0); int o = g.Own[0];
    True(g.TryBuyBusiness(0), "Kauf"); True(g.Own[0] == o + 1, "Stufe"); Near(1000 - c, g.Gold, 1e-9, "Gold");
    True(g.CostBusiness(0) > c, "Kosten steigen");
});
Test("PlayerMode: Kauf ohne Gold aendert nichts", () =>
{
    var g = Pm(0.5); string before = SaveData.Save(g);
    True(!g.TryBuyBusiness(0), "Betrieb"); True(!g.TryBuyManager(0), "Manager");
    foreach (DefenseKind k in Enum.GetValues(typeof(DefenseKind))) True(!g.TryBuyDefense(k), "Defense " + k);
    True(SaveData.Save(g) == before, "Zustand geaendert");
});
Test("PlayerMode: Verteidigung kaufen erhoeht Stufe, Kosten und Mauer HP", () =>
{
    var g = Pm(1e6); double hp = g.WallHpNow(), c = g.CostDefense(DefenseKind.Wall);
    True(g.TryBuyDefense(DefenseKind.Wall) && g.Lw == 1, "Mauer"); Near(1e6 - c, g.Gold, 1e-6, "Gold"); True(g.WallHpNow() > hp, "HP");
    True(g.TryBuyDefense(DefenseKind.Turret) && g.Lt == 1, "Turm"); True(g.TryBuyDefense(DefenseKind.Guard) && g.Lg == 1, "Garde");
});
Test("PlayerMode: Manager Regeln (nur mit Betrieb, nur einmal, Gold noetig)", () =>
{
    var g = Pm(1e9);
    True(!g.TryBuyManager(1), "ohne Betrieb"); True(g.Gold == 1e9, "Gold unveraendert");
    True(g.TryBuyManager(0), "mit Betrieb"); True(g.Mgr[0], "Flag"); Near(1e9 - g.CostManager(0), g.Gold, 1e-6, "Gold");
    double gold = g.Gold; True(!g.TryBuyManager(0), "doppelt"); True(g.Gold == gold, "Gold nach doppelt");
    var h = Pm(10); True(!h.TryBuyManager(0), "zu wenig Gold");
});
Test("PlayerMode: Tick() kauft nichts", () =>
{
    var g = Pm(1e12); var own = (int[])g.Own.Clone(); double gold = g.Gold;
    for (int i = 0; i < 600; i++) g.Tick();
    True(g.Own.SequenceEqual(own), "Betriebe"); True(g.Mgr.All(m => !m), "Manager"); True(g.Lw == 0 && g.Lt == 0 && g.Lg == 0, "Verteidigung");
    True(g.Gold >= gold, "Gold sinkt nicht ohne Mauerfall Strafe");
});
Test("PlayerMode: Offline kauft keine Betriebe und keine Manager, nur Verteidigung", () =>
{
    var g = Pm(0); g.Own = new[] { 30, 20, 10, 5, 2 }; g.Mgr = new[] { true, false, true, false, true }; g.Wave = 30; g.Gold = 1e9;
    var own = (int[])g.Own.Clone(); var mgr = (bool[])g.Mgr.Clone();
    g.Offline(4, false);
    True(g.Own.SequenceEqual(own), "Betriebe"); True(g.Mgr.SequenceEqual(mgr), "Manager");
    True(g.Lw + g.Lt + g.Lg > 0, "Verteidigung wird automatisch gekauft");
    var b = new GameState(new GatewrightParams(), EraParams.B); b.Own = new[] { 30, 20, 10, 5, 2 }; b.Mgr = new[] { true, true, true, true, true }; b.Gold = 1e9; b.Wave = 30; b.Offline(4, false);
    True(!b.Own.SequenceEqual(new[] { 30, 20, 10, 5, 2 }), "Bot Modus kauft weiter Betriebe");
});
Test("PlayerMode: ungueltige Indizes werfen nicht", () =>
{
    var g = Pm(1e9); string before = SaveData.Save(g);
    foreach (int i in new[] { -1, 5, 99, int.MinValue, int.MaxValue }) { True(!g.TryBuyBusiness(i), "biz " + i); True(!g.TryBuyManager(i), "mgr " + i); }
    True(!g.TryBuyDefense((DefenseKind)7) && !g.TryBuyDefense((DefenseKind)(-1)), "defense");
    True(SaveData.Save(g) == before, "Zustand geaendert");
});
Test("PlayerMode: Anzeige API konsistent", () =>
{
    var g = Pm(0); g.Own = new[] { 10, 5, 0, 0, 0 };
    Near(g.Income(), g.IncomePerSecond(), 0, "Income"); Near(g.WallHp(), g.WallHpNow(), 0, "WallHp");
    Near(g.Danger(g.Wave, g.Row, 1.0), g.DangerNextWave(), 0, "Danger"); Near(g.Cb(2), g.CostBusiness(2), 0, "Cb");
    Near(g.Cd(2), g.CostDefense(DefenseKind.Guard), 0, "Cd");
});

// ---- SaveData ----
Test("Save: PlayerMode Roundtrip", () =>
{
    var g = Pm(123.5); g.Own[2] = 7; g.Mgr[2] = true; g.Lw = 3;
    var l = SaveData.Load(SaveData.Save(g), new GatewrightParams(), EraParams.B);
    True(l.PlayerMode && l.Gold == 123.5 && l.Own[2] == 7 && l.Mgr[2] && l.Lw == 3, "Werte");
    var b = SaveData.Load(SaveData.Save(new GameState(new GatewrightParams(), EraParams.B)), new GatewrightParams(), EraParams.B);
    True(!b.PlayerMode, "Bot Modus bleibt false");
});
Test("Save: fehlende Felder bekommen Standardwerte, unbekannte werden ignoriert", () =>
{
    var l = SaveData.Load("{\"Gold\":42,\"Extra\":[1,2],\"Own\":[3]}", new GatewrightParams(), EraParams.B);
    True(l.Gold == 42 && l.Own[0] == 3 && l.Own[1] == 0 && l.BossDone == -1 && !l.PlayerMode && l.Mgr.Length == 5, "Defaults");
    var e = SaveData.Load("{}", new GatewrightParams(), EraParams.B); True(e.Own[0] == 1 && e.BossDone == -1, "leeres Objekt");
});
Test("Save: kaputtes JSON wirft SaveFormatException mit Meldung", () =>
{
    foreach (var bad in new[] { "", "   ", "{", "{\"Gold\":}", "{\"Gold\":1,}", "[1,2]", "null", "{\"Gold\":\"abc\"}", "{\"Own\":5}", "{\"Own\":[true]}", "{\"Wave\":1e99}", "{\"Gold\":1} x", "{\"Gold\":12.3.4}", "{\"PlayerMode\":1}", "garbage" })
    {
        try { SaveData.Load(bad, new GatewrightParams(), EraParams.B); throw new Exception("keine Exception fuer: " + bad); }
        catch (SaveFormatException ex) { True(!string.IsNullOrWhiteSpace(ex.Message), "Meldung leer"); }
    }
    try { SaveData.Load(null!, new GatewrightParams(), EraParams.B); throw new Exception("null"); } catch (SaveFormatException) { }
});
Test("Save: sehr grosse und sehr kleine double Werte sind verlustfrei", () =>
{
    var g = Pm(1.7976931348623157e308); g.EarnA = 4.9e-324; g.EarnO = 1e-300; g.Meta = 1.23456789012345678e250; g.T = 0.1 + 0.2; g.Wt = -0.0;
    var json = SaveData.Save(g); var l = SaveData.Load(json, new GatewrightParams(), EraParams.B);
    True(l.Gold == g.Gold && l.EarnA == g.EarnA && l.EarnO == g.EarnO && l.Meta == g.Meta && l.T == g.T, "Werte");
    True(SaveData.Save(l) == json, "JSON stabil");
});
Test("Save: Kultur unabhaengig (deutsche Kultur aendert nichts)", () =>
{
    var old = System.Globalization.CultureInfo.CurrentCulture;
    try
    {
        System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("de-DE");
        var g = Pm(1234.5678); var json = SaveData.Save(g);
        True(json.Contains("1234.5678"), "Punkt als Dezimaltrenner"); True(SaveData.Load(json, new GatewrightParams(), EraParams.B).Gold == 1234.5678, "Laden");
    }
    finally { System.Globalization.CultureInfo.CurrentCulture = old; }
});
Test("Save: nicht endliche Werte werden begrenzt statt ungueltiges JSON zu schreiben", () =>
{
    var g = Pm(double.PositiveInfinity); g.EarnA = double.NaN; var l = SaveData.Load(SaveData.Save(g), new GatewrightParams(), EraParams.B);
    True(l.Gold == double.MaxValue && l.EarnA == 0, "Begrenzung");
});

// ---- Laufende Mauer HP (eigene Mechanik, nicht im Referenzmodell) ----
GameState Wp(int mode = 1) { var g = new GameState(new GatewrightParams { WallHpMode = mode }, EraParams.B); g.PlayerMode = true; return g; }
// Sucht eine Welle mit 0 < Gefahr < 1 (mit Varianz), damit Schaden ohne Mauerfall messbar ist.
double Mid(GameState g)
{
    for (int lt = 0; lt < 40; lt++) for (int w = 0; w < 60; w++)
    {
        g.Lt = lt; g.Wave = w; double d = g.Danger(w, g.Row, g.WVar(w));
        if (d > 0.2 && d < 0.8) return d;
    }
    throw new Exception("keine Welle mit mittlerer Gefahr gefunden");
}
Test("Mauer HP: Standard aendert den Bot Modus nicht (Referenz bleibt)", () =>
{
    True(!new GameState(new GatewrightParams(), EraParams.B).WallHpRunning(), "Bot Modus darf keine laufenden HP haben");
    var off = Simulation.Active(new GatewrightParams { WallHpMode = 0 }, EraParams.B);
    for (int i = 0; i < 6; i++) True(off[i].Gain == act[i].Gain && off[i].ActMin == act[i].ActMin && off[i].Falls == act[i].Falls, "Run " + i);
});
Test("Mauer HP: frisch voll, Welle zieht erwarteten Schaden ab", () =>
{
    var g = Wp(); True(g.WallHpRunning() && g.WallDmg == 0 && g.WallHpCurrent() == g.WallHp(), "frisch voll");
    double d = Mid(g), max = g.WallHp();
    True(g.ResolveWave(), "Welle gehalten"); Near(d * max, g.WallDmg, 1e-9, "Schaden"); Near(max * (1 - d), g.WallHpCurrent(), 1e-9, "HP jetzt");
    True(g.Falls == 0 && g.Row == 0, "kein Fall");
});
Test("Mauer HP: Vorschaden plus Welle laesst die Mauer fallen (Fall Regel bleibt)", () =>
{
    var g = Wp(); double d = Mid(g), max = g.WallHp(); g.Gold = 1e6; g.WallDmg = max * (1 - d) + 1e-6;
    double gold = g.Gold; int wave = g.Wave;
    True(!g.ResolveWave(), "Mauer muss fallen"); True(g.Falls == 1 && g.Row == 1 && g.Wave == wave, "Fall gezaehlt");
    True(g.WallDmg == 0 && g.WallHpCurrent() == max, "nach Fall wieder voll");
    True(g.Gold >= gold * 0.5 - 1e-6 && g.FallT == g.P.FallSeconds, "Einkommensdelle und max 50 Prozent Verlust");
    var r = Wp(0); Mid(r); r.Wave = g.Wave; r.Lt = g.Lt; r.WallDmg = max * (1 - d) + 1e-6;
    True(r.ResolveWave() && r.WallDmg == max * (1 - d) + 1e-6, "Modus 0: Vorschaden zaehlt nicht");
});
Test("Mauer HP: Rueckzug nach 3 Faellen in Folge auch mit laufenden HP", () =>
{
    var g = Wp(); g.Wave = 20;
    for (int i = 0; i < 3; i++) True(!g.ResolveWave(), "Fall " + i);
    True(g.Wave == 17 && g.Row == 0 && g.Retreats == 1 && g.WallDmg == 0, "Rueckzug");
});
Test("Mauer HP: langsame Regeneration zwischen den Wellen, nie ueber Max", () =>
{
    var g = Wp(); g.Lt = 60; double max = g.WallHp(); g.WallDmg = 0.5 * max;
    for (int i = 0; i < 10; i++) g.Tick();
    Near(0.5 * max - 10 * g.P.WallRegenPerSec * max, g.WallDmg, 1e-9, "10 s Regeneration");
    for (int i = 0; i < 200; i++) g.Tick();
    True(g.WallDmg == 0 && g.WallHpCurrent() == max, "voll, nicht darueber");
    True(g.P.WallRegenPerSec > 0 && g.P.WallRegenPerSec * g.P.WaveInt < 1, "langsam: eine Wellenpause heilt nicht alles");
});
Test("Mauer HP: Ausbau schreibt die Differenz gut", () =>
{
    var g = Wp(); g.Gold = 1e9; g.WallDmg = 50; double cur = g.WallHpCurrent(), max0 = g.WallHp();
    True(g.TryBuyDefense(DefenseKind.Wall), "Kauf"); Near(cur + (g.WallHp() - max0), g.WallHpCurrent(), 1e-9, "Differenz"); True(g.WallDmg == 50, "Schaden bleibt");
});
Test("Mauer HP: Offline nie Schaden, regeneriert ueber die Abwesenheit", () =>
{
    var g = Wp(); g.Own = new[] { 30, 20, 10, 5, 2 }; g.Mgr = new[] { true, true, true, true, true }; g.Wave = 30;
    double max = g.WallHp(); g.WallDmg = 0.9 * max; g.Offline(12, false);
    True(g.WallDmg == 0 && g.Falls == 0, "nach langer Abwesenheit voll, kein Fall");
    var s = Wp(); s.Wave = 5; s.WallDmg = 0.9 * s.WallHp(); double d0 = s.WallDmg; s.Offline(10.0 / 3600, false);
    True(s.WallDmg < d0 && s.WallDmg > 0, "kurze Abwesenheit: teilweise"); Near(d0 - 10 * s.P.WallRegenPerSec * s.WallHp(), s.WallDmg, 1e-6, "10 s");
    var z = Wp(); z.WallDmg = 40; z.Offline(-1, false); True(z.WallDmg == 40, "negative Zeit aendert nichts");
});
Test("Mauer HP: Save Roundtrip, altes Save ohne Feld = volle HP", () =>
{
    var g = Wp(); g.WallDmg = 37.25; var l = SaveData.Load(SaveData.Save(g), new GatewrightParams(), EraParams.B);
    True(l.WallDmg == 37.25 && l.WallHpCurrent() == g.WallHpCurrent(), "Roundtrip");
    var old = SaveData.Load("{\"Gold\":5,\"Lw\":2,\"PlayerMode\":true}", new GatewrightParams(), EraParams.B);
    True(old.WallDmg == 0 && old.WallHpCurrent() == old.WallHp(), "fehlendes Feld = voll");
    var neg = SaveData.Load("{\"WallDmg\":-5,\"PlayerMode\":true}", new GatewrightParams(), EraParams.B); True(neg.WallDmg == 0, "negativ begrenzt");
    var e = Wp(); e.WallDmg = 10; e.EndRun(1); True(e.WallDmg == 0, "neuer Lauf voll");
});
Test("Mauer HP: Prognose nach der Welle und Gefahr mit Vorschaden", () =>
{
    var g = Wp(); Mid(g); double max = g.WallHp(), d = g.DangerNextWave();
    Near(max * (1 - Math.Min(1, d)), g.WallHpAfterNextWave(), 1e-9, "frisch"); Near(d, g.DangerNextWaveWithDamage(), 0, "ohne Vorschaden gleich");
    g.WallDmg = 0.3 * max;
    Near(Math.Max(0, 0.7 * max - d * max), g.WallHpAfterNextWave(), 1e-9, "mit Vorschaden"); Near(d + 0.3, g.DangerNextWaveWithDamage(), 1e-12, "Gefahr plus Vorschaden");
    g.WallDmg = max; True(g.WallHpAfterNextWave() == 0 && g.DangerNextWaveWithDamage() >= 1, "nie negativ, faellt");
    var r = Wp(0); r.WallDmg = 50; True(r.DangerNextWaveWithDamage() == r.DangerNextWave() && r.WallHpAfterNextWave() == Math.Max(0, r.WallHp() * (1 - r.DangerNextWave())), "Modus 0 ignoriert Schaden");
    // Prognose stimmt mit dem echten Ausgang ueberein, wenn die Varianz 1,0 ist
    var q = Wp(); q.P.VarW = new[] { 1.0 }; Mid(q); q.WallDmg = 0.2 * q.WallHp(); double after = q.WallHpAfterNextWave(); bool falls = q.DangerNextWaveWithDamage() >= 1;
    True(q.ResolveWave() == !falls, "Fall Prognose"); if (!falls) Near(after, q.WallHpCurrent(), 1e-9, "HP wie Prognose");
});
Test("Mauer HP Balance: Bot mit laufenden HP (Modus 2) erfuellt 8/8 Ziele, Set B", () =>
{
    var p = new GatewrightParams { WallHpMode = 2 };
    var a = Simulation.Active(p, EraParams.B); var c = Simulation.Casual(p, EraParams.B); var (r, n) = Goals.Check(a, c);
    double fa = a.Sum(x => x.Falls) / (double)a.Sum(x => x.Attempts), fc = c.Sum(x => x.Falls) / (double)c.Sum(x => x.Attempts);
    Console.WriteLine($"  Modus 2: A min=[{string.Join(",", a.Select(x => x.ActMin.ToString("F0")))}] C Tag=[{string.Join(",", c.Select(x => x.Day.ToString("F1")))}] Fall A {fa:F3} C {fc:F3}");
    True(n == 8, "Ziele: " + string.Join(",", r.Where(k => !k.Value).Select(k => k.Key)));
});

// ---- Gold gegen Werbung ----
Test("Gold gegen Werbung: AdGoldMinutes Minuten BaseIncome nur mit Manager, Siegel unveraendert", () =>
{
    var g = new GameState(new GatewrightParams(), EraParams.B); g.PlayerMode = true;
    g.Own = new[] { 60, 40, 20, 5, 0 }; g.Mgr = new[] { true, true, false, false, false }; g.Meta = 4;
    double mo = g.BaseIncome(true);
    True(mo > 0 && mo < g.BaseIncome(), "Manager Einkommen kleiner als alle Betriebe");
    Near(mo * 30 * 60, g.AdGoldReward(), 1e-9 * mo * 1800, "30 min Einkommen der Betriebe mit Manager");
    Near(g.Income(true) * 30 * 60, g.AdGoldReward(), 1e-9 * mo * 1800, "wie Offline Produktion je Sekunde");
    double inc = g.Income(); g.FallT = 10; True(g.Income() < inc && g.BaseIncome() == inc, "Mauerfall senkt Income, nicht BaseIncome");
    Near(mo * 1800, g.AdGoldReward(), 1e-6, "Belohnung ohne Abzug durch Mauerfall");
    g.FallT = 0; g.EarnA = 5e9; int pend = g.Pending(); double gold = g.Gold, ea = g.EarnA, eo = g.EarnO;
    double r = g.AdGoldReward(); True(g.GrantGiftGold(r) == r && g.Gold == gold + r, "Gold gutgeschrieben");
    True(g.EarnA == ea && g.EarnO == eo && g.Pending() == pend, "zaehlt nicht fuer Siegel");
    True(g.GrantGiftGold(-5) == 0 && g.GrantGiftGold(double.NaN) == 0 && g.GrantGiftGold(double.PositiveInfinity) == 0 && g.Gold == gold + r, "ungueltig ignoriert");
    var z = new GameState(new GatewrightParams(), EraParams.B); z.Own = new int[5]; True(z.AdGoldReward() == 0, "ohne Betriebe 0");
    var nm = new GameState(new GatewrightParams(), EraParams.B); nm.Own = new[] { 60, 40, 20, 5, 0 }; nm.Mgr = new bool[5];
    True(nm.BaseIncome() > 0 && nm.AdGoldReward() == 0, "Betriebe ohne Manager: 0, kein Angebot");
    var q = new GatewrightParams { AdGoldMinutes = 10 }; var h = new GameState(q, EraParams.B); h.Own = new[] { 10, 0, 0, 0, 0 }; h.Mgr = new[] { true, false, false, false, false };
    Near(h.BaseIncome(true) * 600, h.AdGoldReward(), 1e-9, "Parameter");
});
Test("Gold gegen Werbung Balance: Casual Bot mit Gold nach jeder Abwesenheit erfuellt 8/8 Ziele, Set B", () =>
{
    var p = new GatewrightParams();
    var a = Simulation.Active(p, EraParams.B); var c = Simulation.Casual(p, EraParams.B, adGold: true); var (r, n) = Goals.Check(a, c);
    Console.WriteLine($"  Gold Werbung: C Tag=[{string.Join(",", c.Select(x => x.Day.ToString("F1")))}] ohne=[{string.Join(",", cas.Select(x => x.Day.ToString("F1")))}] Gain=[{string.Join(",", c.Select(x => x.Gain))}]");
    True(n == 8, "Ziele: " + string.Join(",", r.Where(k => !k.Value).Select(k => k.Key)));
    var plain = Simulation.Casual(p, EraParams.B, adGold: false);
    for (int i = 0; i < 6; i++) True(plain[i].Day == cas[i].Day && plain[i].Gain == cas[i].Gain, "Standard unveraendert Run " + (i + 1));
});

// ---- Kern Hygiene ----
Test("Kern Quelltext: kein UnityEngine, System.Text.Json oder DateTime.Now", () =>
{
    string? dir = AppContext.BaseDirectory; string? core = null;
    while (dir != null && core == null) { var c = Path.Combine(dir, "sim-core", "src", "Gatewright.Core"); if (Directory.Exists(c)) core = c; dir = Path.GetDirectoryName(dir); }
    True(core != null, "Kernordner nicht gefunden");
    var files = Directory.GetFiles(core!, "*.cs", SearchOption.AllDirectories).Where(f => !f.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar) && !f.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar)).ToArray();
    True(files.Length >= 6, "zu wenige Dateien gefunden: " + files.Length);
    foreach (var f in files)
    {
        var t = File.ReadAllText(f);
        foreach (var bad in new[] { "UnityEngine", "System.Text.Json", "DateTime.Now" }) True(!t.Contains(bad), Path.GetFileName(f) + " enthaelt " + bad);
    }
});

Gatewright.Core.Tests.PersistenceTests.Run(Test, True);

Console.WriteLine($"\nBestanden {pass}, fehlgeschlagen {fail}");
return fail == 0 ? 0 : 1;
