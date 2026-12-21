# API Vertrag für den Prototyp (drei Agenten parallel)

Gilt für diese Runde. Wer eine Zeile ändern will, meldet es im Bericht und ändert sie nicht still.

## Eigentum an Dateien
- **Agent A (Kern)**: alles unter `sim-core/` außer den Dateien von C; neu `sim-core/src/Gatewright.Core/package.json`, `Gatewright.Sim.asmdef`, Änderungen an `GameState.cs`, `SaveData.cs`, `Program.cs` der Tests, `unity/Packages/manifest.json` (nur eine Zeile).
- **Agent B (Oberfläche)**: nur neue Dateien unter `unity/Assets/Gatewright/Game/` (inklusive `Gatewright.Game.asmdef`).
- **Agent C (Speichern)**: nur neue Dateien unter `sim-core/src/Gatewright.Core/Persistence/` und `sim-core/tests/Gatewright.Core.Tests/Persistence/`.
- Keine Szenen, keine Prefabs, keine `.meta` Dateien anlegen. Unity erzeugt `.meta` beim Öffnen.

## Namespaces und Assembly
- Kern: Namespace `Gatewright.Core`, Assembly `Gatewright.Sim` (asmdef, `noEngineReferences: true`, `autoReferenced: true`), eingebunden als lokales Paket `com.gatewright.sim` mit Pfad `file:../../sim-core/src/Gatewright.Core` in `unity/Packages/manifest.json`.
- Speichern: Namespace `Gatewright.Core.Persistence`, liegt in derselben Assembly (Ordner unter Gatewright.Core).
- Oberfläche: Namespace `Gatewright.Game`, Assembly `Gatewright.Game` (referenziert `Gatewright.Sim`, `Unity.TextMeshPro` wird NICHT benutzt, nur `UnityEngine.UI` aus com.unity.ugui 2.7.0 und die eingebaute Standard Schrift).

## Vom Kern gelieferte API (Agent A), `GameState` in `Gatewright.Core`
Bestehend und unverändert im Verhalten (Bot Modus, Standard): `Tick()`, `Offline(double hours, bool ad)`, `CanPrestige()`, `Pending()`, `Gain(double days)`, `EndRun(double days)`, `Income(bool mo=false)`, `Strength`, `Danger`, Felder `Gold, EarnA, EarnO, Own[5], Mgr[5], Lw, Lt, Lg, Wave, Wt, FallT, Falls, Attempts, Row, Retreats, BossDone, Meta, NPrest, T`, `P` (GatewrightParams), `E` (EraParams), `TargetEra()`, `LMinOf(int)`, `BizOk()`.

Neu:
```csharp
public bool PlayerMode;                      // false = Bot Modus (alle bestehenden Tests), true = Spieler kauft selbst
public double CostBusiness(int i);           // = Cb(i)
public double CostManager(int i);            // = Biz[i].mgr
public double CostDefense(DefenseKind k);    // = Cd((int)k)
public bool TryBuyBusiness(int i);           // false wenn Gold fehlt oder i ungültig
public bool TryBuyManager(int i);            // false wenn schon gekauft, Betrieb Own[i]==0 oder Gold fehlt
public bool TryBuyDefense(DefenseKind k);
public double WallHpNow();                   // = WallHp()
public double DangerNextWave();              // Danger(Wave, Row, 1.0) ohne Varianz, nur Anzeige (0..1+)
public double IncomePerSecond();             // = Income() (aktiv, mit Mauerfall Malus)
public double BaseIncome(bool mo = false);    // Income ohne Mauerfall Malus (Income nutzt es)
public double AdGoldReward();                 // Gold gegen Werbung: BaseIncome(true) * AdGoldMinutes * 60 (nur Betriebe mit Manager), aendert nichts
public double GrantGiftGold(double amount);   // nur Gold, nicht EarnA/EarnO (Siegel unveraendert), gibt Betrag zurueck
public enum DefenseKind { Wall = 0, Turret = 1, Guard = 2 }   // Anzeige: Mauer, Türme, Garde
```
Regeln `PlayerMode == true`: `Tick()` ruft `Spend()` NICHT auf. `Offline()` kauft nur Verteidigung automatisch (kein Betriebskauf, keine Manager), damit die Mauer offline nicht fällt. Alles andere gleich. `Spend()` bleibt im Bot Modus unverändert.

