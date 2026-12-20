using System;
using Gatewright.Core;
using Gatewright.Game;

static class T
{
    static int pass, fail;
    public static void Eq(string name, object exp, object act)
    {
        bool ok = Equals(exp, act);
        if (ok) pass++; else fail++;
        Console.WriteLine((ok ? "PASS " : "FAIL ") + name + "  erwartet=" + exp + "  ist=" + act);
    }
    public static void True(string name, bool c) { Eq(name, true, c); }
    public static int Summary() { Console.WriteLine("Ergebnis: " + pass + " bestanden, " + fail + " fehlgeschlagen"); return fail == 0 ? 0 : 1; }
}

static class Program
{
    static int Main()
    {
        // Kultur absichtlich auf Deutsch und Englisch US wechseln, Ausgabe muss gleich bleiben
        foreach (var cn in new[] { "de-DE", "en-US", "fr-FR" })
        {
            System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo(cn);
            T.Eq("[" + cn + "] 1234.5", "1,23K", NumberFormat.Format(1234.5));
        }
        T.Eq("0", "0", NumberFormat.Format(0));
        T.Eq("-0.0", "0", NumberFormat.Format(-0.0));
        T.Eq("7", "7", NumberFormat.Format(7));
        T.Eq("7.5", "7,5", NumberFormat.Format(7.5));
        T.Eq("7.456", "7,46", NumberFormat.Format(7.456));
        T.Eq("0.004", "0", NumberFormat.Format(0.004));
        T.Eq("999", "999", NumberFormat.Format(999));
        T.Eq("999.99", "999,99", NumberFormat.Format(999.99));
        T.Eq("999.999", "1K", NumberFormat.Format(999.999));
        T.Eq("1000", "1K", NumberFormat.Format(1000));
        T.Eq("1500", "1,5K", NumberFormat.Format(1500));
        T.Eq("12345", "12,3K", NumberFormat.Format(12345));
        T.Eq("123456", "123K", NumberFormat.Format(123456));
        T.Eq("999999", "1M", NumberFormat.Format(999999));
        T.Eq("999500", "1M", NumberFormat.Format(999500));
        T.Eq("3.4e6", "3,4M", NumberFormat.Format(3.4e6));
        T.Eq("5.6e9", "5,6B", NumberFormat.Format(5.6e9));
        T.Eq("1e12", "1T", NumberFormat.Format(1e12));
        T.Eq("1e15", "1Qa", NumberFormat.Format(1e15));
        T.Eq("1e18", "1Qi", NumberFormat.Format(1e18));
        T.Eq("1e21", "1Sx", NumberFormat.Format(1e21));
        T.Eq("1e24", "1Sp", NumberFormat.Format(1e24));
        T.Eq("1e27", "1Oc", NumberFormat.Format(1e27));
        T.Eq("1e30", "1No", NumberFormat.Format(1e30));
        T.Eq("1e33", "1Dc", NumberFormat.Format(1e33));
        T.Eq("2.5e35", "250Dc", NumberFormat.Format(2.5e35));
        T.Eq("1e36", "1e36", NumberFormat.Format(1e36));
        T.Eq("1.234e40", "1,23e40", NumberFormat.Format(1.234e40));
        T.Eq("9.999e99", "1e100", NumberFormat.Format(9.999e99));
        T.Eq("1e300", "1e300", NumberFormat.Format(1e300));
        T.Eq("-1234", "-1,23K", NumberFormat.Format(-1234));
        T.Eq("-0.001", "0", NumberFormat.Format(-0.001));
        T.Eq("-5", "-5", NumberFormat.Format(-5));
        T.Eq("NaN", "0", NumberFormat.Format(double.NaN));
        T.Eq("+Inf", "Max", NumberFormat.Format(double.PositiveInfinity));
        T.Eq("-Inf", "-Max", NumberFormat.Format(double.NegativeInfinity));
        T.Eq("max double", "1,8e308", NumberFormat.Format(double.MaxValue));
        T.Eq("Percent 0.63", "63%", NumberFormat.Percent(0.63));
        T.Eq("Percent NaN", "0%", NumberFormat.Percent(double.NaN));
        T.Eq("Percent 1e9", "999%", NumberFormat.Percent(1e9));
        T.Eq("Hours 0.5", "30 Min.", NumberFormat.Hours(0.5));
        T.Eq("Hours 3.25", "3,3 Std.", NumberFormat.Hours(3.25));
        T.Eq("Hours 4", "4 Std.", NumberFormat.Hours(4));
        T.Eq("Hours -1", "0 Min.", NumberFormat.Hours(-1));
        T.Eq("Whole 12.6", "13", NumberFormat.Whole(12.6));

        // Zeitakkumulator
        var a = new TickAccumulator(5);
        T.Eq("acc 0.4", 0, a.Advance(0.4));
        T.Eq("acc +0.7 gibt 1", 1, a.Advance(0.7));
        T.True("acc Rest 0.1", Math.Abs(a.Fraction - 0.1) < 1e-9);
        T.Eq("acc 2.0", 2, a.Advance(2.0));
        T.Eq("acc Hänger 100 s gibt max 5", 5, a.Advance(100));
        T.True("acc verworfen 95", Math.Abs(a.DroppedLast - 95) < 1e-9);
        T.Eq("acc NaN", 0, a.Advance(double.NaN));
        T.Eq("acc negativ", 0, a.Advance(-3));
        T.Eq("acc Inf", 0, a.Advance(double.PositiveInfinity));
        a.Reset(); a.Factor = 60;
        T.Eq("acc x60 bei 1/60 s", 1, a.Advance(1.0 / 60.0 + 1e-9));
        a.Reset(); a.Factor = 10;
        T.Eq("acc x10 bei 0.25 s gibt 2", 2, a.Advance(0.25));
        a.Reset(); a.Factor = 0;
        T.Eq("acc Faktor 0 wird 1", 1, a.Advance(1.0));
        var many = new TickAccumulator(5); int total = 0; for (int i = 0; i < 600; i++) total += many.Advance(1.0 / 60.0 + 1e-12);
        T.Eq("acc 600 Frames mit 60 fps gibt 10 Ticks", 10, total);

        var it = new IntervalTimer(20);
        bool any = false; for (int i = 0; i < 19; i++) any |= it.Add(1.0);
        T.True("Intervall vor 20 s", !any);
        T.True("Intervall bei 20 s", it.Add(1.0));
        T.True("Intervall danach neu", !it.Add(1.0));

        var rt = new ReturnTracker();
        T.True("Return ohne Leave false", !rt.Return());
        rt.Leave(); rt.Leave();
        T.True("Return nach Leave true", rt.Return());
        T.True("zweites Return false", !rt.Return());

        // Anzeigemodelle
        T.Eq("Danger 0.49", DangerBand.Low, DangerLogic.Band(0.49));
        T.Eq("Danger 0.5", DangerBand.Medium, DangerLogic.Band(0.5));
        T.Eq("Danger 0.75", DangerBand.Medium, DangerLogic.Band(0.75));
        T.Eq("Danger 0.7501", DangerBand.High, DangerLogic.Band(0.7501));
        T.Eq("Danger 3", DangerBand.High, DangerLogic.Band(3));
        T.Eq("Danger NaN", DangerBand.Low, DangerLogic.Band(double.NaN));
        T.Eq("Fill 1.7", 1f, DangerLogic.Fill(1.7));
        T.Eq("Fill -1", 0f, DangerLogic.Fill(-1));
        T.Eq("Fill 0.4", 0.4f, DangerLogic.Fill(0.4));
        T.Eq("Wave 30/60", 0.5f, WaveLogic.Fraction(30, 60));
        T.Eq("Wave 70/60", 1f, WaveLogic.Fraction(70, 60));
        T.Eq("Wave waveInt 0", 0f, WaveLogic.Fraction(5, 0));
        T.Eq("Wave left 0.5", 60, WaveLogic.SecondsLeft(0.0, 60));
        T.Eq("Wave left 59.2", 1, WaveLogic.SecondsLeft(59.2, 60));
        T.Eq("Wave left 60", 0, WaveLogic.SecondsLeft(60, 60));

        var br = BusinessRowModel.Create(2, "X", 5, 1500, 1499, false, 4e4, 12);
        T.True("Biz nicht bezahlbar", !br.BuyEnabled);
        T.Eq("Biz Text", "Kaufen\n1,5K", br.BuyText);
        T.Eq("Biz Mgr Text", "Manager\n40K", br.ManagerText);
        T.True("Biz Mgr aus (Gold fehlt)", !br.ManagerEnabled);
        br = BusinessRowModel.Create(2, "X", 5, 1500, 1e6, true, 4e4, 12);
        T.True("Biz bezahlbar", br.BuyEnabled);
        T.Eq("Biz Mgr aktiv", "Manager aktiv", br.ManagerText);
        T.True("Biz Mgr aktiv nicht klickbar", !br.ManagerEnabled);
        br = BusinessRowModel.Create(1, "X", 0, 60, 1e6, false, 3000, 0);
        T.True("Biz Level 0 Mgr aus", !br.ManagerEnabled);

        var w = WelcomeModel.Create(5.5, 4, 12345, 7, true, false, 4);
        Console.WriteLine("--- Willkommen ---\n" + w.Body + "\n------");
        T.True("Willkommen Cap Hinweis", w.Body.Contains("Maximum erreicht"));
        T.True("Willkommen zeigen ab 1 min", WelcomeModel.ShouldShow(1.0 / 60, false) && !WelcomeModel.ShouldShow(0.01, false));

        // Mit Kern (Shim)
        var g = new GameState(new GatewrightParams(), new EraParams()); g.PlayerMode = true;
        g.Gold = 100;
        var hud = ViewModelBuilder.Build(g, 0.5);
        Console.WriteLine("--- HUD Start ---");
        Console.WriteLine(hud.GoldText + " | " + hud.IncomeText + " | " + hud.WaveText + " | " + hud.EraText + " | " + hud.WaveTimeText + " | " + hud.DangerText + " | " + hud.WallText + " | " + hud.FallsText);
        foreach (var b in hud.Businesses) Console.WriteLine(b.Name + " | " + b.LevelText + " | " + b.InfoText + " | " + b.BuyText.Replace("\n", " / ") + " | " + b.ManagerText.Replace("\n", " / ") + " | kaufbar=" + b.BuyEnabled);
        foreach (var d in hud.Defense) Console.WriteLine(d.Name + " | " + d.LevelText + " | " + d.InfoText + " | " + d.BuyText.Replace("\n", " / ") + " | kaufbar=" + d.BuyEnabled);
        Console.WriteLine(hud.Prestige.SealText + " | " + hud.Prestige.GainText + " | " + hud.Prestige.HintText.Replace("\n", " / "));
        T.Eq("HUD 5 Betriebe", 5, hud.Businesses.Length);
        T.Eq("HUD Wellen Text", "Welle 1", hud.WaveText);
        T.Eq("HUD Wave Fill 0.5/60", (float)(0.5 / 60), hud.WaveFill);
        T.True("HUD Betrieb 0 bezahlbar (Kosten 4*1.07)", hud.Businesses[0].BuyEnabled);
        T.True("HUD Betrieb 2 nicht bezahlbar (720 gegen 100 Gold)", !hud.Businesses[2].BuyEnabled);
        T.True("HUD Reset nicht moeglich", !hud.Prestige.CanReset);

        // Lauf von 3 Stunden mit Käufen, Anzeigemodell darf nie werfen und Texte nie leer sein
        var g2 = new GameState(new GatewrightParams(), new EraParams()); g2.PlayerMode = true; g2.Spend();
        int lastFalls = 0, errors = 0;
        for (int s = 0; s < 3 * 3600; s++)
        {
            g2.Tick(); g2.Spend();
            if (s % 30 == 0)
            {
                try { var h = ViewModelBuilder.Build(g2, 0.3); if (string.IsNullOrEmpty(h.GoldText) || string.IsNullOrEmpty(h.DangerText)) errors++; lastFalls = h.Falls; }
                catch (Exception ex) { errors++; Console.WriteLine(ex); }
            }
        }
        T.Eq("Lauf 3h ohne Fehler im Modell", 0, errors);
        var hh = ViewModelBuilder.Build(g2, 0);
        Console.WriteLine("Nach 3h (Bot Spend): " + hh.GoldText + " | " + hh.IncomeText + " | " + hh.WaveText + " | " + hh.EraText + " | " + hh.DangerText + " | Falls " + lastFalls);
        T.Eq("RunDays", g2.T / 86400.0, ViewModelBuilder.RunDays(g2));
        T.Eq("RunDays neu", 0.0, ViewModelBuilder.RunDays(g));
        Console.WriteLine("Hilfe: " + GameTexts.Help(60, 50));
        var sentences = GameTexts.Help(60, 50).Split(new[] { ". " }, StringSplitOptions.RemoveEmptyEntries).Length;
        T.Eq("Hilfe Saetze", 6, sentences);
        return T.Summary();
    }
}
