# Armor Integrity 1.6 AP05-06 – RimWorld 1.6 / 1.7

Armor Integrity ist ein schlankes Rüstungssystem mit Armored-Up-/Vanilla-Layerreihenfolge, eigener Verschleißformel, Restschaden durch mehrere Schichten und genau einem kontextbezogenen Rüstungsbalken.

## 1. Layer-Reihenfolge

Für das tatsächlich getroffene Körperteil wird `WornApparel` von hinten nach vorne geprüft – dieselbe Grundreihenfolge wie in RimWorld und Armored Up.

Nur Apparel, das `CoversBodyPart(part)` erfüllt und aktive Sharp-AR besitzt, nimmt an der Berechnung teil.

Nach allen passenden Apparel-Schichten kommt intrinsische Rüstung aus Pawn-Stats, z. B. Gene, Implantate oder natürliche Rüstung.

## 2. Armor-Kanal

Armor Integrity verwendet absichtlich **Sharp-AR für jeden rüstungsrelevanten Treffer**.

Blunt und Heat werden nicht als parallele Zustandskanäle abgesenkt.

## 3. Verschleiß

Pro Schicht:

`Verschleiß in Prozentpunkten = Damage × AP / aktuelle Sharp-AR × DegradationFactor`

Standard:

`DegradationFactor = 0.10`

Die aktuelle AR wird vor diesem Treffer gelesen.

## 4. Block und Weitergabe

Nominaler Blockanteil für nicht explosive Treffer:

`NominalBlock = min(1, currentAR / AP)`

Explosive Treffer verwenden ab 1.5 die gesonderte Formel in Abschnitt 11.

Nach dem Block wird AP wie bisher weitergegeben:

`RestAP = AP × (1 - EffectiveBlock)`

Der Restschaden bekommt zusätzlich einen einstellbaren Dämpfungsfaktor:

`RestDamage = Damage × (1 - EffectiveBlock) × PassthroughDamageFactor`

Standard für Fernkampf und Explosionen:

`PassthroughDamageFactor = 0.75`

Der Regler reicht von 0.25 bis 1.00. Er wird nach jeder tatsächlich verarbeiteten Rüstungsschicht erneut angewendet. AP bekommt keinen zusätzlichen Koeffizienten.

**Nahkampf verwendet ab 1.5.1 unabhängig von diesem Regler standardmäßig die adaptive Dämpfung:**

`MeleePassthroughDamageFactor = 1 - 0.75 × EffectiveBlock`

Die optionale Einstellung „Alte Nahkampf-Restschadensdämpfung verwenden“ reaktiviert exakt den alten Faktor 0.25. Sie ist standardmäßig deaktiviert. Die Nahkampferkennung erfolgt über den tatsächlich laufenden `Verb_MeleeAttackDamage`-Kontext. DamageDef-Namen werden dafür nicht erraten. AP wird im Nahkampf weiterhin normal nach dem Blockanteil weitergegeben; siehe Abschnitt 12.

## 5. Haltbarkeitsgrenze bei großen Treffern

Eine Schicht darf nicht mehr blocken, als ihre verbleibende Integrität tragen kann.

Wenn der Treffer mehr Verschleiß verlangen würde als noch Zustand vorhanden ist:

`CapacityFraction = verbleibender Zustand / verlangter Verschleiß`

`EffectiveBlock = NominalBlock × CapacityFraction`

Die Schicht wird vollständig verbraucht und der nicht mehr tragbare Teil desselben Treffers geht weiter.

Damit kann ein schwaches Kleidungsstück keine riesige Explosion vollständig verschlucken.

## 6. Apparel-HP

Apparel-Zustand ist direkt an seine HP gekoppelt:

- 100% Zustand -> 100% Sharp-AR
- 70% Zustand -> 70% Sharp-AR
- 0% Zustand -> Apparel wird zerstört

Nachkommastellen des berechneten HP-Verlusts werden gespeichert.

Beispiel:

`0.27 + 0.27 + 0.27 + 0.27 = 1 echter HP Verlust + 0.08 Rest`

Auch der gespeicherte Rest zählt bereits für die effektive Sharp-AR und den Balken.