### Laufende Mauer HP (eigene Mechanik, nicht im Referenzmodell `wall_sim_v2b.py`)
```csharp
public double WallDmg;                       // fehlende Mauer HP, 0 = voll. Gespeichert in SaveData (Feld fehlt = 0, negativ wird 0)
public bool WallHpRunning();                 // P.WallHpMode == 2 || (P.WallHpMode == 1 && PlayerMode)
public double WallHpCurrent();               // max(0, WallHp() - WallDmg), ohne laufende HP = WallHp()
public double DangerNextWaveWithDamage();    // DangerNextWave() + WallDmg / WallHp(), ab 1,0 fällt die Mauer in der nächsten Welle (Anzeige)
public double WallHpAfterNextWave();         // max(0, WallHpCurrent() - DangerNextWave() * WallHp()), Anzeige
```
Parameter in `GatewrightParams`: `WallHpMode = 1` (0 aus wie Referenz, 1 nur Spielermodus, 2 immer, nur für Balance Prüftests), `WallRegenPerSec = 0.01` (Anteil der Max HP je Sekunde, voll nach 100 s).
Regeln: Eine Welle addiert `d * WallHp()` zu `WallDmg`; ist `d + WallDmg / WallHp() >= 1`, fällt die Mauer mit der bestehenden Fall Regel, danach `WallDmg = 0`. Mauer Ausbau lässt `WallDmg` gleich (aktuelle HP steigen um die Differenz). Offline nie Schaden, Regeneration über die echte Abwesenheit. `Reset()` setzt `WallDmg = 0`. Der Bot Modus (alle Referenztests) nutzt die Mechanik nicht.

### Vorschau für den Ära Reset (nur lesen)
```csharp
public double GmFor(double meta);            // 1 + P.MetaBonus * meta, wie gm() der Referenz; Gm() = GmFor(Meta)
public double GmAfterRun(double days);       // GmFor(Meta + Gain(days)), Einkommensfaktor nach EndRun(days), ändert nichts
```

`SaveData` (Agent A, Signaturen bleiben): `string SaveData.Save(GameState g)`, `GameState SaveData.Load(string json, GatewrightParams p, EraParams e)`. Kein `System.Text.Json` mehr (handgeschriebener Leser und Schreiber), gleiches Roundtrip Verhalten, das Feld `PlayerMode` wird mitgespeichert.

## Vom Speichern gelieferte API (Agent C), Namespace `Gatewright.Core.Persistence`
```csharp
public sealed class OfflineReport {
  public double HoursReal;        // echte Abwesenheit, nach Korrektur negativer Zeit auf 0
  public double HoursCredited;    // nach Cap (P.OffCapH, mit Ad P.AdCapH), vor der Wirksamkeit (OfflineEff)
  public double GoldEarned;       // g.EarnO Differenz
  public int WavesAdvanced;       // g.Wave Differenz (kann negativ nicht sein)
  public bool Capped;             // true wenn die echte Zeit das Cap überschritt
  public bool ClockWentBackwards; // Uhr zurückgestellt oder SavedAt in der Zukunft
}
public static class SaveService {
  public static GameState LoadOrNew(string dir, GatewrightParams p, EraParams e, DateTime utcNow, bool adBoost, out OfflineReport report); // report == null bei neuem Spiel
  public static bool Save(string dir, GameState g, DateTime utcNow);  // false bei Schreibfehler, wirft nicht   // atomar (Temp Datei, dann ersetzen), behält eine .bak Datei
  public static bool Delete(string dir);  // löscht save.json, .bak und .tmp, andere Dateien (settings.json) bleiben; false bei IO Fehler
  public static OfflineReport ApplyOfflineSince(GameState g, long sinceUtcMs, GatewrightParams p, DateTime utcNow, bool adBoost); // Gutschrift im Speicher bei Rückkehr aus dem Hintergrund, gleiche Regeln wie LoadOrNew
}
```
Dateiname `save.json` im Ordner `dir`, Umschlag mit `Version`, `SavedAtUtcMs`, `State` (der JSON String von `SaveData.Save`). Bei defekter Hauptdatei wird `.bak` versucht, dann neues Spiel. `LoadOrNew` setzt `PlayerMode = true` für ein neues Spiel.

