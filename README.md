# Unsteady

**Simulator VR de tremor (Parkinson / tremor esențial) pentru empatie și auto-testare a mișcării.**

Proiect pentru cursul *Introducere în Realitate Mixtă (IMR)*, FII Iași, 2026.

Unsteady este o experiență pentru **Meta Quest 2** cu două moduri:

- **Empatie:** aplicația adaugă un tremor artificial pe mâna virtuală, pe care îl vezi și îl simți prin vibrația controllerului, în timp ce faci sarcini de zi cu zi: torni apă, apeși butoane, scrii. Scopul e să înțelegi cât de greu devin gesturile banale pentru cineva cu tremor.
- **Testează-ți mâna:** un mini-joc care măsoară tremorul real al mâinii tale și îți dă un rezultat orientativ, ușor de înțeles (verde / galben / roșu). *Rezultat orientativ, nu diagnostic medical.*

## Echipa

| Membru | Zonă |
|---|---|
| Alexie Tudor | Tremor + vibrație, integrare, review PR-uri |
| Cavaleru Ștefan | Obiecte apucabile, turnatul apei |
| Vasilica Anca | Tastatura (butoane poke), materiale |
| Schipor Andrei Alexandru | UI: panou de control, meniu de start |

## Stadiu

| Funcționalitate | Stare |
|---|---|
| Bucătărie graybox, la scară reală, cu collidere | ✅ |
| Tremor pe controllere (sinus + zgomot Perlin), mâna și obiectul apucat tremură | ✅ |
| Niveluri: Oprit / Ușor / Moderat / Sever | ✅ |
| Profiluri: Parkinson (~5 Hz, scade când miști mâna) și esențial (~8 Hz, crește la mișcare) | ✅ |
| Vibrația controllerului, sincronizată cu tremorul | ✅ |
| Panou de control în lume (nivel, profil, vibrație) | ✅ |
| Meniu de start: Empatie / Testează-ți mâna | ✅ |
| Paharele de sticlă: turnatul apei cu jet realist, inel care urcă cu apa și se face verde la nivelul țintă (60% ± 5%) | ✅ |
| Tastatură funcțională: 61 de taste reale (QWERTY), apăsate cu degetul / controllerul | ✅ |
| Sarcina de scris: cuvânt pe ecran, timp + greșeli + nivelul de tremor | ✅ |
| Materiale simple: pereți alb cald, mobilă stejar | ✅ |
| Modul Empatie complet: tutorial → alegi tremorul → stații (fără / cu tremor) → carduri „Știai că?” → rezultate | ✅ |
| Scrisul pe tablă cu markerul (stația 3), cu linii de ghidaj și măsurarea ieșirilor din rând | ✅ |
| Spirala Arhimede pe tablă (după cuvânt): abaterea medie de la ghidaj (mm) și cât din ea ai parcurs | ✅ |
| Desenele fără / cu tremor (cuvântul și spirala) una lângă alta, pe ecranul de rezultate | ✅ |
| Cana adaptată (capac + mai grea): a treia încercare la turnat, comparată în rezumat | ✅ |
| Sunete: scriptul `Sunete` + biblioteca de clipuri, legate în pahar, tastatură, tablă, flux și butoane | ✅ |
| Înălțimea capului: modul Floor pe cască, 1,20 m în simulator | ✅ |
| Stația de turnat legată de fluxul Empatie (stația 1): timp + ml vărsați | ✅ |
| Obiectele din bucătărie apucabile, cu fizică (măr, banană, castron, farfurie, burger, ghiveci, cană, coș) | ✅ |
| Bucătăria cu texturi, decor și lumini calde (baked) | ✅ |
| Testează-ți mâna: spirala + jocul cu sârma, scor de stabilitate 0–100 | ✅ |
| Jocul cu sârma: inelul nu poate ieși de pe sârmă (tras mai tare, se oprește în ea și contează ca atingere) | ✅ |
| Istoricul rezultatelor (salvat pe cască, buton „Istoric” în meniu) | ✅ (Ștefan) |

## Cum rulezi proiectul

