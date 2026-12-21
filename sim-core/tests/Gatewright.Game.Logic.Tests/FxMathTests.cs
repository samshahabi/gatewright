using System;
using Gatewright.Game;

namespace Gatewright.Game.Logic.Tests
{
    public static class FxMathTests
    {
        public static void Run(Action<string, Action> test, Action<bool, string> assertTrue)
        {
            test("FxMath: Easing Randwerte", () =>
            {
                assertTrue(FxMath.EaseOutCubic(0f) == 0f, "cubic 0");
                assertTrue(FxMath.EaseOutCubic(1f) == 1f, "cubic 1");
                assertTrue(Math.Abs(FxMath.EaseOutBack(0f)) < 1e-6f, "back 0");
                assertTrue(Math.Abs(FxMath.EaseOutBack(1f) - 1f) < 1e-6f, "back 1");
                assertTrue(FxMath.EaseOutCubic(-3f) == 0f && FxMath.EaseOutCubic(7f) == 1f, "cubic clamp");
                assertTrue(FxMath.EaseOutCubic(float.NaN) == 0f, "cubic NaN");
            });

            test("FxMath: Easing monoton", () =>
            {
                float prev = -1f;
                bool ok = true;
                for (int i = 0; i <= 100; i++)
                {
                    float v = FxMath.EaseOutCubic(i / 100f);
                    if (v < prev) ok = false;
                    prev = v;
                }
                assertTrue(ok, "cubic monoton");
                // Back steigt bis zum Maximum monoton und ueberschwingt hoechstens leicht
                prev = -1f; ok = true; float max = 0f;
                for (int i = 0; i <= 100; i++)
                {
                    float v = FxMath.EaseOutBack(i / 100f);
                    if (v > max) max = v;
                }
                assertTrue(max > 1f && max < 1.15f, "back Ueberschwingen klein");
                float lastUp = 0f; bool rising = true; ok = true;
                for (int i = 0; i <= 100; i++)
                {
                    float v = FxMath.EaseOutBack(i / 100f);
                    if (rising) { if (v < lastUp) rising = false; }
                    else if (v > lastUp + 1e-6f) ok = false;
                    lastUp = v;
                }
                assertTrue(ok, "back steigt dann faellt nur noch");
            });

            test("FxMath: Lerp mit Clamp und Pulse", () =>
            {
                assertTrue(FxMath.Lerp(2f, 4f, 0.5f) == 3f, "lerp mitte");
                assertTrue(FxMath.Lerp(2f, 4f, -1f) == 2f, "lerp unten");
                assertTrue(FxMath.Lerp(2f, 4f, 9f) == 4f, "lerp oben");
                assertTrue(FxMath.PulseCurve(0f, 1.06f) == 1f, "pulse start 1");
                assertTrue(FxMath.PulseCurve(1f, 1.06f) == 1f, "pulse ende 1");
                assertTrue(Math.Abs(FxMath.PulseCurve(0.5f, 1.06f) - 1.06f) < 1e-6f, "pulse peak");
            });

            test("FxMath: Pool Index", () =>
            {
                var busy = new bool[3];
                int cur = 0;
                assertTrue(FxMath.PickSlot(busy, ref cur) == 0, "erster frei");
                busy[0] = true;
                assertTrue(FxMath.PickSlot(busy, ref cur) == 1, "naechster frei");
                busy[1] = true; busy[2] = true;
                int a = FxMath.PickSlot(busy, ref cur);
                int b = FxMath.PickSlot(busy, ref cur);
                int c = FxMath.PickSlot(busy, ref cur);
                int d = FxMath.PickSlot(busy, ref cur);
                assertTrue(a == 0 && b == 1 && c == 2 && d == 0, "Rundlauf wenn voll");
                assertTrue(FxMath.PickSlot(new bool[0], ref cur) == -1, "leerer Pool");
                assertTrue(FxMath.PickSlot(null, ref cur) == -1, "null Pool");
            });

            test("SmoothValue: konvergiert ohne Ueberschwingen", () =>
            {
                var s = new SmoothValue();
                s.Snap(0);
                double prev = 0; bool mono = true, over = false;
                for (int i = 0; i < 600; i++)
                {
                    double v = s.Step(1000, 1.0 / 60);
                    if (v < prev) mono = false;
                    if (v > 1000) over = true;
                    prev = v;
                }
                assertTrue(mono, "monoton steigend");
                assertTrue(!over, "nie ueber Ziel");
                assertTrue(s.Current == 1000, "erreicht Ziel exakt nach 10 s");
                // abwaerts
                prev = 1000; mono = true; over = false;
                for (int i = 0; i < 600; i++)
                {
                    double v = s.Step(10, 1.0 / 60);
                    if (v > prev) mono = false;
                    if (v < 10) over = true;
                    prev = v;
                }
                assertTrue(mono && !over && s.Current == 10, "abwaerts sauber");
            });

            test("SmoothValue: grosse Spruenge und riesiger dt", () =>
            {
                var s = new SmoothValue();
                s.Snap(1);
                s.Step(1e30, 1.0 / 60);
                assertTrue(s.Current > 1 && s.Current <= 1e30, "Sprung im Bereich");
                double before = s.Current;
                s.Step(1e30, 1e9);
                assertTrue(s.Current == 1e30 && s.Current >= before, "riesiger dt landet auf Ziel");
                // grosser Abstand ist schneller als kleiner (relativ)
                var a = new SmoothValue(); a.Snap(100);
                var b = new SmoothValue(); b.Snap(100);
                double ra = a.Step(101, 0.05) - 100;      // 1 Prozent
                double rb = (b.Step(10000, 0.05) - 100) / 9900.0 * 1.0;  // Anteil der Strecke
                assertTrue(rb > ra / 1.0, "grosser Sprung zieht schneller (Anteil)");
            });

            test("SmoothValue: NaN Inf dt 0 negativ", () =>
            {
                var s = new SmoothValue();
                assertTrue(s.Step(50, 0.016) == 50, "erster Aufruf springt zum Ziel");
                assertTrue(s.Step(double.NaN, 0.016) == 50, "NaN Ziel ignoriert");
                assertTrue(s.Step(double.PositiveInfinity, 0.016) == 50, "+Inf Ziel ignoriert");
                assertTrue(s.Step(double.NegativeInfinity, 0.016) == 50, "-Inf Ziel ignoriert");
                assertTrue(s.Step(100, 0) == 50, "dt 0 aendert nichts");
                assertTrue(s.Step(100, -1) == 50, "dt negativ aendert nichts");
                assertTrue(s.Step(100, double.NaN) == 50, "dt NaN aendert nichts");
                double v = s.Step(100, double.PositiveInfinity);
                assertTrue(v == 50, "dt Inf aendert nichts");
                s.Snap(double.NaN);
                assertTrue(s.Current == 0, "Snap NaN wird 0");
                var f = new SmoothValue();
                assertTrue(f.Step(double.NaN, 0.016) == 0, "erster Aufruf NaN gibt 0");
            });
        }
    }
}