Wenn ein Item repariert wird, wird ein alter Fractional-Rest automatisch verworfen.

## 7. Intrinsische Rüstung

Intrinsische Rüstung hat keine Apparel-HP und verwendet deshalb `AI_IntrinsicArmorWear`:

- 30% Battered -> 30% weniger Sharp-AR
- 100% Battered -> 0 Sharp-AR
- Gen/Implantat/natürliche Rüstung wird nicht zerstört
- Standardregeneration: 50 Prozentpunkte pro RimWorld-Tag

Wenn intrinsische Rüstung durch einen großen Treffer vollständig erschöpft wird, geht der verbleibende Teil desselben Treffers an den Körper weiter.

## 8. Der eine Rüstungsbalken

Armor Integrity speichert nur das Körperteil des letzten rüstungsrelevanten Treffers.

Für dieses Körperteil wird jedes Mal dieselbe äußere-zu-innere Reihenfolge wie im Kampf verwendet:

1. aktuelle äußerste noch vorhandene Armor finden
2. ist sie unbeschädigt -> kein Balken
3. ist sie beschädigt -> ihr exakter Zustand wird angezeigt
4. ist sie zerstört -> die nächste überlebende Schicht wird automatisch zur äußeren Schicht
5. gibt es auf diesem Trefferpfad kein Apparel mehr -> intrinsisches Battered anzeigen
6. tote Pawns zeigen keinen Balken

Beschädigte innere Kleidung wird also nicht mehr angezeigt, solange darüber eine intakte Rüstungsschicht liegt.

Der Balken ist bewusst zurückhaltend gestaltet: etwas schmaler, dünner, mit transparentem dunklem Hintergrund und gedämpften halbtransparenten Zustandsfarben, damit er sich besser in die RimWorld-Kartenansicht einfügt.

## 9. AP-Fallback

Wenn die eingehende AP null oder unbrauchbar ist:

`AP = Damage × FallbackAPPerDamage`

Standard:

`0.015`

## 10. Nicht enthalten

Bewusst nicht übernommen wurden:

- Blunt Trauma
- zufälliger Leak-through
- Armored-Up Layer-Bonus
- Primitive-vs-Guns-Malus
- Hard-Armor-Blunt-Bonus
- globale Damage-/AP-Multiplikatoren (der separate Explosions-AP-Regler ist kein globaler Multiplikator)
- 10%-Mindestwirkung zerstörter Rüstung
- Schutz, der Armor künstlich bei 1 HP hält

## Kompatibilität 1.6 / 1.7

Die Mod-Identität bleibt unverändert:

- Modordner: `ArmorIntegrity`
- Package-ID: `phillipfrei.armorintegrity`
- vorhandener Versionsordner `1.6` bleibt erhalten
- RimWorld 1.7 verwendet den zusätzlichen Versionsordner `1.7`

Die 1.6-DLL wird weiterhin gegen RimWorld 1.6.4871 / .NET Framework 4.7.2 gebaut. Die 1.7-DLL wird separat gegen die aktuellen RimWorld-1.7-Referenzen / .NET 10 gebaut. Dadurch muss keine 1.6-DLL in 1.7 wiederverwendet werden.

## Installation

1. Alte `ArmorIntegrity`-Version vollständig aus dem Mods-Ordner löschen.
2. Den neuen `ArmorIntegrity`-Ordner einsetzen.
3. Armored Up und alte separate Battered-Bar-Addons deaktivieren.
4. Harmony und Armor Integrity aktivieren.
5. RimWorld vollständig neu starten, weil die DLL nicht zur Laufzeit neu geladen wird.

Bei aktiviertem `Debug-Kampflogging` schreibt jede verarbeitete Schicht Damage, AP, Sharp-AR, Blockanteil, Kapazität, Verschleiß und Restwerte ins Player.log. Zusätzlich stehen dort jetzt `mode=MeleeAdaptive|MeleeLegacy|Standard|Fire(...)|Explosion(...)` und der je Schicht tatsächlich verwendete `pass=`-Faktor.


## 1.4: Optionaler Gebäudeschutz

Standardmäßig deaktiviert. Unter Optionen → Mod-Einstellungen → Armor Integrity → Gebäudeschutz aktivieren.
Die acht Regler geben die zusätzliche Schadensreduktion an (0–100%). Standardwerte:

| Schadensart | Andere Gebäude | Wände/Fels |
|---|---:|---:|
| Scharfer Nahkampf | 60% | 90% |
| Stumpf | 50% | 70% |
| Fernkampf | 80% | 80% |
| Explosion | 20% | 0% |

Wände werden über ThingDef.IsWall erkannt; natürliche und erzführende Felsen zählen ebenfalls zur Wandgruppe.
Optionale Felsimmunität verhindert direkte Fernkampftreffer vollständig, nicht Explosionen oder Bergbau.
Geschütze, Hive und als Mechcluster-Bedrohung/-Gebäude definierte Objekte sind standardmäßig ausgenommen.
Bergbau, Einsturzschäden und BluntCrushing bleiben unverändert; vorhandene Spiel-/Mod-Multiplikatoren bleiben bestehen.
Explosive Treffer haben Vorrang vor Fernkampf; Nahkampfkontext verhindert die Fehleinstufung von Gewehrkolbenschlägen.
Wenn Victor.WallsAreSolid aktiv ist, wird der Gebäudeschutz automatisch ausgesetzt; Pawn-Rüstung bleibt aktiv.
Keine XML-Extensions-Abhängigkeit, keine globalen Def-Änderungen. Modded DamageWorker, die Thing.TakeDamage umgehen, werden nicht erfasst.
1.4 ist zunächst ein Testbuild; KI-Belagerungsverhalten und Sonderwaffen anderer Mods benötigen Spieltests.

## 11. Version 1.5 – Feuer und Explosionen

Unter Optionen → Mod-Einstellungen → Armor Integrity → Pawn-Rüstung:

| Regler | Bereich | Standard |
|---|---:|---:|
| Rüstungsverschleiß durch Feuer | 0–10× | 1× |
| Explosionsdurchdringung | 0,5–25× | 5× |

Beide Regler sind in 0,1×-Schritten einstellbar. Alte Einstellungen werden beibehalten; fehlende neue Werte verwenden die Standardwerte. Der Reset der Pawn-Rüstung setzt beide zurück.

**Feuer:** Flame, Burn und nicht explosive DamageDefs mit einem DamageWorker_Flame (oder davon erbender Klasse) multiplizieren ausschließlich den angeforderten Armor-Integrity-Verschleiß. 0× verhindert diesen Verschleiß (nicht unabhängig davon verursachte Vanilla-/Mod-Schäden an Gegenständen); die bestehende Blockformel und AP bleiben gleich. Die Kapazitätsgrenze kann indirekt den weitergegebenen Schaden beeinflussen. Laser/Beam, AcidBurn und andere Heat- oder Sharp-DamageDefs werden nicht allein wegen ihrer Rüstungskategorie als Feuer behandelt.

**Explosionen:** Als isExplosive definierte DamageDefs (z. B. Bomb, BombSuper, Thump) haben Vorrang. Einmal pro Rüstungsberechnung, nach Auflösen einer eventuellen Fallback-AP, gilt:

`AP_eff = AP × Explosionsmultiplikator`

`NominalBlock = aktuelle Sharp-AR / (aktuelle Sharp-AR + AP_eff)`

Die erhöhte AP fließt auch in den Verschleiß ein. Die vorhandene Kapazitätsgrenze, Rest-AP und Restschadensdämpfung gelten pro Schicht; der Multiplikator wird auf inneren Schichten nicht erneut angewendet. Explosive Treffer verwenden den einstellbaren Standard-Passthrough-Faktor auch dann, wenn sie im Nahkampf ausgelöst werden. Ein als Flame (nicht isExplosive) definierter Feuereffekt bleibt Feuer, selbst wenn er durch eine Flächenwirkung ausgelöst wird. Unklassifizierte Spezial- und Rüstungs-Bypass-Schäden folgen weiterhin dem bisherigen Verhalten.

Beispiel für 50 Schaden, 10% AP, 200% Sharp-AR, volle Kapazität und genau eine Schicht, Passthrough 75%: bei 0,5× ca. 0,91, bei 5× 7,5 und bei 25× ca. 20,83 Restschaden vor weiteren Spielmodifikatoren. 1× bedeutet unveränderte AP, aber weiterhin die neue Blockformel.