1. Instalează **Unity 6.6 (6000.6.7f1)** din Unity Hub, cu **Android Build Support**. Altă versiune modifică fișierele proiectului.
2. Clonează repo-ul (de exemplu cu GitHub Desktop) și deschide folderul din **Unity Hub → Add project from disk**. Prima deschidere durează câteva minute, cât Unity regenerează `Library/`.
3. Deschide `Assets/Scenes/SampleScene.unity` și apasă **Play**.

**Fără cască:** scena folosește **XR Device Simulator**. Cu mouse-ul și tastatura controlezi capul și controllerele.

**Cu Quest 2 prin Quest Link:** pornește Meta Quest Link pe PC, conectează casca, activează Link din cască și apasă Play în Unity. Înainte de testul pe cască, dezactivează XR Device Simulator din scenă.

### Taste de test (în Play, în Editor)

| Tastă | Acțiune |
|---|---|
| F1 / F2 / F3 / F4 | Tremor Oprit / Ușor / Moderat / Sever |
| F5 | Schimbă profilul (Parkinson ↔ esențial) |
| F6 | Pornește / oprește vibrația |
| **Y** (controller stâng, și în cască) | Nivelul următor: Oprit → Ușor → Moderat → Sever (oprit în timpul modului Empatie) |
| **F8** | Modul Empatie: pornește / apasă butonul principal al panoului (Start, Continuă, Sari peste...) |
| **F9** | La stația de turnat: toarnă automat până se face inelul verde |
| **F7** | Pe tablă: scrie automat o linie de test (sau spirala) și apasă Gata |

**Comenzi de test fără tastatură** (doar în Editor, în Play): scrii numele comenzii în `Temp/unsteady_cmd.txt` și se rulează în jumătate de secundă.
`flux_start`, `flux_next` (modul Empatie) · `test_start`, `test_next` (Testează-ți mâna) · `turnare_test` · `tabla_test` · `sarma_test` · `tremor_obiect` (verifică dacă obiectul ținut tremură cu mâna) · `sarma_constrangere`, `sarma_apuca` (verifică dacă inelul rămâne pe sârmă) · `sunete_log` (scrie în consolă ce sunete pornesc, 20 s) · `istoric_log`, `istoric_arata`.
| **T** (simulator) | Trigger-ul controllerului: apeși butoanele cu raza |

Ca să testezi tastatura fără cască: în Play, selectează **Tastatura** și bifează **Test With Pc Keyboard**. Literele tastate pe PC apasă tastele virtuale, iar Enter trece la cuvântul următor.

Intensitățile se reglează live, în Play, din Inspector, pe obiectul **Tremor Manager**: amplitudinea în metri, rotația în grade, frecvența și puterea vibrației.

## Structura proiectului

```
Assets/
  Models/Graybox/        modelele FBX (bucătărie, pahar, tastatură, marker, tablă, țintă)
  Scenes/SampleScene     scena principală (o editează doar Tudor)
  Scenes/Dev/            scenele de test ale fiecăruia
  Scripts/Tremor/        TremorManager (stare: nivel, profil, vibrație)
                         TremorHand (tremorul și vibrația pe fiecare controller)
  Scripts/UI/            TremorPanel (panoul de control), StartMenu (meniul de start)
  Scripts/Tastatura/     TastaturaFunctionala (apăsarea tastelor + sarcina de scris), Tasta
  Scripts/Flux/          IStatie (contractul stațiilor), EmpatieFlow (modul Empatie), ScreenFade, InaltimeJucator
  Scripts/Tabla/         TablaScris (scrisul cu markerul pe tablă)
  Prefabs/UI/            PanouTremor, MeniuStart, PanouFlux
  Prefabs/Tastatura/     tastatura cu taste reale + ecran (Tastatura_Taste.asset = mesh-urile tastelor)
  Prefabs/Bucatarie/     bucătăria cu materialele aplicate
  Materiale/             Perete_AlbCald, Mobila_Stejar, Tasta
  Prefabs/Pahar/         paharul (același prefab pentru cel plin și cel gol)
  Scripts/Pahar/         Pahar (apa + jetul), StatieTurnare (stația 1); InelSemn e în Scripts/
  Scripts/Bucatarie/     meniul care face obiectele din bucătărie apucabile
  Scripts/Audio/         Sunete (API: Sunete.Tasta / Buton / Ding / Stropi), BuclaSunet, BibliotecaSunete
  Scripts/Joc/           SarmaJoc (jocul cu sârma, totul generat din cod)
  Scripts/Flux/          + TestMainaFlow (modul „Testează-ți mâna”, evenimentul SesiuneTerminata pentru istoric)
  Scripts/Tabla/         + DesenTabla / MasuraSpirala (desenele salvate și măsurarea spiralei)
  Scripts/Pahar/         + CanaAdaptata (a treia încercare la turnat)
  Scripts/Dev/           doar în Editor: comenzile de test din Temp/unsteady_cmd.txt
  Scripts/Date/          Istoric (salvează fiecare sesiune în istoric.json, ultimele 50)
  Scripts/UI/            + PanouIstoric (panoul „Istoric”: ultimele 10 sesiuni, cel mai bun scor, progresul)
docs/                    propunerea și structura proiectului (PDF)
```

