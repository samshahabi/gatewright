using System;
using Gatewright.Core;
using Gatewright.Game;

namespace Gatewright.Game.Logic.Tests
{
    /// <summary>Ära = Lauf (NPrest + 1), Abschnitt = Wellenblock mit Boss (Referenz "Aera"), Bild nach Lauf gedeckelt.</summary>
    public static class EraLogicTests
    {
        static GameState NewState()
        {
            return new GameState(new GatewrightParams(), new EraParams());
        }

        public static void Run(Action<string, Action> test, Action<bool, string> ok)
        {
            test("Ära Logik: Start", () =>
            {
                var g = NewState();
                ok(EraLogic.EraNumber(g) == 1, "Ära 1");
                ok(EraLogic.NextEraNumber(g) == 2, "nächste Ära 2");
                ok(EraLogic.StageNumber(g) == 1, "Abschnitt 1");
                ok(EraLogic.TargetStageNumber(g) == g.TargetEra() + 1 && EraLogic.TargetStageNumber(g) == 7, "Ziel Abschnitt 7 (e0 6, 0 basiert)");
                ok(EraLogic.BackgroundIndex(g) == 0, "Bild 0");
            });

            test("Ära Logik: Abschnitt aus Welle", () =>
            {
                var g = NewState();
                int len = g.P.EraLen;
                g.Wave = len - 1;
                ok(EraLogic.StageNumber(g) == 1 && g.Boss(g.Wave), "Bosswelle gehört noch zu Abschnitt 1");
                g.Wave = len;
                ok(EraLogic.StageNumber(g) == 2, "Abschnitt 2");
                g.Wave = 126;
                ok(EraLogic.StageNumber(g) == 13 && EraLogic.EraNumber(g) == 1, "Welle 127: Abschnitt 13, weiter Ära 1");
                ok(EraLogic.BackgroundIndex(g) == 0, "Welle ändert das Bild nicht");
                ok(EraLogic.StageNumberFor(-5, 10) == 1 && EraLogic.StageNumberFor(30, 0) == 1, "ungültig gibt 1");
            });

            test("Ära Logik: nach Reset", () =>
            {
                var g = NewState();
                g.Wave = 80;
                g.EndRun(1.0);
                ok(g.NPrest == 1 && g.Wave == 0, "Kern hat zurückgesetzt");
                ok(EraLogic.EraNumber(g) == 2 && EraLogic.NextEraNumber(g) == 3, "Ära 2, nächste 3");
                ok(EraLogic.StageNumber(g) == 1, "Abschnitt wieder 1");
                ok(EraLogic.TargetStageNumber(g) == 8, "Ziel Abschnitt 8");
                ok(EraLogic.BackgroundIndex(g) == 1, "Bild 1");
                ok(EraPageModel.NextEraNumber(g) == 3, "neue Oberfläche nutzt EraLogic");
                var hud = ViewModelBuilder.Build(g, 0);
                ok(hud.EraText == "Ära 2, Abschnitt 1", "HUD " + hud.EraText);
            });

            test("Ära Logik: Deckel bei Bild 5", () =>
            {
                var g = NewState();
                for (int n = 0; n < 9; n++)
                {
                    g.NPrest = n;
                    int exp = n < VillageConst.EraCount ? n : VillageConst.EraCount - 1;
                    ok(EraLogic.BackgroundIndex(g) == exp, "NPrest " + n);
                    ok(EraLogic.EraNumber(g) == n + 1, "Ära ungedeckelt " + n);
                    ok(VillageModel.Build(g).EraIndex == exp, "Dorf Modell " + n);
                }
                ok(EraLogic.BackgroundIndexFor(VillageConst.EraCount - 1) == 4, "Ära 5 zeigt Bild 5");
            });

            test("Ära Logik: HUD und Hinweis Texte", () =>
            {
                var g = NewState();
                var hud = ViewModelBuilder.Build(g, 0);
                ok(hud.EraText == "Ära 1, Abschnitt 1" && hud.StageText == "Abschnitt 1", "Start " + hud.EraText);
                g.Wave = g.P.EraLen - 1;
                hud = ViewModelBuilder.Build(g, 0);
                ok(hud.EraText == "Ära 1, Abschnitt 1, Boss" && hud.IsBoss, "Boss " + hud.EraText);
                ok(hud.Prestige.HintText.StartsWith("Boss von Abschnitt 7: offen"), "Hinweis " + hud.Prestige.HintText);
                ok(EraPageModel.Create(g).HintText == hud.Prestige.HintText, "alte und neue Oberfläche gleich");
                foreach (string s in new[] { hud.EraText, hud.Prestige.HintText, GameTexts.BossOfStage(3) })
                    ok(!s.Contains("\u2013") && !s.Contains("\u2014"), "kein Gedankenstrich");
            });

            test("Ära Logik: null sicher", () =>
            {
                ok(EraLogic.EraNumber(null) == 1 && EraLogic.NextEraNumber(null) == 2, "Ära");
                ok(EraLogic.StageNumber(null) == 1 && EraLogic.TargetStageNumber(null) == 1, "Abschnitt");
                ok(EraLogic.BackgroundIndex(null) == 0 && EraLogic.EraNumberFor(-2) == 1, "Bild");
            });
        }
    }
}
