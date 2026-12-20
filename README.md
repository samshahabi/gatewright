# Gatewright (Arbeitstitel)

Idle Spiel, Tycoon plus Mauer Defense, Unity 2D, iOS.

- `sim-core/`: Simulationskern in reinem C# ohne UnityEngine, mit Tests
- `reference/`: Python Referenzmodell (Variante B, Ära Meilensteine), Quelle der Testwerte
- `CLAUDE.md`: Regeln für Agenten

Tests: `dotnet run -c Release --project sim-core/tests/Gatewright.Core.Tests`
