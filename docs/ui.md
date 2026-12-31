# Interface (UI)

Scripts dans `Scripts/UI/` (namespace `DBZ.UI`), sauf mention. Tout est dans le prefab `HUD` (`Prefabs/Common/HUD`), commun à toutes les scènes.

## HUD

### Cadre et barres
- `PlayerBars` : 239×64, centré en bas, **y 7** (bas des cases de la barre de raccourcis).
- `PlayerBars > Frame` = `ui_frame_hud.png` (copie de `ui_frame.png`, l'original reste intact) : fond vert (rayures noires et vertes pures, r ≤ 10, b ≤ 10) à **95 %** d'opacité ; cases, barres et biseaux gris-vert des ornements des coins opaques. ⏳
- `PlayerBars > FrameShadow` : ombre portée noire 50 %, décalée de 3 px à droite et vers le bas, dessinée seulement hors de l'image (`ui_frame_ombre.png` ; extension ouverte : `ui_frame_ombre_ouvert.png`, voir Extension du HUD). ⏳
- `PlayerBars` reçoit un `Canvas` + `GraphicRaycaster` au lancement (clics sur le bouton des stats et les cases).

| Objet | Position | Contenu |
|---|---|---|
| `HealthBar` | (75,−35) | `Fill` 150×4 (`hp_fill`), `Trail` dessous (`hp_fill_trail`) |
| `KiBar` | (72,−45) | `Fill` + `Transformed1Fill` … `Transformed4Fill` 153×4 (`ki_fill`, `ki_fill_1…4`) |
| `XpBar` | (70,−55) | `Fill` 130×1 (`xp_fill`), voir Barre d'XP |

- 1 px entre le bord de l'emplacement et le remplissage.
- Portrait : pas encore branché.

### `PlayerHud`
- `playerHealth` / `playerKi` vides = objet de tag `Player`.
- Remplissages = `Image` Filled horizontal.
- `transformedKiFills` (une par palier) : seule celle du palier actuel est affichée, sur la jauge bleue figée ; elle monte en `transformedFillDuration` 1,5 s puis suit le Ki.
- `xpFill` : barre d'XP (voir Barre d'XP).
- `PlayerBars > RageBar` [`RageBar`] (77,+11), 66×18, sur le bord haut du cadre : barre de rage, visible seulement si la fiche a `hasRage` ; dessinée au pixel dans une texture (12,5 img/s) : cadre `rage_cadre` / `rage_cadre_rouge` (rouge fixe pendant la rage), feu calculé (`Fire`), flamme penchée `rage_flamme` (6 img 8×9) ; les 3 images ont Read/Write coché (obligatoire) ; régénérer : `.claude/icones_competences/gohan_rage/exporter.py`. 🧪

### Traînée de PV
- `HealthBar > Trail` : sous `Fill`, même place ; `hp_fill_trail.png` = `hp_fill` recolorée en orange.
- `PlayerHud.healthTrailFill` : à un coup, la traînée garde les PV d'avant pendant `trailDelay` 0,4 s (relancé à chaque coup), puis se vide à `trailDrainSpeed` 1 (barre entière / s) ; soin : suit aussitôt. ⏳
- Chiffres blancs des dégâts reçus par Goku : voir `docs/combat.md`.

### `PixelPerfectCanvasScaler`
- Donne au Canvas le facteur entier de la Pixel Perfect Camera (champ vide = `Camera.main`) : le HUD grossit comme le jeu (×2 actuellement).
- Canvas en *Constant Pixel Size*, `referencePixelsPerUnit` 32.

## Compétences du HUD

### `SkillBar`
- `PlayerBars > Skills` [`SkillBar`] > 8 cases `SkillSlot`, de gauche à droite : `Passive`, `KiBlast`, `Transform`, `Fusion`, `Beam`, `Charged`, `Extra`, `Fly`.
- Tailles : 1 petite, 5 grandes, 2 petites ; intérieurs 14×10 (petites), 15×18 (grandes) ; cadres du HUD en x 73, 91, 111, 131, 151, 171, 192, 211.
- Chaque case : enfants `Icon`, `Filter`, `Char0…2` créés au lancement, + zone de survol transparente avec `SkillSlotHover`. `Skills` a un Canvas + `GraphicRaycaster`.
- Perso sans fusion (`CharacterData.fusionCharacter` vide) : cadre à **4 grandes cases** `ui_frame_hud_sans_fusion.png` (mêmes lignes de fond ; Dragon Balls en filigrane (traits plus clairs) complétées par symétrie sous les anciennes cases ; petites cases fixes, grandes en x 102, 122, 142, 162), case `Fusion` cachée, cases placées en `Slot.xWithoutFusion` (`SkillBar.ApplyLayout`, `hudFrame`, `frameWithFusion`, `frameWithoutFusion`) ; ombre et tous les autres réglages communs. Goku, Vegeta, Goten = 5 cases (24/12/2026). ✅
- Toute retouche de `ui_frame_hud.png` : relancer `.claude/icones_competences/hud_4_cases/cadre_final.py` et recopier le cadre sans fusion.
- Case 6 (`Extra`) libre pour l'instant ; pas de case pour le coup Ctrl.

