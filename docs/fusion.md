# Fusion

Deux fusions : Goku + Vegeta → **Gogeta**, Goten → **Gotenks**. Touche é (2). Fiches et techniques des persos : voir `docs/personnages.md`.

## Champs de fiche

| Fiche | Champs |
|---|---|
| perso d'origine (Goku, Vegeta, Goten) | `fusionCharacter`, `fusionKiCost`, `fusionDuration` ; `separationArrival` (classe `FusionArrival`), `separationFramesPerSecond` 30, `separationHideTime` 0,333, `separationShowTime` 0,433 ; `separationClip` (encore dans le code, **vide partout**) |
| perso fusionné (Gogeta, Gotenks) | `fusionArrivals` (1 par palier, 0 = normal ; vide = pas d'effet d'arrivée), `fusionArrivalFramesPerSecond` 30 |

| Fusion | `fusionCharacter` | `fusionKiCost` | `fusionDuration` | Formes permises |
|---|---|---|---|---|
| Goku / Vegeta → Gogeta | `Gogeta` | 50 (valeur Claude) | 180 s | normale seulement (pas de `tr2` SSJ) |
| Goten → Gotenks | `Gotenks` | 50 | 180 s | normale ou SSJ |

## Conditions et déroulé

- Conditions : forme normale, ou transformée si l'Override de la forme remplace `fusion` (`FormHasOwnFusionClip`) ; au sol ; hors attaque.
- `fusion.anim` (Goku, clip de base `Normal/tr2`) est joué par tout Override sans clip `fusion` propre → fusion refusée en forme transformée sans clip propre.
- Goten SSJ : `goten_ssj_fusion` → Gotenks SSJ, même palier, jauges gardées.
- Coroutine `Fusion` : paie le Ki → état **`Fusion`** (clip `fusion`, de face, tag `Attack`, vitesse `transformSpeed`) → `SetCharacter(perso fusionné)` puis controller du palier `ki.Level` ; PV / Ki gardés.
- Danse `tr2` : **15 images** (1,875 s) pour Goku, Vegeta, Goten normal et SSJ ; clips `fusion`, `vegeta_fusion`, `goten_fusion`, `goten_ssj_fusion` ; planches `tr2_0…14` (sans flash ni apparition du fusionné).
- Mémoire : `PlayerState.FusionOrigin` + `FusionEndTime` (sur `Time.time`, statiques, gardés aux portes).
- Mort = fusion finie, réapparition en perso d'origine ; F2 (menu de sélection) sans effet pendant une fusion.

## Effet d'arrivée (`FusionArrivalEffect`)

- `Scripts/Player/FusionArrivalEffect.cs` : objet `FusionArrival` aux pieds, calques derrière / devant le joueur (ordre ∓1).
- Fin de la danse figée sur `tr2_14` (Animator coupé), puis blink doré (points qui convergent, trait de lumière, silhouette blanche), colonne de lumière + anneaux dès 0,75 s, ≈ 2,5 s en tout.
- Duo caché à `fusionPairHideTime` 0,26 s ; perso fusionné (changé pendant qu'il est caché) montré à `fusionShowTime` 0,48 s.
- **Main rendue et chrono lancé dès l'apparition** du perso fusionné ; colonne et anneaux finissent de se dissiper seuls.
- L'effet **suit le perso** : `FusionArrivalEffect.Play(..., follow)`, position des pieds recopiée en `LateUpdate`. Pour un effet fixe : retirer l'argument `transform` de l'appel dans `PlayerController` ⏳.
- Mort pendant l'effet : `StopFusionEffect`.

| Perso fusionné | `fusionArrivals` | Planches (`Sprites/Effects/Fusion/`) |
|---|---|---|
| Gogeta | [0] normal | `fusion_gogeta_back` / `_front` : 1296×1560, 74 img 162×156 (8 col.), pivot (0,5 ; 32/156) = pieds, mesh Full Rect, 30 img/s (pixelfx `arcane/blink-in` doré + `ui/level-up` sans texte, silhouette `Gogeta/Normal/m0_bas`) ✅ |
| Gotenks | [0] normal, [1] SSJ | `fusion_gotenks_back` / `_front`, `fusion_gotenks_ssj_back` / `_front` : 74 img 162×156, pivot de Gogeta ; réglages de Gogeta (30 img/s, 0,26 / 0,48 s) ✅ |

## Défusion (blink inversé)

- Déclenchée en forme normale par Espace ou par la fin du chrono ; en SSJ / SSJ3, Espace ou la fin du chrono jouent d'abord le retour ; attend la fin d'une attaque / du fantôme / de l'atterrissage.
- Résultat : toujours le perso d'origine en forme **normale**.
- `PlayerController.Separation()` : blink doré joué **à l'envers** sur le fusionné jusqu'au trait de lumière, puis le trait s'ouvre en silhouette du perso d'origine (blink **à l'endroit**), sans colonne de lumière.
- Minutage : fusionné caché à `separationHideTime` 0,333 s, perso d'origine visible et **main rendue** à `separationShowTime` 0,433 s (≈ durée d'un `detransform`) ; refroidissement ~0,9 s de plus, perso jouable ; ≈ 1,34 s en tout.
- L'effet suit le perso ; perso changé pendant qu'il est caché (`EndFusion`) ; mort : `StopFusionEffect`.
- Planches `Sprites/Effects/Fusion/defusion_goku_back` / `_front`, `defusion_vegeta_back` / `_front`, `defusion_goten_back` / `_front` : 1536×800, 40 img 192×160 (8 col.), pivot (0,5 ; 0,2) = pieds, 30 img/s (13 img de resserrement / ouverture + 27 de refroidissement ; silhouette de Goku décalée d'1 px).
- Statut : Gogeta → Goku / Vegeta ⏳, Gotenks → Goten ⏳.
- Copies des anciennes séparations : `.claude/sauvegardes/2026-12-03_separation_gotenks/` (`tr0goten`, `gotenks_separation`).

## Passif hérité (`CharacterData.inheritedPassive`, `PassiveSource`) 🧪

- Gogeta a le passif (effet, icône, texte) du perso qui a lancé la fusion, dans toutes ses formes, jusqu'à la défusion (choix util. 24/12/2026).
- Sans fusion (choisi au menu F2) : passif de la fiche `inheritedPassive` = Goku pour `Gogeta` et `Vegeto`.
- Vegeto viendra des Potalas (pas encore en jeu) : la règle vaudra si `PlayerState.FusionOrigin` est rempli et si la fiche d'origine a `fusionCharacter` = Vegeto.
- Tout nouveau passif se lit sur `character.PassiveSource`, jamais sur `character` — sinon les fusions ne l'ont pas.
- Passifs de Goku et de Vegeta : voir `docs/personnages.md` « Passifs par ennemi autour ».

## Chrono de fusion

- `Scripts/UI/FusionTimer.cs`, enfant `FusionTimer` du `HUD`, sous l'horloge (« m:ss »), caché sans fusion : voir `docs/ui.md` (horloge et chrono).