### Cum funcționează tremorul

Poziția controllerului e controlată de cască în fiecare frame, deci nu poate fi mișcată direct. La pornire, `TremorHand` creează sub fiecare controller un obiect gol, `Tremor Pivot`, și mută sub el modelul și interactorii. Apoi mișcă doar pivotul. Astfel tremură mâna, raza și obiectul apucat, iar tracking-ul real rămâne neatins.

> Pe obiectele apucabile, debifați **Smooth Position / Smooth Rotation** din *XR Grab Interactable*. Altfel netezirea „înghite” tremorul.

### Meniul Unsteady din Unity

Uneltele de editor care construiesc automat componentele în scena deschisă:

1. **Adaugă tremorul în scena deschisă:** creează Tremor Manager și pune TremorHand pe controllere.
2. **Creează panoul de control (UI):** construiește PanouTremor deasupra mesei.
3. **Creează meniul de start (UI):** construiește MeniuStart în fața jucătorului și îl leagă de panou.
4. **Integrează tastatura + materialele în SampleScene:** pune tastatura lui Anca și materialele pe bucătărie.
5. **Fă tastatura funcțională (taste reale):** desparte modelul `Tastatura.fbx` în 61 de taste, le pune literele QWERTY și ecranul cu sarcina de scris.
6. **Integrează paharele (Ștefan) în SampleScene:** pune `Pahar` și `Pahar_Tinta` pe masă.
7. **Creează fluxul Empatie:** panourile (tutorial, instrucțiuni, card, rezultate), logica `EmpatieFlow` și înălțimea capului.
8. **Fă tabla funcțională:** markerul apucabil (se prinde ca un pix), cu vârf colorat, + `TablaScris` pe tablă.
9. **Integrează bucătăria cu decor (Anca) + lumina:** pune `Bucatarie_Decor` în locul graybox-ului, setează lumina caldă și rulează Generate Lighting.
10. **Integrează stația de turnat (Ștefan):** prefab-ul `Pahar` primește scriptul nou, paharul țintă devine tot un `Pahar`, apoi pune inelul (`SemnNivel`) și `Statie_Turnare` în scenă.
11. **Paharele din sticlă:** materialele `Sticla_Pahar`, `Apa_Pahar`, `Stropi_Apa` și normale netede pe modelul paharului.
12. **Obiectele din bucătărie apucabile:** collidere după formă, Rigidbody și XR Grab pe obiectele mici din `Bucatarie_Decor`; scoate bifa Static de pe ele.
13. **Tavan invizibil:** un collider fără mesh deasupra pereților, ca obiectele aruncate în sus să cadă înapoi în cameră.
14. **Modul Testează-ți mâna:** pune jocul cu sârma (`Joc_Sarma`) deasupra tastaturii și `Testeaza_Mana` (fluxul), legat de panou, meniu și tablă.
15. **Istoricul rezultatelor:** în scena **deschisă**, pune butonul „Istoric” în colțul meniului de start și panoul `PanouIstoric` (prefab). Salvarea nu are nevoie de nimic în scenă: `Istoric` ascultă singur `EmpatieFlow.SesiuneTerminata` și `TestMainaFlow.SesiuneTerminata`. Fișierul: `Application.persistentDataPath/istoric.json` (pe Quest: `Android/data/com.unsteady.imr/files/istoric.json`; în Editor pe Windows: `%USERPROFILE%/AppData/LocalLow/Unsteady/Unsteady/istoric.json`).
- **Utilitare → Biblioteca de sunete:** creează / selectează `Assets/Resources/Sunete/BibliotecaSunete.asset`, unde se pun clipurile audio.
- **Utilitare → Setări build Quest:** Android minim API 32, țintă 34, collidere pre-gătite, pachetul `com.unsteady.imr`.