Diese Regeln betreffen nur Pawn-Rüstung. Der optionale Gebäudeschutz und Battered-Balken bleiben unverändert. Die Debug-Ausgabe nennt bei Feuer den Verschleißfaktor und bei Explosionen den AP-Faktor.

## 12. Version 1.5.1 – adaptive Nahkampf-Restschadensdämpfung

Die bisherige Nahkampfformel reduzierte den Restschaden zusätzlich bei jeder beteiligten Rüstungsschicht um 75%, selbst wenn die Schicht durch den Treffer vollständig verbraucht wurde und nur wenig Schaden tatsächlich blockiert hatte.

Ab 1.5.1 ist die zusätzliche Dämpfung standardmäßig proportional zum effektiven Blockanteil (einschließlich der Haltbarkeitsgrenze):

`RestDamage = Damage × (1 - EffectiveBlock) × (1 - 0.75 × EffectiveBlock)`

Der alte Algorithmus bleibt im Mod erhalten:

`RestDamage_legacy = Damage × (1 - EffectiveBlock) × 0.25`

Unter Optionen → Mod-Einstellungen → Armor Integrity → Pawn-Rüstung kann „Alte Nahkampf-Restschadensdämpfung verwenden“ jederzeit aktiviert werden. Die Auswahl wird gespeichert, bisherige Installationen verwenden standardmäßig die neue Formel, und der Pawn-Einstellungsreset schaltet die alte Variante wieder aus. Getragene und intrinsische Rüstung verwenden dieselbe Auswahl; AP, Verschleißformel, Fernkampf, Explosionen und Gebäudeschutz bleiben unverändert. Der Verschleiß innerer Schichten kann durch höheren weitergeleiteten Schaden steigen.

Regressionstest: 64.000 Nahkampfschaden mit 10% AP, drei anfangs intakte Schichten (100%, 80%, 260% Sharp-AR) und Standard-Verschleißfaktor. Alte Formel: ca. 13.500 / 1.005 / 0 Restschaden; dritte Schicht verliert ca. 0,97 Prozentpunkte Integrität. Neue Formel: ca. 47.672 / 32.494 / 0; dritte Schicht verliert ca. 84,48 Prozentpunkte. Ein One-Shot wird nicht garantiert.

## 13. Version 1.6 AP02 – vorbereitete Rüstungsgeräusche

Die zwei vom Nutzer gelieferten OGG-Sounds werden jetzt mit eigenen SoundDefs in beide Versionsordner paketiert. Die ausgewählten konservativen Grundlautstärken sind 20 (Nahkampf) und 25 (Fernkampf), statt der anfangs erwogenen höheren Referenzwerte. Die Lautstärkewerte entsprechen den SoundDef-Einheiten, nicht Prozentwerten eines Reglers. MapOnly, distRange 0–70, pitchRange 0,96–1,04, maxSimultaneous 2 je SoundDef.

| SoundDef | Clip | volumeRange |
| --- | --- | ---: |
| AI_ArmorMeleeBlocked | ArmorIntegrity/Impact/MeleeBlocked | 20~20 |
| AI_ArmorRangedBlocked | ArmorIntegrity/Impact/RangedBlocked | 25~25 |

AP02 ist ein installierbarer Zwischenstand. Die neuen Sounds sind noch nicht an Treffer gekoppelt. In AP03 folgt der dynamische Abspielfaktor (voll ab 80% abgefangenem Schaden); deduplizierte Treffererkennung und die zwei Benutzerregler folgen in den nächsten Arbeitspaketen. Der bestehende Kampfcode ist bis auf die Versionsmeldung unverändert. Die Grundlautstärken werden später im Spiel abgeglichen. Die Messdaten zu den OGG-Dateien stehen in Documentation/AP01_Pegelmessung.json.

## 14. Version 1.6 AP03 – dynamische Rüstungstreffergeräusche

