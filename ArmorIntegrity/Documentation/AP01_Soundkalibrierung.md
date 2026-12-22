# Armor Integrity 1.6 – AP01: Rüstungsgeräusche

## Status
Die beiden vom Nutzer bereitgestellten Sounddateien wurden in OGG/Vorbis, 44,1 kHz, mono konvertiert. Mono entspricht den untersuchten RimWorld-Impact-Sounds und dient der räumlichen Wiedergabe. Die Originaldateien bleiben unverändert. Kein Game-Sound wurde kopiert. AP01 enthält vorbereitete Assets, noch keine SoundDefs, keinen Harmony-Patch, keine neue DLL und keine Spielintegration.

## Assets
| Einsatz | Quelle | Modpfad | Länge |
| --- | --- | --- | ---: |
| Nahkampftreffer an Rüstung | floraphonic-swing-whoosh-metal-hit-7-234624.mp3 | Sounds/ArmorIntegrity/Impact/MeleeBlocked.ogg | 1,296 s |
| Fernkampftreffer an Rüstung | Rebound shot.mp3 | Sounds/ArmorIntegrity/Impact/RangedBlocked.ogg | 0,940 s |

## Pegelkalibrierung
Messung mit FFmpeg astats, nach Mono-Downmix und Resampling. Dynamik und Dauer bleiben erhalten; keine zusätzliche Kompression.
| Signal | Eingangs-Spitze dBFS | Angewandter Pegel dB | Ausgangs-Spitze dBFS | Ausgangs-RMS dBFS |
| --- | ---: | ---: | ---: | ---: |
| Nahkampf | 0,00 | −3,28 | −2,54 | −26,89 |
| Fernkampf | −0,28 | −2,22 | −3,13 | −27,31 |

Referenzen aus RimWorld 1.7 (bereitgestellte Dateien Core.zip und Assets.zip):
- MeleeHit_Metal_Sharp: volumeRange 25.81395, 8 OGG-Clips, Median RMS ca. −19,4 dBFS.
- MeleeHit_Metal_Blunt: volumeRange 20, 7 OGG-Clips, Median RMS ca. −16,0 dBFS.
- Deflect_Metal: volumeRange 33–38, ein OGG-Clip, RMS ca. −25,0 dBFS.
RMS über die gesamte Clipdauer ist wegen unterschiedlicher Längen und Hüllkurven kein direktes Maß für die subjektive Lautheit. Die neuen Sounds sind bewusst nicht auf die höheren RMS-Werte der kurzen Vanilla-Sounds angehoben worden. So werden Transienten nicht übersteuert. Keine Limiter-Kompression wurde angewandt.

## Verbindlicher Plan für AP02 und AP03
- Ursprünglich erwogene Startwerte: Nahkampf 25–26, Fernkampf 33–38. Nach Rücksprache in AP02 bewusst reduziert und verbindlich festgelegt: Nahkampf 20, Fernkampf 25.
- Beide SoundDefs MapOnly, distRange 0~70 als Vanilla-Referenz, kleine natürliche Pitch-Variation; Werte im Spiel feinjustieren.
- Ein Geräusch pro tatsächlichem Treffer, nicht pro Rüstungsschicht. Keine Sounds für Feuer oder Explosionen; vorhandene Waffengeräusche nicht global deaktivieren.
- Dynamik in AP03: blocked = clamp01(1 − finalDamage / incomingDamage) nach allen verarbeiteten Rüstungsschichten; volumeFactor = clamp01(blocked / 0.8) × eigener Lautstärkeregler. 80–100% abgefangen = volle Grundlautstärke, 0% abgefangen = stumm.
- Lautstärkeregler Nahkampf/Fernkampf 0–100%, Standard 100% der kalibrierten Grundlautstärke.
- Ausgaben keine Originalspiel-Assets. Mod-Ordner ArmorIntegrity und Package-ID bleiben unverändert.
- Klangpegel und Überlagerung mit vorhandenen Treffergeräuschen im Spiel prüfen, bevor die Werte als final gelten.

AP01 ist ein Asset-Zwischenstand und ersetzt nicht den installierten Mod.
