# Gatewright: Regeln für Agenten

## Projekt
Idle Spiel (Tycoon plus Mauer Defense), Unity 2D, iOS, Solo Entwickler. Arbeitstitel, Name nicht markenrechtlich geprüft.

## Architektur
- Simulation lebt in `sim-core` als reines C# ohne UnityEngine. Später Unity Assembly `Gatewright.Sim` mit `noEngineReferences`.
- Zeit kommt als Parameter, nie `DateTime.Now` in der Simulation. Zufall nur über den seedbaren Generator.
- Parameter in `GatewrightParams`, später ScriptableObjects. Keine Zahlen im Code verstecken.
- Darstellung (Unity) liest nur den Zustand, sie ändert die Simulation nicht.

## Regeln der Economy (Entwurf, aus Variante B)
- Offline läuft nur Produktion, nie Totalverlust, Offline Cap hängt nie am Kauf.
- Rewarded Ads immer freiwillig, nie für Premium Währung, kein Interstitial, kein Banner.
- Nach 3 Mauerfällen in Folge Rückzug um 3 Wellen.

## Qualität
- Jede Änderung an `sim-core` braucht grüne Tests vor dem Merge.
- Testwerte stammen aus `reference/wall_sim_v2b.py`. Abweichungen berichten, Tests nicht passend biegen.
- Szenen und Prefabs: nur ein Agent gleichzeitig, `.meta` Dateien nie von Hand ändern.
- Ein Agent pro Git Worktree, kleine Branches. Ablauf, Gates und Rollen: `docs/AGENTS.md`.
- Vor dem Merge: `scripts/test.sh`, bei Unity `scripts/validate_unity.py`. Review Agent aus `.claude/agents`.

## Stil
Deutsch, knapp, keine Gedankenstriche in Texten für Sam.