Die beiden SoundDefs aus AP02 (Grundwerte 20 und 25) werden über die RimWorld-Sound-API `SoundInfo.InMap` und `PlayOneShot` am getroffenen Pawn abgespielt. Ein Sound-Kontext beobachtet den Schaden einer normalen `Thing.TakeDamage`-Ausführung; auch bei mehreren Rüstungsberechnungen in diesem Ereignis wird nur ein eigener Clip abgespielt. Es werden ausschließlich die Eingangswerte und endgültigen Restwerte der Armor-Integrity-Berechnung gesammelt, über alle Rüstungsschichten, einschließlich intrinsischer Rüstung und der tatsächlichen Restschadensdämpfung, nicht der HP-Verschleiß.

`Blocked = clamp01(1 − SummeRestschaden / SummeEingangsschaden)`

`volumeFactor = min(1, Blocked / 0.8)`

0% abgefangen = stumm; 20% = 25% Lautstärke; 40% = 50%; 60% = 75%; 80–100% = volle Grundlautstärke. Kein eigener Ton bei Feuer, Explosionen, AcidBurn, Vaporize, Bergbau, Einsturz oder nicht als Nah-/Fernkampf erkanntem Schaden. Kein Ton für unveränderten Schaden. Der Ton wird am Ort des Treffers abgespielt, auch wenn der Pawn durch den Treffer stirbt. Der Nahkampfkontext und Tool-Angaben haben Vorrang. Fernkampf wird über den DamageDef-/Waffenkontext erkannt. Nicht standardmäßig über Thing.TakeDamage/ArmorUtility abgewickelte Angriffe anderer Mods sind nicht garantiert erfasst.

AP03 spielt maximal einen eigenen Ton pro normalem DamageInfo-Ereignis, noch nicht garantiert pro mehrteiliger Attacke. Vanilla-Sounddefs, Treffergeräusche und deren Auslösung wurden nicht verändert; mögliche Doppelgeräusche mit Vanilla oder Mods werden in AP04 geprüft. Die beiden individuellen 0–100%-Regler folgen in AP05. Die Kampfberechnung wird nicht geändert; im Debug-Kampflog steht zusätzlich der pro Ereignis verwendete Abspielwert. Das Spielverhalten und die Lautstärke müssen noch praktisch getestet werden.

## 15. Version 1.6 AP04 – doppelte Rüstungstreffergeräusche vermeiden

AP04 erweitert den AP03-Schadenskontext um einen Angriffskontext für `Verb_MeleeAttack.TryCastShot` und `Bullet.Impact(Thing, bool)`. Mehrere normale DamageInfo-Ereignisse (z. B. ExtraDamages eines Projektils) desselben Angriffs auf denselben Pawn werden zusammengefasst. Die Lautstärke bleibt nach Gesamtschadensanteil gewichtet. Andere Angriffe behalten den AP03-Fallback von maximal einem eigenen Ton pro DamageInfo. Verschiedene einzelne Projektile eines Feuerstoßes bleiben verschiedene Treffer.

Die lokal geprüfte RimWorld-1.7-DLL ruft Abprall-Effektierer in `DamageWorker_AddInjury.ApplyToPawn` auf, `SubEffecter_SoundTriggered.SubTrigger` spielt ihren Ton ab, und der Nahkampf-Hit-Ton folgt nach `ApplyMeleeDamageToTarget`. AP04 puffert deshalb gezielt die Vanilla-Sounds Deflect_Metal, Deflect_General, MeleeHit_Metal_Sharp, MeleeHit_Metal_Blunt und BulletImpact_Metal nur im passenden, geschützten Pawn-Trefferkontext mit übereinstimmender Karte und Trefferposition. Sie entfallen nur, wenn der eigene Ton erfolgreich angefordert wurde. Bei fehlendem Clip, Abbruch oder Ausnahme wird der Originalton wiedergegeben. Der von SoundHitPawn ausgewählte Nahkampf-Hit-Ton wird bei vollständiger Blockade ebenfalls ersetzt; bei einem teilweise durchdrungenen Treffer bleibt er erhalten. Funken, Trefferanimationen, andere Waffen-, Schuss-, Wund- und Schildsounds bleiben grundsätzlich unverändert. Kein globaler Mute und keine globalen Def-Änderungen. In den Debug-Zeilen steht zusätzlich replacedVanilla.