## Von der Oberfläche erwartete Nutzung (Agent B)
- Startet automatisch per `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]`, baut die gesamte Oberfläche per Code (uGUI Canvas, Hochformat, Safe Area), braucht keine Szenenänderung.
- Spielschleife: sammelt `Time.unscaledDeltaTime`, ruft `GameState.Tick()` je volle Sekunde. Debug Zeitfaktor (x1, x10, x60) über einen kleinen Knopf, nur in Development Builds und im Editor sichtbar.
- Beim Start `SaveService.LoadOrNew(Application.persistentDataPath, ...)`, speichert alle 20 s (`AppLifecycle`, Intervall als Parameter), einmal beim Verlassen (`OnApplicationPause(true)` oder `OnApplicationFocus(false)`) und bei `OnApplicationQuit`. Rückkehr: Gutschrift im Speicher über `SaveService.ApplyOfflineSince` ab Verlassen plus live gespielter Zeit, genau einmal, danach speichern.
- Einstellungen (Ton, Vibration) in eigener Datei `settings.json` (`GameSettings`, fehlendes Feld = Standard). Spielstand zurücksetzen löscht nur den Spielstand.
- Zeigt: Gold und Einkommen je Sekunde, fünf Betriebe (Stufe, Kosten, Kaufen, Manager kaufen), Verteidigung (Mauer, Türme, Garde mit Stufe, Kosten, Kaufen), Welle mit Fortschrittsbalken und Gefahr der nächsten Welle, Ära, Mauerfall Meldung (kurz einblenden, wenn `Falls` steigt), Willkommen zurück Fenster nach Offline mit `OfflineReport`, Prestige Bereich (Siegel, Gewinn bei Reset, Knopf nur wenn `CanPrestige()`), kleines Hilfe Etikett.
- Texte Deutsch, knapp, keine Gedankenstriche. Zahlen kurz formatieren (1,2K, 3,4M, 5,6B und so weiter bis Dezillion Stil Abkürzungen, mit Kultur unabhängiger Formatierung).

## Begriffe Ära und Abschnitt (Entscheidung Sam, Option A)
- Ära: ein Lauf zwischen zwei Ära Resets, Ära 1 ist der erste Lauf (`NPrest + 1`). Die fünf Dorf Hintergründe folgen den Läufen, ab Ära 5 bleibt das letzte Bild.
- Abschnitt: `EraLen` Wellen, die letzte ist die Bosswelle. In `reference/wall_sim_v2b.py` und im Kern heißt das "Aera" (`era = wave // era_len`, `BossDone`, `TargetEra()`, beide 0 basiert). Für Spieler heißt es Abschnitt, 1 basiert. Der Reset Hinweis nennt den Boss von Abschnitt `TargetEra() + 1`.
- Einzige Stelle für die Zählung in der Anzeige: `Gatewright.Game.EraLogic` (Game/Logic/EraLogic.cs). Kern und Referenz bleiben unverändert.