### Icônes
- Lues dans la fiche du perso : `CharacterData.passiveIcon`, `kiBlastIcon`, `transformIcon`, `fusionIcon`, `beamIcon`, `chargedIcon`, `extraIcon`, `flyIcon` (vide = case vide), relues au changement de perso.
- Taille réelle, jamais étirées, centrées au pixel ; `alignBottom` (icône calée en bas) n'est plus utilisé.
- Transformation : `CharacterData.GetTransformIcon(palier)` (`transformedTransformIcons`, une par palier = icône de la transfo suivante), change dès le début de la transfo ; plus de palier suivant (`PlayerController.HasNextTransformation`) → icône grisée (`SkillBar.unavailableColor` 0,35). Goku : normal → SSJ, SSJ → SSJ3 (`skills_8`), SSJ3 → SSJ4 (`skills_9`), SSJ4 → SSJ4 grisée (23/12/2026). ⏳
- Fusion grisée si `PlayerController.CanFuseInCurrentForm` est faux (forme seule, sans tester Ki ni sol). ✅
- Icônes de Goku : planche `Sprites/skills.png` (194×20, Multiple, 32 PPU, Point), **cadres compris**, posée au pixel sur ceux du HUD : `skills_0` passif, `_1` Ki Blast, `_2` SSJ, `_3` fusion, `_4` Kamehameha, `_5` Genkidama, `_6` course (case 6, sans compétence), `_7` vol, `_8` SSJ3, `_9` SSJ4 ; petites 16×12, grandes 17×20. 🧪
- Vegeta : planche `Sprites/skills_vegeta.png`, même taille, même découpage (`skills_vegeta_0` … `_9`, mêmes numéros que Goku) ; passif (`_0`) et Ki Blast (`_1`, même icône que Goku : une seule pour tous les persos, choix util.), SSJ (`_2`) et SSJ2 (`_8`) reliés ; normal → SSJ, SSJ → SSJ2, SSJ2 → SSJ2 grisée ; fusion (`_3`), course (`_6`) et vol (`_7`) reliés, copies de celles de Goku (course et vol : les mêmes pour tous les persos, choix util.) ; Final Flash (`_4`, deux gants en coupe autour de l'éclat, de face) relié ; Big Bang (`_5`, bras tendu de profil, paume contre la boule) relié ; `_9` vide (pas de 3e transfo) (24/12/2026). ✅
- Piccolo : planche `Sprites/skills_piccolo.png`, même découpage (`skills_piccolo_0` … `_9`) ; passif (`_0`, cœur moitié rouge, moitié vert : PV à la place du Ki et vol de vie ; version à chevrons dans `.claude/sauvegardes/2026-12-24_piccolo_passif_chevrons/`), Ki Blast, course et vol (communs), Sans poids (`_2`, tête de face, antennes et oreilles ; même icône grisée une fois transformé), Toupie (`_4`, bras écartés, arcs blancs), Makankosappo (`_5`, rayon et spirale) reliés ; `_3` (fusion), `_8`, `_9` vides (24/12/2026). ✅ Autres persos : plus tard, un à un.
- Gohan (enfant, ado, Ultime) : planche `Sprites/skills_gohan.png`, même découpage (`skills_gohan_0` … `_9`) ; passif (`_0`, flamme rouge à cœur jaune, couleurs de l'aura de rage), Ki Blast (`_1`), course (`_6`) et vol (`_7`) communs reliés aux 3 fiches (24/12/2026) ; SSJ (`_2`) et SSJ2 (`_8`, éclairs + mèche sur le front) : mêmes icônes pour enfant et ado (choix util. ; l'ado montre donc la SSJ2 avant Sayaman ; Ultime : SSJ toujours grisée, il ne se transforme pas), tenue violette ; Kamehameha (`_4`) = celui de Goku, relié aux 3 fiches ; Masenko (`_5`) = boule dorée + 4 croix vertes (il soigne aussi, choix util.), relié aux 3 fiches. 🧪
- Trunks (normal, armure, enfant) : planche `Sprites/skills_trunks.png` (même découpage) ; Ki Blast (`_1`), course (`_6`), vol (`_7`) communs, SSJ (`_2`, raie au milieu, veste bleue), SSJ2 (`_8`, même tête + éclairs), épée et sang (`_4`), Burning Blast en feu (`_5`) (24/12/2026) ; armure : SSJ toujours grisée ; enfant : pas d'épée, case E vide ; passif (`_0`, 3 traits de vitesse + cœur presque vide à fond rouge sombre) relié aux 3 fiches. 🧪
- Goten : planche `Sprites/skills_goten.png` (même découpage) ; Ki Blast (`_1`), course (`_6`), vol (`_7`) communs, Kamehameha (`_4`) de Goku, SSJ (`_2`, cheveux de Goku, kimono à manches bleues), fusion (`_3`, Goten + Trunks enfant), poing étourdissant (`_5`, de face, aura jaune), passif (`_0`, « XP » + les deux flèches de Vegeta en vert), aussi relié à Gotenks (24/12/2026). 🧪
- Gotenks : planche `Sprites/skills_gotenks.png` (même découpage) ; communs (`_1`, `_6`, `_7`), SSJ (`_2`, cheveux de Goku, gilet gris à épaulettes jaunes), SSJ3 (`_8`), Volleyball (`_4`, ballon seul), Fantôme (`_5`, devant une explosion, sans yeux ni bouche) ; passif = `skills_goten_0` (24/12/2026). 🧪
- Gogeta : planche `Sprites/skills_gogeta.png` (même découpage) ; communs (`_1`, `_6`, `_7`), SSJ (`_2`, mèche sur le front, gilet à épaulettes orange), SSJ4 (`_8`, cheveux rouges), Blue (`_9`, tête de la SSJ en bleu), Big Bang Kamehameha (`_4`, boule, rayon et anneau), Poing du dragon (`_5`, tête de face) ; `transformedTransformIcons` = SSJ4, SSJ4 (palier 2 sauté), Blue, Blue ; passif hérité du perso d'origine (voir `docs/fusion.md`) (24/12/2026). 🧪
- Vegeto : planche `Sprites/skills_vegeto.png` (même découpage) ; communs (`_1`, `_6`, `_7`), SSJ (`_2`, deux mèches, Potara jaunes, tunique bleue), Toupie et lame (`_4`, lame et arc), Banshee (`_5`, quatre traits et impact) ; SSJ grisée une fois transformé ; passif hérité du perso d'origine (voir `docs/fusion.md`) (24/12/2026). 🧪
- Transformations de Goku (`skills_2`, `_8`, `_9`) et Vegeta (`skills_vegeta_2`, `_8`) : têtes de face, même visage pour tous (24/12/2026) ; anciennes versions de profil gardées dans `.claude/sauvegardes/2026-12-24_icones_transfo_profil/` (recopier les deux planches pour revenir). ⏳
- Icône grisée : `SkillBar.iconFrame` (`Sprites/UI/skills_cadre.png`, cadre seul) reposé par-dessus, le cadre reste doré. 🧪

### Pauses (filtre et compteur)
- Filtre : `cooldown_mask_big` / `small` (noir, coins arrondis), Image Filled verticale origine bas, alpha 0,6, rempli = reste / durée (`PlayerController.GetCooldown(slot, out total)` ; durées gardées par `StartCooldown`).
- Compteur en `ui_digits` + `ui_digits_dot` (2×8) : calé en bas de la case, centré sur la partie blanche (5ᵉ colonne = ombre ignorée, demi-pixel à droite), tronqué sans arrondi : ≥ 10 s en secondes (« 14 »), < 10 s en dixièmes (« 9.4 », « 0.3 ») ; 3 caractères au plus.
- Pauses affichées : A, E, R, vol (`flyCombatLockout` − `SecondsSinceFight`, rien en vol) ; transfo et fusion : aucune.

### Touches
- Lettre de la touche en bas à droite de chaque case, police 3×5 (`SkillBar.keyFont` = `PixelFont3x5`). ⏳
- Lue dans `InputSystem_Actions` : 1re touche clavier de l'action ; chiffre de la rangée du haut → « 1 » / « 2 », sinon nom affiché selon la disposition (« A » en AZERTY) ; relue chaque seconde (suivra le remappage).
- Cachée pendant la pause de la case ; rien sur le passif ni la case libre.

### Info-bulles
- `Scripts/UI/SkillTooltip.cs` (HUD > `SkillTooltip`, Canvas ordre 20 = au-dessus du menu) : cadre 9-slice `menu_quete_carte_ouverte`, font1, 160 px de large, 12 px au-dessus de la case survolée, gardée dans l'écran, recalculée toutes les 0,25 s ; case libre : rien. ⏳
- Contenu : nom + `[touche]`, puis la description seule (mots-clés remplacés) ; mentions FORME MAXIMALE / INDISPONIBLE gardées.
- Valeurs lues dans les vrais réglages : `PlayerController.GetSkillDetails(SkillSlot)` (mêmes choix que la décision : rayon de la forme, toupie, épée, Volleyball, poing, fantôme, Poing du dragon, Burning Blast, Makankosappo, Genkidama / Big Bang / Masenko ; pauses × points de Vitesse) + classe `Scripts/Player/SkillDetails.cs` ; `PlayerController.Num` = 2 décimales, point.
- Accès utilisés : `KamehamehaBeam.Damage` / `DamageInterval`, `ChargedTechnique.Damage` / `HealAmount` / `AreaText` (surchargés par `GenkidamaBall`, `BigBangBall`), `DragonFist.Damage`, `PlayerKi.KiBlastCost` / `KamehamehaCost` / `KamehamehaDrainPerSecond` / `GenkidamaCost` / `GetStage`.
- Bonus de dégâts : `PlayerStats.SkillDamageMultiplier` (points de Ki du joueur + objets). × `PlayerRage.DamageMultiplier` pendant la rage de Gohan.
- Texte en couleurs mêlées coupé aux espaces au pixel (`AddRichText` : une ligne = plusieurs `PixelText`).

### Textes : `Assets/Data/competences.yaml`
- Modifiable à la main ; lu par `Scripts/UI/SkillTexts.cs` (YAML simplifié). Accents ramenés par la police.
- Un bloc par fiche (`Goku`, `Vegeta`, `GohanAdo`…), bloc `Defaut` sinon ; entrées `passif`, `kiblast`, `transfo`, `fusion`, `rayon`, `charge`, `vol`, chacune avec `nom` / `description` (une ligne).
- Goku rempli en détail ; autres persos : noms et descriptions courtes de leurs techniques.
- Mots-clés entre accolades, remplacés par `SkillTooltip.Fill` (valeurs en or ; bonus et soin en vert) ; liste en tête du fichier :

| Mot-clé | Valeur |
|---|---|
| `{cout}` | coût |
| `{pause}` | pause |
| `{duree}` | durée |
| `{degats}` | dégâts, bonus compris |
| `{source}` | détail « (10 base + 1 stats + 0.5 objets + 5.75 rage) » (parties à 0 omises) |
| `{intervalle}` | intervalle entre deux coups (rayons) |
| `{degats_seconde}` | dégâts par seconde |
| `{zone}` | zone touchée |
| `{soin}` | soin |
| `{critique}` / `{critique_mult}` | chance / multiplicateur de critique |
| `{tic}` / `{tics}` | dégâts par tic / nombre de tics (saignement, brûlure) |
| `{effet}` | effet en plus |

- Mot-clé sans valeur pour la compétence → affiché « {nom?} » (faute à repérer). 🧪

## Extension du HUD (stats)
- Bouton rond 9×9 `StatsButton` (dernier enfant de `PlayerBars`, coin bas-gauche (8,5) du cadre, à cheval sur le portrait) : `hud_stats_bouton_ferme` (vide sombre) / `_ouvert` (vert), éclaircis au survol (`_ferme_survol` / `_ouvert_survol`, ×1,25, `MenuButton.Setup` remis à chaque changement d'état). ⏳
- Clic gauche : déroule / roule `PlayerBars > StatsExtension` [`Scripts/UI/HudStatsPanel.cs`, `RectMask2D`], 1er enfant (sous le cadre) : panneau **116×64** (`HudStatsPanel.Width`) à gauche du cadre, 100 px dépassent, le reste passe sous le portrait ; glissé de 0,15 s ; état gardé entre scènes (statique, fermé au Play).
- Fond `hud_stats_fond.png` (116×64) : coins droits du HUD retournés (colonnes 211-238 de `ui_frame`, barres effacées), rayures à 95 % comme le cadre.
- Ombres : `ShadowPanel` dans une zone masquée fixe `StatsExtension > ShadowClip` (`RectMask2D`, jusqu'à 3 px dans le cadre, `shadowClipX`), glisse avec le panneau sans chevaucher l'ombre du cadre ; panneau entièrement sorti : ombre propre masquée, `FrameShadow` passe à `ui_frame_ombre_ouvert.png` (342×67) à x −94 (champs `frameShadowClosed` / `frameShadowOpen`). Images d'ombre : `hud_stats_fond_ombre.png` (zone du masque agrandie de 3 px vers le bas).
- 10 valeurs réelles, rafraîchies toutes les 0,25 s, font1 (245,235,190), 2 colonnes × 5 lignes (colonnes à x 20 / 63, lignes tous les 10 px dès y 10) :

| Colonne gauche | Colonne droite |
|---|---|
| dégâts des coups (`MeleeDamageMultiplier`) | Ki max |
| dégâts des techniques (`SkillDamageMultiplier`) | recharge du Ki /s (`PlayerKi.RegenPerSecond`) |
| PV max | déplacement |
| régénération des PV /s | délais (−%) |
| chance de critique (`PlayerController.CriticalChance`) | vitesse d'attaque |

- Icônes 9×9 dorées (palette des ornements du HUD : (73,26,25), (178,108,23), (248,208,64), (255,239,90), (252,254,236), lumière en haut à gauche) : `hud_stat_coups`, `_tech`, `_pv`, `_regpv`, `_crit`, `_ki`, `_regki`, `_depl`, `_delai`, `_attaque`.
- Images dans `Sprites/UI/StatsPanel/` (Single, 32 PPU, Point, Full Rect) ; scripts de fabrication dans `.claude/sauvegardes/2026-12-20_hud_stats/` (`images.py`, `icones.py`, `fond_transparent.py` avec `ALPHA` 0,95, `ombres.py`).
- Effets des stats : voir section Menu du joueur (onglet STATS).
- Rage de Gohan : dégâts des coups / techniques, déplacement, critique, délais et vitesse d'attaque affichent le total, même couleur. 🧪

## Barre d'XP et niveaux

### `PlayerLevel` (`Scripts/Player/PlayerLevel.cs`)
- Statique, gardé entre scènes et à la mort, niveau 1 au Play ; courbes du classeur, réglées dans la fiche `Assets/Data/Resources/Equilibrage.asset` (`BalanceSettings`). 🧪
- 100 niveaux ; XP pour quitter le niveau N = 50 × N² (50, 200, 450 … 490 050 ; 16 417 500 en tout).
- **Essai** : `testStartLevel` de la fiche (1 = partie normale) démarre le Play au niveau voulu, points répartis selon `testStatShares` (Force 38 %, Ki 12 %, Endurance 28 %, Vitesse 22 % = Goku du classeur) ; éditeur seulement. 🧪
- Chaque niveau : +5 points de stats (`PlayerStats.AddPoints`) + message du jeu dans le chat « Niveau N ! +5 points de stats à répartir. ».
- XP d'un K.O. (`EnemyLevel` sur le prefab : niveau, rang, part) : normal 5 × N^1,25, élite × 3, boss = moitié de l'XP de son niveau, versée par `BossReward` à sa vraie mort ; × `CharacterData.xpMultiplier` (Goten / Gotenks : 2). Sans `EnemyLevel` (Cell Jr, Mini Yakon, `Enzime`, morceaux de Kid Buu) : 0. Punching-ball = niveau 1 (5 XP). 🧪
- Niveaux : 113 ennemis de `pv_ennemis.csv` ; boss : Raditz 6, Freezer 11, Dr Gero / C19 15 et C17 / C18 18 (moitié chacun), Cell 21 / 24 / 28, Yakon 30 (moitié), Dabura 31, Majin Buu 34, Super Buu 38, Kid Buu 41.
- Fenêtre PERSONNAGE : au-delà de 9999, XP en milliers (« 12K/45K »). ⏳
- Événements `Changed` / `LevelUp` ; niveau max : barre pleine, « MAX ».

### Barres
- HUD : `PlayerBars > XpBar > Fill` (3e emplacement du cadre, Image Filled, taille réelle 130×1 à (70,−55), ligne du milieu de l'emplacement), image `Sprites/UI/xp_fill.png` (130×1, dégradé bleu → cyan, 32 PPU, Point, sans compression), `PlayerHud.xpFill`.
- Fenêtre PERSONNAGE : barre, ratio et niveau branchés sur `PlayerLevel` (voir section Menu du joueur) ; `menu_barre_xp.png` tirée de `xp_fill` (rangée du milieu, haut / bas ×0,78) ; fond vide de la barre dans `menu_personnage.png` passé du violet au bleu nuit ((71,27,91) → (18,52,92), (29,19,35) → (10,22,38)) ; « 1 » gravé après « NIVEAU : » retiré de `menu_personnage.png` (x 190-197, y 170-178 ; image d'avant `menu_personnage_avant_niveau.png`) ; sauvegardes `.claude/sauvegardes/2026-12-20_xp/`.
- `Scripts/UI/XpBarAnimation.cs` (statique, partagé par `PlayerHud` et `CharacterPanel`, avancé une fois par image) : la barre file jusqu'à la nouvelle valeur en `Duration` 0,4 s (quel que soit le gain) ; passage de niveau = remplie jusqu'au bout, vidée, puis continue (un tour par niveau) ; niveau max : pleine. 🧪

### Effet de montée de niveau
- Effet pixelfx `holy/level-ring` (dans `C:/Users/datat/pixelfx`, copie dans `.claude/sauvegardes/2026-12-20_levelup/`) : anneau doré qui monte des pieds jusqu'au-dessus de la tête (`top` −34), étoiles laissées le long du corps, petit éclat en haut, 1 s.
- Planche `Sprites/Effects/LevelUp/levelup_anneau.png` (768×768, 2 × 31 images 96×96 `levelup_anneau_back_N` / `_front_N`, pivot = pieds (0,5 ; 16/96), 32 PPU, Point, Full Rect).
- `Scripts/Player/LevelUpEffect.cs` sur le prefab `Player` : à chaque `PlayerLevel.LevelUp`, deux calques enfants `LevelUpBack` / `LevelUpFront` (pieds à −14 px, calque du joueur, ordre ∓1, vol compris) joués à 30 img/s ; plusieurs niveaux d'un coup = rejoué. ⏳

## Barre de raccourcis
- Prefab `HUD` > `Hotbar` (sous `PlayerMenu`, Canvas imbriqué + `GraphicRaycaster`), collée au bord droit : ancre / pivot bas-droite, position (−4 ; 2), taille 260×205. ✅
- `Scripts/UI/HotbarPanel.cs` crée tout au lancement.

### Cases d'objets
- 6 cases `hotbar_case` (34×34 : liseré blanc 1 px, intérieur noir à 40 %, d'après la 1re case de la planche util. `gui/39.png`), 4 px entre deux cases (`SlotStep` 38), numéros 1-6 en font1 en (2,25) ; hauteur `SlotY`.
- Données `Scripts/Items/Hotbar.cs` (statique, gardée entre scènes et à la mort, vidée au Play) : `Set` (échange si l'objet est déjà dans une autre case), `Clear`, `Remove` (appelé par `Inventory.Remove`).
- `HotbarSlot` : on y glisse **n'importe quel objet** de l'inventaire (`InventorySlot` laisse glisser tout objet ; l'équipement refuse toujours les non équipables) ; case → case = déplacer / échanger ; lâché hors d'une case = retiré de la barre (reste dans l'inventaire) ; `ItemDrag.FromHotbarSlot`, icône portée ancrée sur le pivot de son canvas (`ItemDrag.Begin`).
- Pas de touches ni d'utilisation pour l'instant (touches à choisir avec le remappage, rien à consommer).
- `PlayerMenu.EnsureEventSystem` appelé au lancement : clics possibles sans avoir ouvert le menu.

### Bande de boutons
- Bande verticale `hotbar_bande` **32×200**, à droite des cases, bas au niveau du bas des cases ; 7 cellules **28×28** (`CellWidth` 28, `CellHeight` 28, `StripWidth` 32).
- Dessin : vert (contour (2,40,2), bord (0,150,0)), biseau clair haut-gauche / sombre bas-droite, séparateurs gravés avec rivets clairs sur les bords, dégradé vertical dans chaque cellule (sombre (14,70,14) en haut → clair (48,128,40) en bas), embouts dorés (couleurs du cadre du HUD) en haut et en bas.
- Survol : `hotbar_survol` = même dégradé ×1,45 ; boutons = `MenuButton` sur `hotbar_cellule` transparente ; `buttonIcons` [7].
- `StripShadow` : copie de la bande en noir 50 %, décalée de 3 px à droite et vers le bas.

| # (haut → bas) | Icône | Action |
|---|---|---|
| 1 | `hotbar_icone_inventaire` (capsule) | onglet Inventaire |
- Origine des icônes : reprises au pixel des images de l'util. (alpha seuillé à 128, fonds retirés) : parchemin (fond (104,176,216) retiré), tête de Goku `icone_tete.png` (fond beige retiré), engrenage de `bt_menu5.jpg` nettoyé (4 gris + trou (72,72,72), rendu symétrique) ; gemme verte de la bande de l'util. non utilisée.
| 2 | `Sprites/Characters/Goku/Normal/icone_tete.png` (25×16, déborde de la bande) | onglet Stats |
| 3 | `hotbar_icone_parchemin` (14×16) | onglet Quêtes |
| 4 | `hotbar_icone_social` (bulle) | onglet Social |
| 5 | `hotbar_icone_quetes` (radar) | rien |
| 6 | `hotbar_icone_dragonball` | rien |
| 7 | `hotbar_icone_options` (engrenage) | rien |

- Un clic ouvre le menu sur l'onglet ; re-clic sur l'onglet affiché = menu fermé. ⏳
- Images `Sprites/UI/Hotbar/` (Single, 32 PPU, Point, Full Rect) ; `hotbar_icone_stats.png` (tête SSJ) gardée, inutilisée ; scripts et sources dans `.claude/sauvegardes/2026-12-18_barre_droite/` (`barre.py`, `v4_icones.py`, `v5_bande.py`, `sources/`, anciennes versions dans `avant/`).

## Polices

### `PixelFont` et `PixelText`
- `PixelFont` (*Create > DBZ > Pixel Font*) : un sprite par caractère ; `proportional`, `spacing`, `spaceWidth`, `lineHeight`, `AdvanceOf`, `IsProportional`.
- `PixelFont.Get` cherche d'abord le caractère exact, puis sa majuscule simple (minuscules et accents ramenés aux majuscules dans les polices qui n'en ont pas).
- `PixelText` : texte en `PixelFont`, alignement gauche / centre / droite, avance lettre par lettre ; `Configure` (texte créé par code), `SetWrap`, `WrapToWidth` (coupure selon la largeur en pixels), `WrapCut` (aux espaces, mot trop long coupé au caractère), `Text`, `LineCount`, `LineHeight`.
- Les lettres prennent la couleur du texte (glyphes gris : clair 255 / foncé 109).

| Police | Planche | Asset | Usage |
|---|---|---|---|
| font1 | `Sprites/UI/ui_police_font1.png` (307×8, 63 caractères `!` à `_`, `ui_police_font1_<n>`) | `Sprites/UI/PixelFont1.asset` (proportionnelle, `spacing` 1, `spaceWidth` 3) | police par défaut du menu, des info-bulles, de l'horloge, de l'extension du HUD |
| 3×5 | `Sprites/UI/ui_police_3x5.png` (45 caractères A-Z 0-9 + - . , : ' % ! /, cases 4×6 + ombre (56,40,28), `ui_police_3x5_<car.>`) | `Sprites/UI/PixelFont3x5.asset` | touches des compétences |
| chat | `Sprites/UI/ui_police_chat.png` (563×11, 108 caractères `ui_police_chat_N`) | `Sprites/UI/PixelFontChat.asset` (proportionnelle, `spacing` 1, `spaceWidth` 3, `lineHeight` 11) | chat et bulles |

- Planches en Multiple, 32 PPU, Point, Full Rect.
- font1 : tirée de la capture util. `font1.bmp` (petite, 7 px + 1 rangée d'ombre) ; copies et scripts dans `.claude/sauvegardes/2026-12-17_statistiques/`.
- Police du chat : glyphes de la capture util. `font4.png` (0x20-0x7E ; majuscules 8 lignes, jambages g j p q y sur 2 lignes de plus) + `# % * @` de font1 + accents sur les minuscules (é è ê ë à â ä î ï ô ö ù û ü ç) ; majuscules accentuées = majuscule simple ; script et sources dans `.claude/sauvegardes/2026-12-19_police_chat/` (`police_chat.py`, `font4.png`, `chars.txt`).
- Textes dessinés dans les images du menu en font1 : voir section Menu du joueur (scripts `.claude/sauvegardes/2026-12-17_polices_menu/`).

## Chat

### Données et touches
- `Scripts/Social/ChatLog.cs` (statique, gardé entre scènes et à la mort, vidé au Play) : 100 messages au plus, `MaxLength` 120 caractères ; `AddPlayer(nom, texte, canal)`, `AddSystem(texte)` (message du jeu en or), `Changed` ; `Message.recipient` (canal Privé).
- Messages du jeu branchés : montée de niveau, rappel du canal Privé ; autres (zénis, combats…) plus tard.
- Action `Chat` : Entrée + Entrée du pavé (liaisons reprises d'`Interact`, qui n'a plus de touche) ; copie d'avant dans `.claude/sauvegardes/2026-12-19_horloge/InputSystem_Actions_avant_chat.inputactions`.
- Entrée ouvre (si aucune autre saisie en cours), Entrée envoie (vide = ferme), Échap ferme ; clic gauche à côté du chat pendant la saisie = fermé (`ClickedOutside` : hors du cadre, de la barre, du bouton et de la liste des canaux). ⏳
- Texte lu par `Keyboard.onTextInput` (disposition du clavier) ; Retour arrière : une lettre à l'appui, puis en continu après `backspaceRepeatDelay` 0,4 s, une toutes les `backspaceRepeatInterval` 0,04 s. ⏳
- Pendant la saisie, `TextEntry` bloque les touches de Goku et le menu.
- Nom affiché = `displayName` de la fiche du perso, toujours en capitales.

### Fenêtre
- Prefab `HUD` > `Chat` [`ChatPanel`], en bas à gauche (4 ; **7**), avant `PlayerMenu` ; `Canvas` + `GraphicRaycaster` créés au lancement, `EventSystem` créé au `Start`. ✅
- Cadre de 220 px × 10 lignes de 11 px (118 px de haut) : fond noir-bleu (6,10,20) en dégradé, transparent en haut → `backgroundAlpha` 0,6 en bas (créé par code) ; lignes calées en bas, coupées aux espaces au pixel (mot trop long coupé).
- Défilement : molette (chat ouvert) ou poignée verte (60,180,60) de 2 px dans une zone transparente `ScrollHit` de 8 px (`InventoryScrollThumb`, glisser vers le bas = messages plus récents).
- Chat fermé : chaque ligne reste visible `visibleDuration` 6 s puis s'efface en `fadeDuration` 1 s (`CanvasGroup` par ligne), sans fond.
- Barre de saisie `Input` (fond (4,8,16) 80 %, bord (90,110,140), 9-slice), à x 46, 174 px de large, toujours visible (vide et sans curseur chat fermé) ; clic gauche dessus = ouvre le chat (`MenuButton`).
- Saisie sur plusieurs lignes : texte coupé à la largeur de la barre (`WrapTyped`), la barre grandit vers le haut (16 px + 11 px par ligne) et le cadre des messages remonte ; curseur qui clignote (0,5 s) au bout de la dernière ligne ; retour à 16 px après l'envoi.

### Canaux
- `ChatLog.Channel` : `Map` (Carte), `General`, `Private`, `Group`.
- Bouton `Channel` (44×16, même fond) à gauche de la barre ; clic = liste `ChannelList` au-dessus (4 lignes de 13 px : Carte, Général, Privé, Groupe) ; libellés blancs (`channelColor`), canal choisi en vert (`selectedChannelColor` (90,220,90)) ; Groupe non cliquable (plus tard) ; choisir un canal ouvre la saisie.
- Tab pendant la saisie : Carte → Général → Privé (si un ami est choisi) → Carte.
- Canal gardé entre scènes (statique), remis à Carte au Play.

| Canal | Affichage dans le chat |
|---|---|
| Carte | « NOM : » bleu (110,186,246) + texte crème (240,236,220) + bulle sous le perso |
| Général | « [G] NOM : » orange vif (255,150,40) + texte orange clair (255,205,150) |
| Privé | « À AMI : » bleu (120,200,255) + texte bleu clair (200,230,255) ; dans la barre de saisie, « AMI : » en bleu au début |

- Privé : ouvert par le bouton MESSAGE de l'onglet SOCIAL (`ChatPanel.StartPrivate`, voir section Menu du joueur) ; sans ami choisi : message du jeu « Choisis un ami dans SOCIAL (bouton MESSAGE). ».

### Gains au-dessus de Goku (zénis, objets)
- `Scripts/UI/PickupPopup.cs`, objet `PickupPopups` plein écran, 1er enfant du prefab `HUD` ; remplace les messages du chat (choix util.). 🧪, à voir en jeu ⏳
- Appels : `PickupPopup.ShowZenis` (`ZeniCoin`, `BossReward`), `PickupPopup.ShowItem` (`LootItem`, avec la partie dessinée de l'image pour ajuster le cadre).
- Cadre noir au-dessus de la tête, image à gauche, texte en police du chat : « +47 » doré ou nom de l'objet dans la couleur de sa rareté (retour à la ligne à `maxTextWidth` 130 px : 2 lignes, 3 pour un seul nom sur 323).
- `backgroundColor` alpha 0,85 = environ 60 % à l'œil — le projet est en espace linéaire, 0,6 paraît bien plus clair.
- Bordure hors du fond : trait doré 1 px (`borderColor` (232,184,72)) + contour brun 1 px (`outlineColor` (72,40,8)), choix util. ; `spacing` 5 px entre deux fonds. Hauteur gardée (`gapAboveHead` 6 px) même si les chiffres de dégâts passent derrière — choix util. (30/12/2026).
- Visible `duration` 1,5 s puis effacé en `fadeDuration` 0,3 s ; zénis ramassés à la suite additionnés dans le même cadre ; `maxVisible` 3 cadres, le plus récent en bas ; gardés dans l'écran.

### Bulle sous le perso
- `Scripts/UI/SpeechBubble.cs` : une bulle par personnage, remplacée par le message suivant ; objet `SpeechBubbles` plein écran, 1er enfant du `HUD` (derrière le reste).
- Image `Sprites/UI/Chat/chat_bulle.png` : 9-slice 26×26 (coins 12 px, bords et centre de 2 px répétés, `Image.Type.Tiled`) tirée de `Assets/Sprites/dialogue_box.png` (box util. 164×68, gardée telle quelle) : cadre doré, rayures vertes sans les boules de cristal ; script `.claude/sauvegardes/2026-12-19_chat_canaux/bulle.py`.
- Texte : police du chat, crème (240,236,220), centré, `bubbleMaxTextWidth` 150 px, `bubbleMaxLines` 0 = sans limite (120 caractères → 5 lignes au plus), même coupure que la saisie (`PixelText.WrapCut`) ; la bulle grandit vers le bas.
- Haut de la bulle 2 px sous les pieds (bas de la case du perso), suit le perso au pixel du HUD ; visible `bubbleDuration` 4 s + `bubblePerLetter` 0,1 s par lettre, puis effacée en 0,3 s. ⏳

## Horloge et chrono de fusion

### Horloge
- `Scripts/World/GameClock.cs` (statique) : `Hours` 0-24 calculé sur `Time.time`, **144 min réelles = 24 h**, départ `StartHour` 8h ; gardée entre scènes et à la mort, repart au Play ; `SetHours` pour les tests / futurs événements. ✅
- Prefab `HUD` > `Clock` [`ClockPanel`] en haut à droite : (−1,−4), ancre / pivot haut-droite (rectangle bleu à 4 px du bord, l'ombre déborde).
- `Sprites/UI/Clock/clock_cadre.png` (69×25) : rectangle 66×22 repris de la planche util. `gui/36.png` (fond (0,114,188) 80 %, bord (90,164,212)) + ombre noire 50 % décalée de 3 px.
- Symbole 18×16 centré à gauche, heure « HH:MM » en font1 (236,246,255) centrée à droite, refaite à chaque minute :

| Symbole | Heures |
|---|---|
| `clock_lever` | 5h45-8h |
| `clock_soleil` | 8h-16h30 |
| `clock_coucher` | 16h30-20h30 |
| `clock_lune` | 20h30-5h45 |

- Filtre de couleurs du cycle jour / nuit : pas encore branché.

### Chrono de fusion
- `FusionTimer` (enfant `FusionTimer` du `HUD`) : même rectangle en rouge (`clock_cadre_chrono`, fond (110,24,24), bord (220,120,100)) + chronomètre blanc à aiguille rouge (`clock_chronometre`) + « m:ss » blanc en font1 ; `ClockPanel.Step` 26 px sous l'horloge ; caché sans fusion. ✅
- Fonctionnement de la fusion (durée, fin) : voir `docs/combat.md`.

### Place réservée
- Barres de vie des boss placées sous l'horloge et le chrono : `BossBar` lit `ClockPanel.ReservedHeight` + `FusionTimer.ReservedHeight`.
- Images de l'horloge et du chrono : Single, 32 PPU, Point, Full Rect, pivot haut-gauche ; fabriquées par `.claude/sauvegardes/2026-12-19_horloge/images.py`.

## Zénis
- Plus de compteur de zénis dans le HUD : affichés dans l'onglet Inventaire du menu (voir section Menu du joueur).

## Menu du joueur

Deux fenêtres indépendantes dans le prefab `HUD` : PERSONNAGE (à gauche) et une fenêtre à 4 onglets (INVENTAIRE, STATS, QUÊTES, SOCIAL). Référence de DA : retouche de l'util. `Desktop/03 Personnel/Projets/NewDbzet&/UImenu.png` (état INVENTAIRE). ✅

- **Tout le menu est en font1** (`PixelFont1`, police proportionnelle de l'util. : voir Polices dans `docs/ui.md`) (police du nom de l'objet : voir la carte de l'inventaire) ; `ui_digits` n'est plus utilisé dans le menu (HUD de jeu inchangé).

### Ouverture et fermeture
- `Scripts/UI/PlayerMenu.cs` : **M** ouvre / ferme (action `Menu`, liaison `<Keyboard>/semicolon` = M en AZERTY), **Échap** ferme (action `CloseMenu`).
- Onglets **à la souris seulement** ; le menu se rouvre sur le dernier onglet affiché.
- **Pas de pause** : Goku garde ses touches pendant que le menu est ouvert.
- Aucune scène n'a d'`EventSystem` : il est créé par code (`InputSystemUIInputModule`, actions par défaut) ; `PlayerMenu.EnsureEventSystem` est public (voir la barre de raccourcis dans `docs/ui.md`).
- Pendant une saisie de texte (`TextEntry.BlocksKeys`), `PlayerMenu` ignore M / Échap.
- `PlayerMenu.SetOpen(false)` ferme tout le menu (utilisé par les croix).
- `PlayerMenu.tabContents` : [0] `InventoryContent`, [1] `StatsContent`, [2] `QuestContent`, [3] `SocialContent` (enfants de `WindowOnglets`, un seul affiché à la fois).

### Hiérarchie et fenêtres
```
HUD > PlayerMenu  [Canvas (override sorting, ordre 10), GraphicRaycaster, PlayerMenu]
  > Panel  (plein écran, caché quand le menu est fermé)
    > WindowPersonnage  [Image, Shadow, MenuWindow]  > Close, Preview, barres, Equipment…
    > WindowOnglets     [Image, Shadow, MenuWindow]  > Tab0…3 [Image, MenuTab], Close, *Content
```
- `Shadow` : ombre noire à 35 %, décalée de (3,−3), à la forme de la fenêtre.
- **`MenuWindow`** : glissée par le cadre ou la bande de titre, jamais par le contenu (`contentArea`, px depuis le coin haut-gauche) ; au pixel près ; gardée dans l'écran ; passe devant l'autre fenêtre quand on la touche ; place gardée à la fermeture et entre scènes (vidée au Play, clé `windowId`).

| Fenêtre | Taille | `contentArea` | Place d'ouverture |
|---|---|---|---|
| `WindowPersonnage` | 210×245 | (11,26,188,209) | (−256,123) |
| `WindowOnglets` | 299×245 | (11,26,277,209) | (−44,123) |

- **`MenuTab`** (`Tab0…3`, x 11, 81, 151, 221 depuis la fenêtre, y 10) : image de survol transparente au repos ; surbrillance au survol des onglets au repos seulement ; clic gauche = onglet ; un glissé parti d'un onglet ne déplace pas la fenêtre. Pas de survol sur le titre PERSONNAGE (choix util.).
- **Croix** (`Close`, 11×11 en (largeur − 12, 0), sur chaque fenêtre) : `Scripts/UI/MenuCloseButton.cs` ; clic gauche = `PlayerMenu.SetOpen(false)` (les deux croix ferment tout le menu), éclaircie au survol, ne déplace pas la fenêtre ; images `menu_croix` / `menu_croix_survol` (X or, couleurs du cadre). ✅

### Fenêtre PERSONNAGE
- Image `Sprites/UI/Menu/menu_personnage.png` **210×245** : fond vert + grille centrée sur Goku (trait tous les 8 px, 7 tons de vert, posée seulement sur les pixels du fond (2,29,1)) ; 5 cases ornées 32×32 (**3 à gauche, 2 à droite**) ; séparateurs fins ; titre, « PSEUDO : GOKU » et « NIVEAU : » gravés en font1 (grille recopiée 8 px plus haut sous l'ancien texte effacé) ; libellés PV / KI / XP (x 14) et cadres des barres.
- Script `Scripts/UI/CharacterPanel.cs` sur `WindowPersonnage` ; enfants créés / réglés :

| Enfant | Rôle |
|---|---|
| `Preview` | Goku ×4, 128×128 en (40,28) |
| `HealthFill` / `KiFill` / `XpFill` | Image Filled, `menu_barre_pv/ki/xp.png` 112×3, remplissage au pixel entier |
| `HealthText` / `KiText` / `XpText` | ratios calés à droite sur x 195, font1 or (`CharacterPanel.font`, `textColor`), 9 caractères de place (« 1000/1000 ») |
| `LevelText` | niveau réel après « NIVEAU : », font1 crème (251,242,206) (`levelColor`), bord droit x 195, haut y 171 |
| `Equipment` | cases d'équipement (voir Équipement) |

- Valeurs : PV = `Health` ; Ki = `PlayerKi.Current / Max` (forme en cours) ; XP et niveau = `PlayerLevel` (barre animée par `XpBarAnimation`, voir la section XP et niveaux de `docs/ui.md`).
- Pseudo encore gravé dans l'image (à rendre dynamique plus tard).
- **Animation** `Sprites/Characters/Goku/Normal/menu_idle.png` (192×32 = `menu_idle_0…5`, fond (71,255,187) rendu transparent, 32 PPU, Point, sans compression, pivot centré) : 0 debout, 1 yeux fermés, 2-3 se baisse, 4-5 une pompe.
- Cycle en temps réel, réglages sur `CharacterPanel` : debout **1-2 s** + clignement 0,1 s × **3-5**, puis 2 → 3, **6-10 pompes** (4 → 5, 0,15 s / image), 3 → 2, et on recommence ; repart du début à chaque ouverture. Autres persos : champ `frames` de `CharacterPanel` (une `menu_idle` par perso, à faire). ⏳

### Onglet INVENTAIRE
- Image `menu_onglets_inventaire.png` (299×245, partie fixe) :

| Élément | Place / taille |
|---|---|
| Grille 5×5 | cases 36×36 (intérieur 32×32, contour noir aux coins arrondis, bordure orange (225,86,27) haut / gauche, (172,51,16) bas / droite), pas de 37 px depuis (13,28) |
| Piste de défilement | (198,28), 7×184 |
| Bandeau des zénis | (13,214), 184×19, pièce `zenis_2_0` + « ZENIS » |
| Carte de l'objet | (207,28), 78×205 ; cadre de l'icône (212,50) 68×68 ; séparateurs y 140 et 179 |

- Images : `menu_case_selection.png` (36×36, case or, intérieur transparent), `menu_scroll_poignee.png` (5×60, orange, 3 stries), `menu_marque_equipe.png` (5×7).
- Police 3×5 : `Sprites/UI/ui_police_3x5.png` (45 caractères A-Z 0-9 + - . , : ' % ! /, cases 4×6 blanches + ombre (56,40,28), teintées par la couleur du texte, `ui_police_3x5_<car.>`) + `Sprites/UI/PixelFont3x5.asset` (`PixelFont`, *Create > DBZ > Pixel Font* ; minuscules / accents ramenés aux majuscules simples). Police font1 : voir Polices dans `docs/ui.md`.
- `Scripts/UI/PixelText.cs` : texte en `PixelFont`, alignement gauche / centre / droite, retour à la ligne par mots ; `SetWrap`, `Configure` (texte créé par code).
- **`Scripts/Items/ItemData.cs`** (*Create > DBZ > Item*) : `displayName`, `rarity` (Commun / Rare / Légendaire, une couleur chacune), `kind`, `equippable`, `icon`, `force` / `ki` / `endurance` / `speed` (+ `Bonus(stat)`), `description`.
- **`Scripts/Items/Inventory.cs`** (statique) : liste gardée entre scènes et à la mort, vidée au Play ; `EnsureStarted`, `Add`, `Remove` (retire aussi de l'équipement et de la barre de raccourcis), `Changed`.
- **`InventoryPanel.cs`** (sur `InventoryContent`) + `InventorySlot.cs` :
  - icônes dans les cases ; clic gauche = sélection (cadre `menu_case_selection`), case vide = carte vidée ; 1er objet sélectionné à l'ouverture ;
  - défilement à la **molette** ou en **glissant la poignée** (`InventoryScrollThumb`), une rangée à la fois, seulement au-delà de 25 objets ;
  - zénis de `ZeniWallet` en font1 or (`zeniFont`), bord droit x 192, `ZeniText` y −220 ;
  - `startingItems` : objets donnés au départ.
- **Carte de l'objet** (12 `PixelText` du prefab `HUD`, en `PixelFont1` ; texte coupé selon sa largeur en pixels : `PixelText.WrapToWidth`, `PixelFont.IsProportional`) :

| Ligne | Contenu | y |
|---|---|---|
| Nom | 2 lignes visibles, largeur 72, défile s'il est plus long | 32 |
| Icône | ×2 dans le cadre (212,50) | — |
| `EquippedText` | « EQUIPE » or si porté | 108 |
| `TypeText` | type, gris | 121 |
| Rareté | à sa couleur | 130 |
| Stats | FORCE / KI / ENDURANCE / VITESSE +n (libellé or, valeur verte) | 143-170 |
| NIVEAU | niveau requis (libellé or, valeur blanche), objets équipables, ne bloque pas | 183 |
| Description | 4 lignes visibles, qui défile | 192 |

- **Nom qui défile** (29/12/2026) ✅ : `NameView` (x 210, y 32, 72×17, `RectMask2D`) contenant `NameText` (font1) + `Scripts/UI/NameScroll.cs` : arrêt `pause` 1,5 s, montée d'une ligne en `lineDuration` 0,55 s, retour au début ; nouvel objet ou menu rouvert = début ; 185 noms sur 323 concernés.
- **Mot trop large** : `PixelText.WrapToWidth` le coupe, de préférence après - / ou ' (6 noms d'objets ; sert aussi aux textes des quêtes).
- **Description qui défile** : objet `DescriptionView` (x 213, y 192, 63×36 = 4 lignes de 9 px, `RectMask2D`, image transparente qui reçoit la molette) contenant `DescriptionText` (font1, 63×8 à (0,0)) + `Scripts/UI/DescriptionScroll.cs` : molette = une ligne ; piste 3 px à x 278 + poignée orange glissable (`InventoryScrollThumb`), affichées seulement si le texte dépasse ; retour en haut à chaque nouvel objet ; utilise `PixelText.Text` / `LineCount` / `LineHeight`.
- **Fiche `ItemData`** (29/12/2026) 🧪 : 3 raretés (Commun 0, Rare 2, Légendaire 4 = valeurs enregistrées ; gris, bleu, orange), types Casque / Plastron / Bottes / Arme / Accessoire, niveau requis (affiché sur la carte, ne bloque pas), palier, effet + déclencheur + valeurs (pas encore joués), prix d'achat / revente, source.
- **Images des 323 objets** : `Sprites/Items/<Casques|Armures|Bottes|Accessoires|Armes>/<nom_de_l_objet>.png`, fonds de rareté dans `Sprites/Items/Fonds/` ; script `.claude/sauvegardes/2026-12-29_import_objets/copier_images.py`.
- **Fonds de rareté** (29/12/2026) ✅ : `Scripts/Items/RarityBackgrounds.cs`, fiche unique `Assets/Data/RarityBackgrounds.asset` (3 images), branchée sur `InventoryPanel` et `EquipmentPanel` (prefab `HUD`) ; fond 32×32 derrière l'icône dans les cases de l'inventaire et d'équipement, ×2 sur la carte ; case vide = pas de fond.
- **Cadre doré des cases d'équipement** (29/12/2026) ✅ : `menu_equipement_cadre.png` (cadre copié de `menu_personnage.png`, intérieur transparent) redessiné devant l'objet porté (`frameSprite`) ; fond coupé à l'intérieur du cadre (`backgroundArea` (3,2) 27×26) ; si le cadre de `menu_personnage.png` change, refaire cette image.
- Objet de départ : `Assets/Items/Accessoires/potalas.asset` (« Potalas » du classeur, +1 Force / +1 Ki / +2 Vitesse), réglé dans `startingItems` ; l'ancienne fiche d'essai `BouclesPotara` (+10 partout) est supprimée (29/12/2026).
- Le compteur de zénis du HUD n'existe plus : les zénis s'affichent ici.

### Équipement
- **`Scripts/Items/Equipment.cs`** (statique, **5 cases**, gardé entre scènes et à la mort, vidé au Play) : **une case par type**, `ItemData.Kind` = n° de case.

| Case | Type | Place dans PERSONNAGE |
|---|---|---|
| 0 | Casque | (15,36) |
| 1 | Plastron | (15,76) |
| 2 | Bottes | (15,116) |
| 3 | Arme | (163,56) |
| 4 | Accessoire | (163,96) |

- `Equip` = case de son type (l'objet qui l'occupait est retiré, il reste dans l'inventaire) ; `EquipAt` refuse une autre case que celle du type ; `Unequip`. Un objet = sa fiche (2 exemplaires de la même fiche comptent pour un) ; retiré de l'inventaire = déséquipé.
- **L'objet équipé reste dans l'inventaire** : marque « E » or (`menu_marque_equipe.png`, coin haut-droit, `equippedMarkOffset` (28,3)) + « EQUIPE » sur la carte.
- Gestes :

| Geste | Effet |
|---|---|
| double-clic dans l'inventaire | équiper (case du type) / déséquiper s'il est déjà porté |
| glisser de l'inventaire vers une case de PERSONNAGE | équiper ; mauvaise case = l'objet revient |
| double-clic sur une case d'équipement | déséquiper |
| lâcher l'objet d'une case d'équipement hors des cases | déséquiper |

- Code : `EquipmentPanel` (enfant `Equipment` de `WindowPersonnage`, cases 32×32 = zone de clic / de dépôt transparente + icône), `EquipmentSlot`, `InventorySlot` (clic, double-clic, glisser), `ItemDrag` (statique : icône qui suit la souris au pixel, devant les deux fenêtres, ancrée sur le pivot de son canvas ; `FromHotbarSlot` pour la barre de raccourcis).
- Case vide = **silhouette grise** 22×22 centrée (enfant `Empty`, `EquipmentPanel.emptySprites`) : `menu_equipement_casque` / `_plastron` / `_bottes` / `_arme` / `_accessoire` (script `.claude/sauvegardes/2026-12-18_menu_equipement/dessins.py`). Silhouettes à revoir plus tard (util.). ✅
- **Stats des objets** : `Equipment.StatBonus` ; `PlayerStats.GetTotal` = points effectifs du joueur + objets (300 au plus), utilisé par tous les effets ; le coût des points ne compte que les points dépensés ; équiper / retirer relance `PlayerStats.Changed`. ✅

### Onglet STATS
- Titre de l'onglet « STATS » (STATISTIQUES trop long en font1). Image `menu_onglets_statistiques.png` : 4 lignes (y 28 + 42 × n, 273×40 : bande de couleur, icône 12×12 dans un cadre 22×22, nom, fond de barre) + encadré « POINTS A REPARTIR » ; noms des stats (couleur de la stat), « POINTS A REPARTIR » et textes des boutons dessinés en font1 dans les images.
- Mise en page d'une ligne (y = haut de la ligne) : icône y + 5, barre y + 17, boutons − / + y + 8 ; valeur or (vert en attente) calée à droite sur x 201, « /n » gris en x 204, « +n » vert ; points à répartir en font1 dans le cadre doré.
- Lignes d'effets **sous l'icône**, sur toute la largeur (x 23, y + 29 ; libellés gris `detailColor` (150,150,140), chiffres or `valueColor` / vert si changé) : Force « DEGATS », Ki « KI / REGENERATION / DEGATS », Endurance « PV / REGENERATION », Vitesse « DEPLACEMENT / CRITIQUES / DELAIS ».
- Images : `menu_stat_barre_force/ki/endurance/vitesse/bonus` (100×4), `menu_stat_barre_objet` (segments or, `StatsPanel.itemBarSprite`), `menu_stat_moins/plus(_off)` 16×16, `menu_stat_annuler/valider(_off)` 56×16, `menu_stat_reinitialiser(_off)` 116×16 (+ versions `_survol`).
- **`Scripts/Player/PlayerStats.cs`** (statique, gardé entre scènes et à la mort, vidé au Play) : 4 stats (Force, Ki, Endurance, Vitesse) ; `StartingPoints` **5** ; `Apply`, `AddPoints` (+5 par niveau, voir XP et niveaux), `Effective`, `SpentFor`, `GetTotal`, `Changed`. Appliqués par `PlayerController.ApplyStats` (`Awake` + `PlayerStats.Changed`).
- **Tranches** (points dépensés ≠ points effectifs, `MaxSpentPerStat`) :

| Points effectifs | Coût d'un point effectif | Affiché |
|---|---|---|
| 0-100 | 1 | « /100 » |
| 101-200 | 2 | « /200 » |
| 201-300 | 3 | « /300 » |

- 300 effectifs au plus = 600 dépensés. Chiffre affiché = effectifs ; « /100 »… écrit par `StatsPanel` ; la barre repart de zéro à chaque tranche, même couleur ; tranche et « /n » calculés sur le total (joueur + objets).
- Barres : 25 segments de **3×4 px** remplis **rangée par rangée de bas en haut** (1 rangée = 1 point effectif) ; morceaux de segment créés en jeu (`Sprite.Create`, en cache) ; points des objets en segments or au bout de la barre.
- **Effets des points effectifs**, échelle du classeur v13 🧪 (réglés dans la fiche `Assets/Data/Resources/Equilibrage.asset`, script `BalanceSettings`, lue par `PlayerStats` ; à équilibrer) :

| Stat | Effets |
|---|---|
| Force | coups Ctrl seulement +10 % (`PlayerCombat.Hit(..., isBasicMelee)`, `MeleeHit(..., isBasicMelee)`) |
| Ki | Ki max +1 % (`PlayerKi.SetMaxMultiplier`, `BaseMax`), recharge +1 %, dégâts de tout le reste (A, E, R : Ki Blast, rayons, épée de Trunks, toupies, poing de Goten, saignement / brûlure…) +10 % |
| Endurance | PV max +20 % (`Health.SetMaxMultiplier`, `BaseMax` ; jauge pleine reste pleine) ; dégâts reçus réduits de pts ÷ (pts + 200) (`Health.DamageTakenMultiplier`) ; régénération = 0,5 % des PV max par seconde, après `PlayerController.healthRegenDelay` **5 s** sans combat, sans chiffre vert |
| Vitesse | marche / course +0,1 % par point (pas le vol) ; courbes c = pts ÷ (pts + 150) : critique 127 % × c, 70 % au plus (`criticalChance` du prefab à 0) ; pauses A / E / R −33 % × c ; pause entre deux coups −72,7 % × c, jamais sous 60 % de sa durée (animation inchangée) |

- **Multiplicateurs par perso** (`CharacterData.healthMultiplier`, `damageMultipliers` : une valeur tous les 10 niveaux, lue par `StatsSource`) 🧪 : PV Vegeta × 0,85, Piccolo × 1,2, Goten / Gotenks × 1,05, autres × 1 ; dégâts de la feuille `Classes` du classeur, appliqués dans `PlayerCombat.Hit` ; fusion = valeurs du perso d'origine.

- **`Scripts/UI/StatsPanel.cs`** (sur `StatsContent`) : crée barres (Image Filled), valeurs, lignes d'effets (effet réel, vert si changé), « +n » vert des points en attente, « +n » or des objets sous la valeur (le vert se met juste à sa gauche), boutons.
  - Rage de Gohan : DEGATS (Force, Ki) et toute la ligne VITESSE affichent le total en rouge (`rageColor` (230,36,24)) tant qu'elle dure ; bonus ajouté dans les barres Force / Ki / Vitesse, couleur de la barre (`RagePoints`, coupé à la fin de la tranche : barres pleines avec les réglages actuels) ; nombre de points inchangé. 🧪
  - Passif de Trunks : la ligne VITESSE passe en rouge et sa barre se remplit dès le premier PV perdu (barre pleine à partir de 100 points, soit ≈ 70 % des PV) ; texte `passif` dans `competences.yaml`. 🧪
  - « + » / « − » mettent des points **en attente** (vert) ; « − » seulement sur les points en attente ; **Annuler / Valider** au-dessus de **Réinitialiser** (gratuit : tout à 0 en attente) ; quitter l'onglet ou fermer le menu = annuler.
- **Saisie au clavier** : clic sur la valeur (zone invisible `ValueZone{s}`, x 184-219) = valeur actuelle en or + cadre doré autour du nombre et du « /n » (1 px de marge, calculé sur la largeur réelle du texte, s'élargit vers la gauche).
  - On tape la **valeur effective visée** (rangée des chiffres = touches physiques sans Maj en AZERTY, ou pavé ; 3 chiffres ; Retour arrière) ; 1er chiffre tapé = remplace la valeur ; curseur qui clignote seulement si tout est effacé.
  - **Entrée** = mise en attente comme « + » (`PlayerStats.SpentFor`, ramené entre les points validés et les points restants, sans demi-point perdu) ; Entrée sans rien taper = inchangé ; **Échap** ou clic ailleurs = annulé, sans fermer le menu.
  - `Scripts/UI/TextEntry.cs` (statique, `BlocksKeys` = saisie en cours + l'image où elle finit) : touches de Goku coupées (`PlayerController` désactive `controls.Player`). ⏳ (frappe réelle à essayer en jeu)
- **Points à la souris** : zone invisible sur chaque barre (`BarZone{s}`, 2 px de marge, `Scripts/UI/StatBarZone.cs`) ; **clic** = valeur à l'endroit visé, **glissé** = la valeur suit la souris (colonne = segment, rangée = point, dans la tranche affichée, points des objets déduits) ; mis en attente comme « + », puis Valider. 🧪

### Onglet QUÊTES
- Image `menu_onglets_quetes.png` : fond + séparateur fondu aux bords (y 43-44, x 13-286) + piste de défilement (x 280-286, y 48-232) dessinée comme celle de l'inventaire (bord (1,6,0), coins arrondis, intérieur (10,10,10) ; script `2026-12-23_coins_menu/piste_quetes.py`, à relancer après `quetes_fixe.py`) ⏳.
- Images (Single, 32 PPU, Point, Full Rect, pivot haut-gauche) : `menu_quete_onglet_actif` / `_repos` (136×12), `menu_quete_carte` / `_ouverte` (5×5, 9-slice bord 2, orange / or), `menu_quete_barre_fond` / `_barre`, `menu_quete_case` / `_cochee` (7×7), `menu_quete_fleche` (5×3 blanche, teintée), `menu_piece` (6×9).
- **`Scripts/Quests/QuestData.cs`** (*Create > DBZ > Quest*) : `title`, `isMain`, `npc`, `place`, `description`, `goals` {libellé, nombre}, `zeniReward`, `xpReward`.
- **`Scripts/Quests/QuestLog.cs`** (statique, gardé entre scènes et à la mort, vidé au Play) : terminée = tous les objectifs atteints ; `Add`, `SetProgress`, `AddProgress`, `Changed`. Rien n'avance encore tout seul (pas de PNJ).
- **`Scripts/UI/QuestPanel.cs`** (sur `QuestContent`) :
  - 2 sous-onglets pleine largeur EN COURS / TERMINEES avec leur nombre ;
  - une carte par quête : icône « ! » or (principale) / « ? » bleu (secondaire) / case cochée (terminée), titre, barre + compte du 1er objectif ou « TERMINEE » ;
  - clic sur le haut de la carte (flèche comprise) = dépliée : PNJ, LIEU, PRINCIPALE / SECONDAIRE, description, OBJECTIFS cochés, RECOMPENSES (zénis / XP) ; **une seule dépliée à la fois**, cartes du dessous décalées ;
  - liste qui défile (molette 9 px, poignée) au-delà de 185 px ; poignée = `menu_scroll_poignee` de l'inventaire (`QuestPanel.thumbSprite`, 5×60), toujours visible, en haut quand la liste ne défile pas (choix util. 23/12/2026) 🧪 ;
  - `startingQuests` : 7 quêtes de test dans `Assets/Quests/` (4 en cours, 3 terminées).
- Bouton SUIVRE : plus tard (choix util.). ✅

### Onglet SOCIAL
- Image `menu_onglets_social.png` (écarts alignés sur QUÊTES) :

| Élément | Place |
|---|---|
| Barre de recherche `Search` | (13,28), 150×13 |
| « EN LIGNE n/total » | calé à droite sur x 278, y 32 |
| Séparateur fondu | y 44-45 |
| Liste + piste de défilement | dès y 49, 161 px (jusqu'à 209), piste x 280-286 dessinée comme celle de l'inventaire (`piste_quetes.py … 280 286 49 209`, 23/12/2026) ⏳ |
| « + AJOUTER » | y 214 |

- Images : `menu_social_ligne_selection` (5×5, 9-slice bord 2, or), `menu_social_portrait` (22×22), `menu_social_retirer` (51×12), `menu_social_ajouter` (274×19), `menu_social_message` / `_oui` / `_non` (+ `_survol` ×1,25) ; têtes `Menu/Social/portrait_<perso>.png` + `_hors_ligne` (20×20, découpées dans `m0` de face, grisées hors ligne) ; ligne normale = `menu_quete_carte`.
- **`Scripts/Social/FriendList.cs`** (statique, gardée entre scènes, vidée au Play) : `Friend` {nom, portrait, portrait hors ligne, niveau, état EN LIGNE / INACTIF (or) / HORS LIGNE} ; `Sorted` = hors ligne en bas ; `Remove` ; `Changed`.
- **`Scripts/UI/SocialPanel.cs`** (sur `SocialContent`) :
  - lignes de 26 px : portrait, nom, carré + état coloré, « NVn » or ; hors ligne grisé ;
  - clic = sélection (cadre or + barre or) ; 1er ami sélectionné à l'ouverture et en revenant sur l'onglet ; défilement au-delà de 6 amis ; poignée = `menu_scroll_poignee` (`SocialPanel.thumbSprite`), toujours visible, en haut sans défilement (23/12/2026) 🧪 ;
  - **recherche** : clic = saisie (`TextEntry`, texte lu par `Keyboard.onTextInput`, 16 caractères, Retour arrière ; Entrée = fin ; Échap = vide et fin) ; liste filtrée en direct sur le nom ; « RECHERCHER... » gris quand vide ; cadre `rowSprite` 9-slice ;
  - **RETIRER** (sur la ligne sélectionnée) ouvre `RemoveDialog` : voile noir 35 % sur tout l'onglet (bloque les clics), cadre `menu_quete_carte_ouverte` 150×50, « RETIRER NOM / DE TES AMIS ? », OUI vert / NON rouge ; Entrée = oui, Échap = non ;
  - **MESSAGE** (bleu, 51×12, à gauche de RETIRER) : ouvre le chat sur le canal Privé vers cet ami (`ChatPanel.StartPrivate`, voir Chat dans `docs/ui.md`) ;
  - « + AJOUTER » : sans effet pour l'instant ;
  - `startingFriends` : 6 amis de test KAKAROT (Goku), PRINCE (Vegeta, inactif), NAMEK (Piccolo), CHIBI (Goten), SAIYAMAN (Gohan ado, hors ligne), MIRAI (Trunks, hors ligne).
- Base ✅ ; recherche, confirmation, MESSAGE et écarts revus ⏳.

### Boutons
- **`Scripts/UI/MenuButton.cs`** : clic gauche, image grisée si inactif ; `Setup(actif, inactif, survol)` + `IPointerEnter/Exit` = image éclaircie tant que la souris est dessus (jamais sur un bouton grisé) ; bouton sans images fournies (lignes d'amis, haut des cartes de quête…) : image laissée telle quelle.
- Images `*_survol` (×1,25, contour noir gardé) : RETIRER, + AJOUTER (`SocialPanel.removeHoverSprite` / `addHoverSprite`), MESSAGE / OUI / NON, boutons de STATS (+, −, ANNULER, VALIDER, RÉINITIALISER : `StatsPanel.*HoverSprite`).
- « + » / « − » de STATS dessinés en 6 px avec traits de 2 px (centrés dans le bouton pair), versions normales et grisées. ⏳

### Images du menu et scripts de régénération
- Dossier `Sprites/UI/Menu/` ; import : Single, 32 PPU, Point, sans compression, Full Rect.
- `menu_onglets_inventaire` / `_statistiques` / `_quetes` / `_social` (299×245) : onglet actif dessiné dedans ; `menu_onglet_survol_0…3` = onglet au repos éclairci (×1,45, texte (236,204,120), fond transparent). Titres des onglets en font1 : INVENTAIRE, **STATS** (STATISTIQUES trop long), QUÊTES, SOCIAL.
- Scripts (dans `.claude/sauvegardes/`, avec les images d'avant) :

| Dossier | Scripts | Produit |
|---|---|---|
| `2026-12-17_menu_joueur/` | `etats_util.py`, `fenetres.py` | 4 états depuis `UImenu.png`, puis découpe des fenêtres (x 4-153 / 156-454, y 5-249) + survols |
| `2026-12-17_fenetre_personnage/` | `maquette.py`, `final.py` | PERSONNAGE 210×245 (ancienne 150×245 gardée) |
| `2026-12-17_inventaire/` | `police.py`, `inv_claude5.py`, `inv_fixe.py` | INVENTAIRE, police 3×5 |
| `2026-12-19_zenis/` | `zenis.py` | « ZENIS » et nombre centrés en hauteur dans le bandeau |
| `2026-12-17_statistiques/` | `stats_claude.py`, `stats_fixe.py`, `stats_tranches.py`, `stats_polices.py` | STATS (barres 100×4 ; anciennes `*_avant_tranches.png` ; textes en font1) |
| `2026-12-17_polices_menu/` | `menu_polices.py` | textes des images en font1 : titres + survols, PERSONNAGE, « ZENIS » (lit les images d'avant dans `avant/`) |
| `2026-12-18_menu_equipement/` | `dessins.py`, `carte_et_barre.py` | silhouettes, séparateurs de la carte |
| `2026-12-18_quetes/` | `maquette_claude*.py`, `quetes_fixe.py` | QUÊTES |
| `2026-12-18_social/` | `maquette_claude.py`, `social_fixe.py`, `onglets_propres.py` | SOCIAL, onglets actifs nettoyés |
| `2026-12-18_boutons/` | `boutons.py` | survols, + / − recentrés (originaux dans `avant/`) |
| `2026-12-20_social/` | `boutons.py` | MESSAGE, OUI, NON |
| `2026-12-21_social_decalage/` | — | `menu_onglets_social.png` d'avant les écarts du 2026-12-21 |
| `2026-12-23_coins_menu/` | `coins.py`, `piste_quetes.py`, `survol_social.py` (texte du survol SOCIAL recalé d'1 px à gauche) | coins du cadre : PERSONNAGE haut-gauche + bas-droite, 4 onglets bas-droite (images d'avant dans `avant/`) |

- Coins du cadre (23/12/2026, d'après les retouches de l'util. sur `menu_selection`) : lignes prolongées jusqu'aux ornements, plaque PERSONNAGE par-dessus le vert, angle intérieur bas-droite au vert du fond (restes du contour de l'ornement retirés) ⏳.
- ⚠️ Un script qui regénère une image `menu_onglets_*` ou `menu_personnage` depuis une ancienne copie défait aussi les coins : relancer `coins.py` après ;
- ⚠️ Un script qui regénère une image `menu_onglets_*` depuis une ancienne copie (`quetes_fixe.py`, `stats_*.py`, `menu_polices.py`…) défait les retouches suivantes : relancer `onglets_propres.py` après, et refaire le centrage des zénis (`zenis.py`) pour INVENTAIRE.

## Menu de sélection des persos (F2)

- Images validées le 23/12/2026 dans `Sprites/UI/Menu/` (Single, 32 PPU, Point, Full Rect) : `menu_selection` (400×285 : cadre (bandes vertes rayées une ligne sur 2 sur toute la hauteur ; corrigé le 23/12/2026 ; coin haut-gauche retouché d'après l'image de l'util. : lignes jusqu'à l'ornement, plaque par-dessus le vert ; coin bas-droite : ligne marron du bas prolongée jusqu'à la ligne verticale (5 pixels), d'après l'image de l'util.), plaque « PERSONNAGES », zone verte quadrillée (96,30) 290×146, bande du bas (14,202) 372×72, 4 cases de compétences à x 20 + 27·n, y 218), `menu_selection_tete` / `_tete_choisie` (24×24), `menu_selection_forme` (36×36), `menu_selection_competence_choisie` (20×20), `menu_selection_jouer` / `_survol` (56×16, bouton VALIDER réécrit, survol ×1,25).
- Têtes `Sprites/UI/Menu/Selection/tete_<perso>.png` : 19 lignes du haut de `m0_bas_0` (forme normale), 22 px de large au plus (Goku, Piccolo recentrés).
- Scripts de fabrication et maquettes : `.claude/sauvegardes/2026-12-23_menu_selection/` (`maquette.py`, `images.py`, `demo.py`).
- Fenêtre (étape 3, 🧪 le 23/12/2026) : `HUD > CharacterSelect` [Canvas ordre 11, `GraphicRaycaster`, `Scripts/UI/CharacterSelect.cs`] > `Panel` > `Window` [Image `menu_selection`, ombre 35 % (3,−3), `MenuWindow` `selection`, contenu (11,26,378,249), place (−200,142)] > `Close` (croix, `MenuCloseButton.characterSelect`) ; `SkillTooltip` copié dans `CharacterSelect` (au-dessus de la fenêtre).
- `CharacterSelect.entries` : 13 persos (fiche + case `hasDemo`, cochée pour les 6) ; éléments créés par code aux places réglables du composant (têtes 3 colonnes depuis (15,30) pas 26, JOUER (25,166), nom y 181 / ligne y 191 centrés sur x 241, compétences (20,218) pas 27, formes (150,216) pas 59).
- F2 (`Keyboard.f2Key`, hors contrôles du jeu) ouvre / ferme, rien en fusion ; Échap ferme ; `CharacterSelect.IsOpen` coupe les touches de Goku (`PlayerController`) ; le jeu continue.
- Clic sur une tête = aperçu (tête choisie en jaune, compétences et formes du perso) ; JOUER grisé si `!CanChangeCharacter` ou perso déjà joué ; clic = `RequestCharacter` + fermeture.
- Ligne sous le nom : compétence choisie « NOM : petite description » (champ `resume` de `competences.yaml`, bloc `Defaut` sinon ; sans touche, choix util.) ou forme.
- Zone verte = **démos enregistrées** (choix util. 23/12/2026, remplace la démo en direct) : `CharacterSelect.entries[]` a `walkFrames` (marche de face, les 13 persos), `kiBlastFrames`, `beamFrames`, `chargedFrames` (les 6 persos `hasDemo`) ; image `DemoView` en (98,32), ×2 (`demoScale`), `demoFramesPerSecond` 20, en boucle ; clic sur A / E / R = sa démo depuis le début, passif / autre perso = la marche 🧪.
- Planches `Sprites/UI/Menu/Demos/demo_<Perso>_<marche|A|E|R>.png` (Multiple, cases 143×71 sur 8 colonnes, `demo_<…>_000`…, 32 PPU, Point, Full Rect ; 31 planches, ≈ 0,6 Mo).
- Rayons (E de Goku, Vegeta, Gohan, Goten ; R de Piccolo) : 1 s du rayon qui frappe le mannequin en continu (demande util.) ; Ki Blast / corps à corps : du lancer à 0,6 s après la fin ; R en cloche : 4,5 s (Genkidama, Big Bang, Masenko sortent un peu du cadre en haut).
- Réenregistrer (technique changée) : `CharacterDemo` (désactivé sur `HUD > CharacterSelect`, gardé comme outil : studio loin de la carte, copie du joueur en mode démo, mannequin) + scripts `.claude/sauvegardes/2026-12-23_menu_selection/enregistrer_demos.cs` (par `Unity_RunCommand`, en Play) et `planches_demos.py` ; images brutes dans `rec/`, `rec2/`.
- Mode démo de `PlayerController` (`SpawningDemo`, `IsDemo`, `ShowDemoCharacter`, `DemoWalk`, `DemoSkill`, `Held`) : Ki et PV gardés pleins, relâchement de la démo d'avant annulé ; mannequin gardé aux PV pleins (à 1 PV un rayon le traversait).
- Info-bulle aux vraies valeurs : perso joué seulement (plus de copie en jeu).
- Formes : ligne « SSJ3 : TRANSFORMATION 2 » / « NORMAL : FORME DE BASE » (sans touche, choix util.).
- Mode démo (`PlayerController.SpawningDemo` lu à l'`Awake`) : ni clavier, ni `PlayerState`, ni porte d'arrivée, ni compteur de combat ; `ShowDemoCharacter` (forme normale, PV pleins), `DemoWalk` (marche sur place) ; au repos : marche de face (`m1`).
- Fiches : `selectionHead`, `formLabels` (Piccolo « SANS POIDS », Gohan ado « SAYAMAN », Gogeta [SSJ, vide, SSJ4, BLUE]…), `formPreviewSprites` (1re image d'`idle_down` de chaque Override) ; formes = NORMAL (`startSprite`) + paliers remplis.
- Test MCP : ouverture, clic Vegeta + E, JOUER → Vegeta joué et enregistré, fenêtre fermée, console sans erreur 🧪 ; clics et survol réels ⏳.
- Choix util. : bouton JOUER, 13 persos, démo pour Goku, Vegeta, Piccolo, Gohan, Trunks, Goten seulement, formes pour information, compétences passif / A / E / R, pas de niveau affiché, F2 désactivé en fusion, vraie démo (copie du joueur en mode démo, caméra dédiée).

## Pistes

- Extension du HUD : nom de la valeur au survol.
- Menu : ramasser / vendre des objets, `menu_idle` des autres persos (champ `frames` de `CharacterPanel`), points de stats gagnés par niveau (`PlayerStats.AddPoints`).
