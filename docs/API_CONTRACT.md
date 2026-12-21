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
Reine Logik in `unity/Assets/Gatewright/Game/Logic/Monetization.cs`, `Entitlements.cs`, `MonetizationControllers.cs` (Namespace `Gatewright.Game`, kein UnityEngine, Tests in `MonetizationTests.cs`).
```csharp
public enum AdResult { Completed, Skipped, Failed }
public interface IRewardedAds { bool IsReady(string placement); void Show(string placement, Action<AdResult> onDone); } // onDone genau einmal, auf dem Unity Main Thread
public static class AdPlacements { const string OfflineDouble = "offline_double_ad"; }
public static class ProductIds { NoAds = "no_ads", StarterPack = "starter_pack", SupporterPack = "supporter_pack"; }
public enum ProductStatus { Unavailable, Available, Owned, Pending }
public enum PurchaseResult { Purchased, Cancelled, Failed, Pending }
public sealed class ProductInfo { string Id; ProductStatus Status; string PriceText; } // PriceText nur vom Dienst, sonst null
public interface IPurchases { bool IsReady { get; } ProductInfo GetProduct(string id); void Buy(string id, Action<string, PurchaseResult> onDone); void Restore(Action<string[], bool> onDone); }
```
- Threading: Alle Callbacks von `IRewardedAds` und `IPurchases` müssen auf dem Unity Main Thread kommen. Die Belohnung ändert den `GameState` und speichert sofort. Ein SDK, das auf einem eigenen Thread meldet, holt den Aufruf selbst auf den Main Thread zurück (z. B. über eine Warteschlange im `Update`).
- Implementierungen: `NullRewardedAds`, `NullPurchases` (nie bereit, Standard ohne SDK), `FakeRewardedAds`, `FakePurchases` (deterministisch, liefern keinen Preis).
- `Entitlements`: gekaufte Produkt Ids in eigener Datei `entitlements.json` neben `save.json` (`{"Version":1,"Owned":["no_ads"]}`). Fehlt die Datei, gibt es keine Berechtigungen. `SaveData` und `save.json` bleiben unverändert.
- `PurchaseController`: Kauf und Wiederherstellen, gekaufte Ids landen in `Entitlements` und werden gespeichert.
- `OfflineAdController` ("Offline Zeit verdoppeln" = Obergrenze `OffCapH` auf `AdCapH`): Beim Laden rechnet `SaveService` wie bisher mit `adBoost = false`. Nach `AdResult.Completed` rechnet der Controller `min(HoursReal, AdCapH) - HoursCredited` Stunden mit `GameState.Offline(h, true)` nach. `OffWaveCap` gilt dabei für die ganze Abwesenheit. Ergebnis gleich wie Laden mit `adBoost = true` (Test). Angebot nur wenn `Capped`, nie bei Skipped oder Failed, bleibt bei einem kurzen Neuladen (App Pause während der Werbung) stehen. Nach einer verbuchten Belohnung ruft der Controller sofort `saveNow` (Konstruktor Parameter, in Unity `GameRunner.SaveNow` über `MonetizationRuntime.Init(dir, state, saveNow)`).
- `ShopPageModel.Create(PurchaseController, OfflineAdController)`: Status je Eintrag (`ShopEntryState` Placeholder, Available, Owned, Unavailable, Pending). Ohne bereiten Dienst bleibt der Platzhalter mit gesperrtem Knopf. `ShopPageModel.Create()` bleibt reiner Platzhalter.
- Willkommen Fenster (neue Oberfläche, `UiWelcome`): Knopf "Länger sammeln, Werbung ansehen" über `MonetizationRuntime.OfflineAd`. Sichtbar nur bei erreichtem Maximum mit Mehrwert (`WelcomeSheetModel.AdVisible`), aktiv nur mit `CanShow` (`WelcomeSheetModel.WithAd`), nach `Completed` neue Werte über `WelcomeSheetModel.AfterAd`. Der Shop Eintrag nutzt dasselbe Angebot.
- Unity: `Game/MonetizationRuntime.cs` (statisch, kein MonoBehaviour). `GameRunner` ruft `Init` nach dem Laden und `OnOfflineReport` bei jedem Laden. `UiShell.Shop.cs` setzt Status und Knöpfe. Scripting Define `GATEWRIGHT_FAKE_STORE` schaltet die Fake Dienste ein, abgesichert mit `#if GATEWRIGHT_FAKE_STORE && (UNITY_EDITOR || DEVELOPMENT_BUILD)`, sonst Null Dienste. Ein echtes SDK meldet sich über `MonetizationRuntime.Register(ads, purchases)` vor `Init`.

Regeln: Rewarded Ads nur freiwillig, nie für Premium Währung, kein Interstitial, kein Banner (die Schnittstelle kennt nur Rewarded). Offline Cap hängt nie am Kauf: `Entitlements` (auch `no_ads`) ändern die Offline Obergrenze nicht. Keine erfundenen Preise.

Fehlt für das echte SDK:
- Kauf: Unity IAP (com.unity.purchasing) oder StoreKit 2, Produkte in App Store Connect anlegen, Belegprüfung (lokal oder Server), Umgang mit `Pending` (Ask to Buy), Knopf "Käufe wiederherstellen" (Pflicht bei Apple, steht im Einstellungs Panel, an `PurchaseController.Restore` über `MonetizationRuntime.RestorePurchases`).
- Werbung: AdMob oder Unity Ads (LevelPlay) als `IRewardedAds`, Vorladen, Zeitlimit, Fehler als `Failed`.
- iOS: App Tracking Transparency Abfrage (`NSUserTrackingUsageDescription`), SKAdNetwork Ids in der Info.plist, Datenschutz Einwilligung (UMP oder eigener Dialog für EU).
- App Store: Datenschutz Label (Nutzungsdaten, Geräte Id durch das Werbe SDK), Privacy Manifest des SDK prüfen.