## Monetarisierung (Schnittstellen, noch ohne SDK)
Reine Logik in `unity/Assets/Gatewright/Game/Logic/Monetization.cs`, `Entitlements.cs`, `MonetizationControllers.cs`, `InterstitialPolicy.cs` (Namespace `Gatewright.Game`, kein UnityEngine, Tests in `MonetizationTests.cs` und `AdsPacksTests.cs`).
```csharp
public enum AdResult { Completed, Skipped, Failed }
public interface IRewardedAds { bool IsReady(string placement); void Show(string placement, Action<AdResult> onDone); }      // freiwillig, onDone genau einmal, Main Thread
public interface IInterstitialAds { bool IsReady(string placement); void Show(string placement, Action<AdResult> onDone); } // Pflichtwerbung, gleicher Vertrag
public static class AdPlacements { OfflineDouble = "offline_double_ad"; WelcomeGold = "welcome_gold"; InterstitialBreak = "interstitial_break"; }
public static class ProductIds { AdsFree = "adsfree", InstantRewards = "instant_rewards", StarterPack = "starter_pack", SupporterPack = "supporter_pack"; LegacyNoAds = "no_ads"; }
public enum RewardMode { Ad, Instant }   // AdRewardRules.Mode(Entitlements), Instant nur mit instant_rewards
public enum ProductStatus { Unavailable, Available, Owned, Pending }
public enum PurchaseResult { Purchased, Cancelled, Failed, Pending }
public sealed class ProductInfo { string Id; ProductStatus Status; string PriceText; } // PriceText nur vom Dienst, sonst null
public interface IPurchases { bool IsReady { get; } ProductInfo GetProduct(string id); void Buy(string id, Action<string, PurchaseResult> onDone); void Restore(Action<string[], bool> onDone); }
```
- Threading: Alle Callbacks von `IRewardedAds`, `IInterstitialAds` und `IPurchases` müssen auf dem Unity Main Thread kommen. Ein SDK, das auf einem eigenen Thread meldet, holt den Aufruf selbst zurück (z. B. Warteschlange im `Update`).
- Implementierungen: `Null*` (nie bereit, Standard ohne SDK) und `Fake*` (deterministisch, keine Preise) für Rewarded, Interstitial und Käufe.

### Produkte (Entscheidung Sam, 21.12.2026)
| Id | Shop Titel | Wirkung |
|---|---|---|
| `adsfree` | Adsfree | Keine Pflichtwerbung, freiwillige Werbeknöpfe bleiben (mit Werbung) |
| `instant_rewards` | Werbebelohnungen sofort | Werbe Belohnungen per Klick ohne Werbung |
| `starter_pack` | Startpaket | Inhalt offen |
| `supporter_pack` | Unterstützerpaket | Inhalt offen |

- `entitlements.json` (`{"Version":1,"Owned":["adsfree"]}`): Die alte Id `no_ads` gilt beim Lesen und Gutschreiben als `adsfree` (`ProductIds.Normalize`). Fehlt die Datei, gibt es keine Berechtigungen.
- Shop Reihenfolge: Adsfree, Werbebelohnungen sofort, Offline Zeit verdoppeln (Rewarded), Startpaket, Unterstützerpaket (`UiLayoutCalc.ShopMaxEntries = 5`). Texte ohne Preis, der Preis kommt nur vom Dienst (`PriceText`).
- Matrix (`AdRewardRules`, Entscheidung Sam 21.12.2026: Adsfree entfernt nur die Pflichtwerbung):

| Pakete | Werbeknöpfe | Knopftext | Pflichtwerbung |
|---|---|---|---|
| keins | sichtbar, Werbung ansehen | "Ansehen", "Länger sammeln, Werbung ansehen", "+X Gold, Werbung ansehen" | ja, nach Regeln |
| nur adsfree | sichtbar, Werbung ansehen | wie keins | nein |
| nur instant_rewards | sichtbar, sofort ohne Werbung | "Sofort abholen", "Länger sammeln, sofort abholen", "+X Gold, sofort abholen" | ja, nach Regeln |
| beide | sichtbar, sofort ohne Werbung | wie oben | nein |

