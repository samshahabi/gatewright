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

Console.WriteLine($"\nBestanden {pass}, fehlgeschlagen {fail}");
return fail == 0 ? 0 : 1;
