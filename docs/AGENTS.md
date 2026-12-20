# Arbeiten mit Agenten

Regel: Agenten arbeiten parallel, Sam spielt jeden Meilenstein auf dem iPhone und merged.

## Rollen
- **Sim Agent**: arbeitet nur in `sim-core` und `reference`. Gate: `scripts/test.sh` gruen.
- **Unity Agent**: Szenen, Prefabs, UI. Pro Zeitpunkt nur einer, weil Szenen und Prefabs sich schlecht mergen lassen.
- **Review Agent** (`.claude/agents/reviewer.md`): prueft jeden Branch vor dem Merge.
- **Balance Guard** (`.claude/agents/balance-guard.md`): prueft Aenderungen an Parametern gegen die 8 Ziele.

## Ablauf pro Aufgabe
1. `scripts/worktree.sh new <aufgabe>` legt Worktree und Branch `agent/<aufgabe>` an.
2. Agent arbeitet dort, kleine Commits, nichts ausserhalb der Aufgabe.
3. Gates: `scripts/test.sh`, bei Unity zusaetzlich `scripts/validate_unity.py` und `scripts/build-ios.sh`.
4. Review Agent berichtet. Sam entscheidet ueber den Merge.
5. `scripts/worktree.sh remove <aufgabe>`.

## Vier Gates
1. Alle Sim Tests gruen vor jedem Merge.
2. Batchmode Build erzeugt ein Xcode Projekt (unter 15 Minuten).
3. Validierungsskript fuer Szenen und Prefabs ohne Fehler.
4. Sam spielt den Meilenstein auf dem iPhone.

## Unity Projekt anlegen (sobald Unity installiert ist)
- Projekt unter `unity/` anlegen (2D URP, Version 6.3 LTS). Alles in `unity/Library` ist ignoriert.
- `sim-core/src/Gatewright.Core` als Assembly `Gatewright.Sim` einbinden, `noEngineReferences` an. Quellcode nicht doppelt halten: Ordner in `unity/Assets` verlinken oder Package Referenz nutzen, Agent legt das per Aufgabe fest.
- `scripts/unity/BuildScript.cs` nach `unity/Assets/Editor/` kopieren.
- `.meta` Dateien immer committen, nie von Hand aendern.
- Einstellungen: Asset Serialization auf Force Text, Version Control auf Visible Meta Files.
- UnityYAMLMerge als Merge Tool eintragen (siehe `.gitattributes`).

## Offen
- CI (GitHub Actions) fehlt. Sie braucht beim Push das Recht `workflow`, das `gh` standardmaessig nicht hat.
- `build-ios.sh` und `BuildScript.cs` sind ungetestet, bis Unity laeuft.