- `EntitledRewardedAds` legt die Pakete vor den Rewarded Dienst: Instant meldet sofort `Completed` (auch ohne SDK), sonst der echte Dienst (auch mit adsfree). Nach einer echten Werbung (nicht Failed) meldet er das an die Interstitial Policy (Abstand).

### Freiwillige Werbung (Rewarded)
- `OfflineAdController` ("Offline Zeit verdoppeln" = Obergrenze `OffCapH` 4 h auf `AdCapH` 8 h): Beim Laden rechnet `SaveService` mit `adBoost = false`. Nach `Completed` rechnet der Controller `min(HoursReal, AdCapH) - HoursCredited` Stunden mit `GameState.Offline(h, true)` nach, `OffWaveCap` gilt für die ganze Abwesenheit. Nie bei Skipped oder Failed. Nach Gutschrift sofort `saveNow`.
- `WelcomeGoldController` (Platzierung `welcome_gold`, "Gold gegen Werbung"): Angebot nur nach echter Abwesenheit ab `GatewrightParams.AdGoldMinAwayH` (0,5 h), nie bei zurückgestellter Uhr. Betrag `GameState.AdGoldReward()` = `BaseIncome(true) * AdGoldMinutes * 60` (30 min Einkommen nur der Betriebe mit Manager wie offline, ohne Abzug durch Mauerfall; Entscheidung Sam 21.12.2026). Ist der Betrag 0 (kein Manager), gibt es kein Angebot. Er wird beim Angebot festgelegt und genau so gebucht. Gutschrift über `GameState.GrantGiftGold`: nur `Gold`, nicht `EarnA`/`EarnO`, ändert also die Siegel nicht. Höchstens einmal pro Willkommen Fenster (`Dismiss` bei "Einsammeln"; läuft dabei gerade die Werbung, bucht Completed noch, danach verfällt das Angebot auch bei Skipped oder Failed), nach Completed sofort `saveNow`.
- `Invalidate()` an beiden Controllern: `GameRunner.ResetGame` und `DoEraReset` rufen `MonetizationRuntime.InvalidateOffers()`. Ein Generationszähler sorgt dafür, dass eine gerade laufende Werbung danach nichts mehr bucht.
- Willkommen Fenster: Einsammeln, darunter Gold Knopf (falls Angebot), darunter "Länger sammeln" (falls Maximum erreicht). `WelcomeSheetModel.WithAd(canShow, showing, mode)`, `WithGold(...)`, `AfterAd`, `AfterGold`, Layout `UiModalLayout.Welcome(..., adVisible, goldVisible)`.

### Pflichtwerbung (Interstitial)
`InterstitialPolicy.Decide(AdBreak, AdBreakContext, adsFree, nowSec)` (Zeit als Unix Sekunden von außen), `InterstitialController.TryShow`. Regeln in dieser Reihenfolge:
1. Nie mit `adsfree`.
2. Nur an natürlichen Pausen: `WelcomeClosed` ("Einsammeln" gedrückt), `EraTransitionDone` (Karte "Ära N beginnt" ganz ausgeblendet, nur nach echtem Reset). `TabShop` und `TabEra` nur mit `InterstitialOnTabSwitch` (Standard aus, Unity meldet sie noch nicht).
3. Nie während Onboarding Hinweis, Kauf, Dialog (Willkommen, Einstellungen, Ära Dialog, Gebäudekarte), Übergangskarte oder einer laufenden Werbung.
4. Uhr zurückgestellt: nichts zeigen, Zeitpunkte auf jetzt, Intervall beginnt neu.
5. Nicht in den ersten Sitzungen, Spielzeit in der Sitzung, Obergrenze je Sitzung, Mindestabstand, Abstand nach Rewarded.