## Cum lucrăm pe Git

Fiecare lucrează pe branch-ul lui (`feature/...`) și trimite munca printr-un **Pull Request** către `main`.

- Închide Unity înainte de **Pull**.
- Comite mereu fișierele `.meta` împreună cu fișierele lor.
- Nu edita `SampleScene`. Lucrează în scena ta din `Scenes/Dev/` și predă munca ca prefab.
- **Nu comite niciodată `LiberationSans SDF - Fallback.asset`.** Unity îl modifică singur la fiecare Play (adaugă literele cu diacritice). Dă-i **Discard changes** în GitHub Desktop.
- **Nu comite nimic din `Assets/Samples/`** (rig-ul XR, simulatorul): Unity le resalvează singur, iar modificările lor pot strica rig-ul la toți. Tot **Discard changes**.
- **Nu comite** arhive (`.zip`), build-uri (`.apk`), `.vsconfig`, `Assets/_Recovery/` sau folderul `Library/`. Înainte de commit, citește lista de fișiere din GitHub Desktop și debifează ce nu e al tău.

Planul detaliat al săptămânii, cu tutorialul GitHub, e în documentul de plan al echipei.

## Asset-uri preluate din alte surse

| Ce | Sursă | Licență |
|---|---|---|
| Rig-ul XR (XR Origin), simulatorul, exemplele XRI | Unity VR Template + XR Interaction Toolkit Starter Assets | Unity Companion License |
| Fontul LiberationSans (TextMesh Pro) | TextMesh Pro | OFL |
| Decor bucătărie (frigider, microunde, chiuvetă, fructe...) | Kenney — Furniture Kit, Food Kit | CC0 |
| Texturi parchet, tencuială, furnir | Poly Haven | CC0 |
| Sunetul de apă turnată (`apa_bucla.wav`, tăiat și făcut buclă) | Freesound — „pouring_water_glass” de kmyers1316 (freesound.org/s/344595) | CC0 |

Restul (modelele graybox, scripturile, materialele, prefaburile, scena) au fost create în cadrul proiectului.

Celelalte sunete (`Assets/Resources/Sunete/Clipuri/`, în afară de apă) sunt **generate procedural** de noi, cu `Tools/genereaza_sunete.py` (Python + numpy/scipy), din zgomot filtrat și sinusoide — nu sunt preluate din altă parte. Rulează din nou scriptul ca să le regenerezi după ce schimbi ceva în el.

## Tehnologii

- Unity 6.6 (URP)
- OpenXR + XR Interaction Toolkit 3.5
- TextMesh Pro
- Blender (graybox și modelare)

## Documente

- **Main Modules** (User Story Map, Journey Map, Wireframing, Asset Creation):
  https://docs.google.com/document/d/1EuX3HJGTSEAaGFsn2P1BvLrRb7iNKADKtk8dG9IKw-g/edit
- [`docs/Unsteady_Propunere_IMR.pdf`](docs/Unsteady_Propunere_IMR.pdf): propunerea proiectului
- [`docs/Unsteady_Structura_v2.pdf`](docs/Unsteady_Structura_v2.pdf): structura proiectului și scenariul de detecție