Die drei Angriffspatches sind optional und werden bei fehlender passender Spielmethode nicht installiert; modded Angriffe außerhalb der Standard-Methoden verwenden weiterhin den DamageInfo-Fallback. Genaue Laufzeit-/Hörtests und Abgleich mit Sonderangriffen anderer Mods stehen aus. Das bestehende Rüstungssystem und die Grundlautstärken 20/25 bleiben unverändert. Individuelle Lautstärkeregler folgen in AP05.


## 16. Version 1.6 AP05-06 – Lautstärkeregler und Testbuild

Unter Optionen → Mod-Einstellungen → Armor Integrity → Pawn-Rüstung → Rüstungsgeräusche stehen zwei unabhängige Regler von 0 bis 100% in 1%-Schritten. Der Standardwert ist jeweils 100%. Die Einstellung wird sofort in der Audiowiedergabe berücksichtigt, in der normalen RimWorld-Modkonfiguration gespeichert und durch den Pawn-Rüstungsreset wieder auf 100% gesetzt. Alte Konfigurationen ohne die neuen Felder verhalten sich wie AP04.

`Endlautstärke = Grundlautstärke × min(1, Blocked / 0.8) × Benutzerregler`

Die SoundDef-Grundwerte 20 (Nahkampf) und 25 (Fernkampf) bleiben bestehen. Die Tabelle zeigt den Abspielfaktor relativ zum jeweiligen Grundwert, vor Distanz-, Spiel- und Systemlautstärke.

| Abgefangener Schaden | Regler 100% | Regler 50% |
|---:|---:|---:|
| 0% | 0% | 0% |
| 20% | 25% | 12,5% |
| 40% | 50% | 25% |
| 60% | 75% | 37,5% |
| 80–100% | 100% | 50% |

Bei 0% wird der jeweilige eigene Sound nicht abgespielt; der AP04-Ersatz von Originalgeräuschen ist für diese Angriffsart deaktiviert. Wenn beim gepufferten Treffer keine eigene Wiedergabe erfolgt, werden die Originalgeräusche wieder freigegeben. Keine Änderung der Schadensrechnung, Rüstungshaltbarkeit, Gebäudeschutzregler oder Battered-Anzeige durch die Audioeinstellungen. Das Debug-Kampflog zeigt `blocked`, `autoVolume`, `volumeFactor` (endgültiger Abspielfaktor) und `replacedVanilla`.

### AP06: Praktischer Test in RimWorld 1.7 und 1.6

Der CI-Build prüft beide DLLs, die Rechenregeln und die paketierten Sounddateien. Ein erfolgreicher automatischer Build ersetzt keinen Spiel-/Hörtest. Nach dem Neustart auf die Meldung Loaded Armor Integrity 1.6 AP05-06 achten. Für den Hörtest eine konstante Spiel-/Systemlautstärke und Kameradistanz wählen, Debug-Kampflogging einschalten.

- Je einen normalen Nahkampf- und Schusstreffer gegen ungerüstete sowie stark und schwach gerüstete Pawns testen. Bei 0% Block kein eigener Ton; ab 80% voller Abspielfaktor, darunter proportional leiser.
- Nahkampfregler 0%, Fernkampf 100% und anschließend umgekehrt: jeweiliger eigener Clip aus, Originalton erhalten, andere Trefferart unverändert. Beide bei 50% testen.
- Menü schließen, Spiel neu starten, gespeicherte Werte prüfen. Pawn-Rüstungsreset testen (setzt auch andere Pawn-Regler zurück).
- Getragene und intrinsische Rüstung, mehrere Schichten und zerstörte Rüstung testen; zusätzliche Projektilschäden eines Angriffs sollen nicht mehrere eigene Clips auslösen. Tödliche Treffer ebenfalls testen.
- Feuer, Explosionen, Wand-/Felstreffer, Treffer ohne Block sowie fehlgeschlagene Angriffe: keine neu eingeführten Rüstungstöne. Normale Schuss-, Wund- und Schildgeräusche sowie Treffereffekte bleiben erhalten.
- Auf doppelte metallische Geräusche, fehlende Clips, unpassende Lautstärken und Harmony-/Sound-Fehler im Player.log achten. Sonderangriffe anderer Mods separat prüfen.

