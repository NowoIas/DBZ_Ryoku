# Animation du joueur

`Animation/Player.controller` (logique commune) + un Override Controller par perso et par forme (`Animation/<Perso>/<Forme>/`).

- Pièges techniques de l'Animator (changement de controller, états sans sortie, clips créés par code) : voir `.claude/rules/unity-animator.md`.
- Cailloux et éclairs de transformation, petits éclairs des formes : voir `docs/effets-visuels.md`.
- Clips propres à chaque perso : voir `docs/personnages.md`.

## `Player.controller`

- Paramètres : `moveX`, `moveY`, `isMoving`, `isRunning` ; triggers `attack`, `criticalAttack`, `rangedAttack`, `transform`, `detransform`, `kamehameha` ; multiplicateurs `transformSpeed`, `detransformSpeed`, `spinSpeed`.
- `Idle` / `Walk` / `Run` : Blend Trees 2D (`moveX`, `moveY`).
- État bloquant = **tag `Attack`** (lu par les coroutines d'attaque du `PlayerController`, voir `docs/gameplay.md`).
- États **sans sortie**, figés sur leur dernière image : `transform`, `detransform`, `KamehamehaFire`. Le controller de la forme suivante est posé à `normalizedTime >= 1`.
- Attaques : sortie vers `Idle`.
- Changement de controller (`SwitchController`) : l'état en cours est relancé sur `Idle` (`animator.Play(IdleState, 0, 0f)`).
- États lancés par `animator.Play`, sans transition : `Spin`, `Sword`, `SpecialShot`, `Death`, `Fly`, `Genkidama`, `Fusion` (clip `fusion`, de face, tag `Attack`, vitesse `transformSpeed`).
- Vitesse des états : `Kamehameha` Speed 2, `RangedAttack` Speed 1,5 (multiplicateurs, pas des secondes).

### Overrides de Goku

| Override | Contenu |
|---|---|
| `PlayerSSJ` | tout → `ssj_*` (dont `transform` → `ssj_transform`), sauf `detransform` (clip de base) |
| `PlayerSSJ3` | tout → `ssj3_*` (dont `detransform`) ; `transform` → `ssj3_transform` |
| `PlayerSSJ4` | tout → `ssj4_*` (dont `ssj4_detransform`) |

## Rythme des clips

| Clip / état | Rythme |
|---|---|
| `attack_*`, `critical_*` | 12 img/s (0,33 s) |
| `ranged_*` | 4 img/s (0,5 s) |
| `kamehameha_*` | 3 img, 6 img/s (0,5 s) |
| `kamehameha_fire_*` | 2 img en boucle, 8 img/s |
| `death` | `d0`, 6 img/s, sans boucle |
| `fly_*` | `v0`, 4 img, 8 img/s, en boucle |
| `transform` | 8 img (planche `tr1`) ; vitesse = `transformFramesPerSecond` du prefab **7** img/s ; `transformSpeed` = valeur ÷ 4 = 1,75 ; ≈ 1,14 s |
| `detransform` | clips à 6 img/s × `detransformSpeed` du prefab **1,5** = 9 img/s ; 4 img ≈ 0,44 s |

## Vitesses de transformation et de retour

- `transformFramesPerSecond` (7) et `detransformSpeed` (1,5) : réglés dans le prefab `Player`, communs à toutes les scènes, relus à chaque transformation.
- Transformation et retour joués de face, puis le perso est tourné vers le bas.
- Exceptions par fiche (`transformAtDetransformSpeed`, `transformAtDetransformSpeedPerStage`) : voir `docs/personnages.md`.