| Parameter (`MonetizationParams`) | Start |
|---|---|
| `InterstitialMinSessionsBeforeFirst` | 2 (frühestens Sitzung 3) |
| `InterstitialMinPlaySecondsInSession` | 180 |
| `InterstitialMinSecondsBetween` | 300 |
| `InterstitialMaxPerSession` | 3 |
| `InterstitialMinSecondsAfterRewarded` | 120 |
| `InterstitialOnTabSwitch` | false |
| `SessionGapSeconds` (neue Sitzung nach Hintergrund) | 1800 |

- Sitzungen: App Start (`MonetizationRuntime.Init`) und Rückkehr nach mindestens `SessionGapSeconds` (`OnReturn`). Zähler und letzte Pflichtwerbung in `ads_state.json` (`{"Version":1,"Sessions":3,"LastInterstitial":1766300000}`), fehlt die Datei, beginnt alles bei 0 (bestehende Spieler sehen frühestens in ihrer dritten Sitzung nach dem Update Pflichtwerbung). "Spielstand zurücksetzen" löscht diese Datei nicht.
- Gezählt wird nur eine sichtbare Pflichtwerbung (Completed oder Skipped), Failed zählt nicht.
- Unity: `UiWelcome.Collected` und `UiEraResetFlow` rufen `MonetizationRuntime.RequestBreak`, `UiHost` prüft im nächsten Frame mit `AdBreakContext` (`ProcessBreak`), die Pause verfällt danach.

### Unity
`Game/MonetizationRuntime.cs` (statisch). `GameRunner` ruft `Init`, `OnOfflineReport`, `OnReturn`, `Frame` (Spielzeit) und `InvalidateOffers`. Scripting Define `GATEWRIGHT_FAKE_STORE` schaltet die Fake Dienste ein, abgesichert mit `#if GATEWRIGHT_FAKE_STORE && (UNITY_EDITOR || DEVELOPMENT_BUILD)`, sonst Null Dienste. Ein echtes SDK meldet sich über `MonetizationRuntime.Register(ads, purchases, interstitials)` vor `Init`.

Regeln: Rewarded nur freiwillig, nie für Premium Währung. Kein Banner. Offline Cap 4 h, mit Rewarded oder `instant_rewards` 8 h. Keine erfundenen Preise.

### Beim echten SDK beachten
- Kauf: Unity IAP oder StoreKit 2, Produkte `adsfree`, `instant_rewards`, `starter_pack`, `supporter_pack` als non consumable in App Store Connect, Belegprüfung, `Pending` (Ask to Buy), "Käufe wiederherstellen" (in den Einstellungen).
- Werbung: AdMob oder LevelPlay als `IRewardedAds` und `IInterstitialAds`. Frequency Capping im SDK oder Mediation Dashboard nie lockerer als `MonetizationParams` einstellen (am besten aus, die Policy entscheidet). Vorladen, Zeitlimit, Fehler als `Failed`, Audio und `Time.timeScale` während der Werbung pausieren, Callback erst nach dem Schließen.
- iOS: App Tracking Transparency Abfrage (`NSUserTrackingUsageDescription`) vor der ersten personalisierten Anfrage, also vor dem ersten Laden einer Werbung; ohne Zustimmung nur nicht personalisierte Werbung. SKAdNetwork Ids in der Info.plist. EU: Einwilligung (UMP oder IAB TCF CMP) vor ATT.
- Kinder und Alterseinstufung: Altersfreigabe in App Store Connect festlegen. Falls die App Kinder anspricht oder unter 13 genutzt wird: Kids Category Regeln (keine Drittanbieter Werbung mit Tracking), COPPA Flags im SDK (`tagForChildDirectedTreatment`, Unter Altersgrenze), Werbeinhalte im SDK auf passende Einstufung (z. B. G oder PG) begrenzen.
- App Store: Datenschutz Label (Nutzungsdaten, Geräte Id durch das Werbe SDK), Privacy Manifest des SDK prüfen.

