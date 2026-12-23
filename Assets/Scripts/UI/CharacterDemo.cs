using DBZ.Combat;
using DBZ.Player;
using UnityEngine;
using UnityEngine.UI;

namespace DBZ.UI
{
    // Zone verte du menu de sélection des persos : un « studio » loin de la carte (aucune tuile, rien ne bloque),
    // une copie du joueur en mode démo (PlayerController.IsDemo) et une caméra qui la filme dans une petite image,
    // affichée ×2 au pixel sur la grille (fond transparent). Le studio n'existe que dans la scène en cours (créé au
    // 1er affichage, caché quand le menu est fermé, détruit avec le HUD).
    public class CharacterDemo : MonoBehaviour
    {
        [Tooltip("Prefab du joueur (copié en mode démo)")]
        [SerializeField] private GameObject playerPrefab;
        [Tooltip("Fenêtre du menu : parent de l'image de la démo")]
        [SerializeField] private RectTransform window;
        [Tooltip("Case du perso dans le studio, loin de toute carte")]
        [SerializeField] private Vector2Int studioCell = new Vector2Int(-1000, -1000);
        [Tooltip("Taille de l'image filmée (pixels du jeu)")]
        [SerializeField] private Vector2Int renderSize = new Vector2Int(143, 71);
        [Tooltip("Agrandissement de l'image dans la fenêtre")]
        [Min(1)] [SerializeField] private int scale = 2;
        [Tooltip("Coin haut-gauche de l'image dans la fenêtre (pixels du dessin)")]
        [SerializeField] private Vector2Int viewPosition = new Vector2Int(98, 32);
        [Tooltip("Place de la case du perso dans l'image : bord gauche et bas, en pixels du jeu")]
        [SerializeField] private int actorLeftPixels = 55;
        [SerializeField] private int actorBottomPixels = 12;

        [Header("Démo d'une compétence")]
        [Tooltip("Mannequin visé (prefab TrainingDummy : ses zénis et sa disparition sont coupés)")]
        [SerializeField] private GameObject dummyPrefab;
        [Tooltip("Cases entre le perso et le mannequin (le perso se colle au mannequin pour un coup au corps à corps)")]
        [Min(1)] [SerializeField] private int dummyDistance = 3;
        [Tooltip("Bord gauche de la case du perso dans l'image pendant une démo (pixels du jeu)")]
        [SerializeField] private int demoActorLeftPixels = 6;
        [Tooltip("Bas de la case du perso dans l'image pendant une démo (plus bas qu'au repos : boules chargées au-dessus de la tête)")]
        [SerializeField] private int demoActorBottomPixels = 8;
        [Tooltip("Temps de touche tenue pour un rayon ou une technique chargée (s)")]
        [Min(0.1f)] [SerializeField] private float holdSeconds = 1.5f;
        [Tooltip("Pause entre deux démos de la compétence choisie, jouée en boucle (s) ; laisse le temps aux boules lancées d'exploser")]
        [Min(0f)] [SerializeField] private float loopPause = 1.2f;

        private GameObject studio;
        private PlayerController actor;
        private Camera demoCamera;
        private RenderTexture texture;
        private RawImage view;
        private GameObject dummy;
        private Health dummyHealth;
        private CharacterData pendingCharacter;   // perso à montrer dès que la démo en cours est finie
        private bool isLooping;                    // compétence choisie rejouée en boucle
        private SkillSlot loopSlot;
        private float nextLoopTime;

        // Copie du joueur (info-bulle aux vraies valeurs de ce perso, démos de l'étape suivante)
        public PlayerController Actor => actor;

        // Perso qui marche de face, au milieu de l'image (attend la fin d'une démo en cours : rayon, boule…)
        public void Show(CharacterData character)
        {
            if (!Ensure()) return;
            demoCamera.enabled = true;
            view.enabled = true;
            if (actor.IsDemoBusy)
            {
                pendingCharacter = character;
                return;
            }
            pendingCharacter = null;
            isLooping = false;
            actor.ShowDemoCharacter(character);
            actor.DemoPlace(CellCenter(Vector2Int.zero));
            actor.DemoWalk(Vector2.down, true);
            if (dummy != null) dummy.SetActive(false);
            Frame(actorLeftPixels, actorBottomPixels);
        }

        // Menu fermé : on ne filme plus ; la copie finit sa démo en cours (une coroutine coupée laisserait un rayon figé)
        public void Hide()
        {
            if (demoCamera != null) demoCamera.enabled = false;
            if (view != null) view.enabled = false;
        }

        // Compétence choisie : lancée vers le mannequin puis rejouée en boucle (après la démo en cours s'il y en a une)
        public void LoopSkill(SkillSlot slot)
        {
            isLooping = true;
            loopSlot = slot;
            nextLoopTime = 0f;
        }

        public void StopLoop() => isLooping = false;

        // Compétence lancée vers le mannequin (même code qu'en jeu) ; rien si une démo est déjà en cours
        private void PlaySkill(SkillSlot slot)
        {
            if (!Ensure() || actor.IsDemoBusy) return;
            EnsureDummy();
            dummy.SetActive(true);
            dummyHealth.SetCurrent(dummyHealth.Max);
            int actorCell = actor.DemoSkillIsMelee(slot) ? dummyDistance - 1 : 0;
            actor.DemoPlace(CellCenter(new Vector2Int(actorCell, 0)));
            Frame(demoActorLeftPixels, demoActorBottomPixels);
            actor.DemoSkill(slot, holdSeconds);
        }

        private void Update()
        {
            if (actor == null) return;
            // Mannequin toujours aux PV pleins : à 1 PV (plancher), un rayon le traverserait
            if (dummyHealth != null && dummyHealth.Current < dummyHealth.Max) dummyHealth.SetCurrent(dummyHealth.Max);
            if (pendingCharacter != null)
            {
                if (!actor.IsDemoBusy) Show(pendingCharacter);
                return;
            }
            if (!isLooping || demoCamera == null || !demoCamera.enabled) return;
            if (actor.IsDemoBusy)
            {
                nextLoopTime = Time.time + loopPause;   // la pause part de la fin de la démo
                return;
            }
            if (Time.time >= nextLoopTime) PlaySkill(loopSlot);
        }

        private Vector3 CellCenter(Vector2Int offset) => new Vector3(studioCell.x + offset.x + 0.5f, studioCell.y + offset.y + 0.5f, 0f);

        // Caméra : bord gauche / bas de la case de départ à leftPixels / bottomPixels des bords de l'image
        private void Frame(int leftPixels, int bottomPixels)
        {
            const float ppu = 32f;
            float left = studioCell.x - leftPixels / ppu;
            float bottom = studioCell.y - bottomPixels / ppu;
            demoCamera.transform.position = new Vector3(left + renderSize.x / (2f * ppu), bottom + renderSize.y / (2f * ppu), -10f);
        }

        private void EnsureDummy()
        {
            if (dummy != null || dummyPrefab == null) return;
            dummy = Instantiate(dummyPrefab, CellCenter(new Vector2Int(dummyDistance, 0)), Quaternion.identity, studio.transform);
            dummy.name = "DemoDummy";
            // Pas de zénis, pas de disparition : il ne tombe jamais (PV plancher 1) et ses coups ne comptent pas (DemoTarget)
            foreach (var c in dummy.GetComponents<Items.ZeniDrop>()) c.enabled = false;
            foreach (var c in dummy.GetComponents<DisappearOnDeath>()) c.enabled = false;
            dummy.AddComponent<DemoTarget>();
            dummyHealth = dummy.GetComponent<Health>();
            dummyHealth.MinHealth = 1f;
        }

        private bool Ensure()
        {
            if (studio != null) return actor != null;
            if (playerPrefab == null || window == null) return false;

            // Copie créée sous un objet inactif : ses réglages sont faits avant son Awake
            studio = new GameObject("DemoStudio");
            studio.SetActive(false);
            var cellCenter = new Vector3(studioCell.x + 0.5f, studioCell.y + 0.5f, 0f);
            var copy = Instantiate(playerPrefab, cellCenter, Quaternion.identity, studio.transform);
            copy.name = "DemoActor";
            copy.tag = "Untagged";   // jamais pris pour le joueur (HUD, caméra, ennemis, zénis le cherchent par l'étiquette)
            // Effets liés au vrai joueur ou au terrain : inutiles ici (montée de niveau, traces, sillage sur l'eau)
            foreach (var c in copy.GetComponents<Footprints>()) c.enabled = false;
            foreach (var c in copy.GetComponents<FlightWaterWake>()) c.enabled = false;
            foreach (var c in copy.GetComponents<LevelUpEffect>()) c.enabled = false;
            actor = copy.GetComponent<PlayerController>();

            float ppu = 32f;
            var camGo = new GameObject("DemoCamera");
            camGo.transform.SetParent(studio.transform, false);
            demoCamera = camGo.AddComponent<Camera>();
            Frame(actorLeftPixels, actorBottomPixels);
            demoCamera.orthographic = true;
            demoCamera.orthographicSize = renderSize.y / (2f * ppu);
            demoCamera.clearFlags = CameraClearFlags.SolidColor;
            demoCamera.backgroundColor = new Color(0f, 0f, 0f, 0f);   // transparent : la grille du menu reste visible
            texture = new RenderTexture(renderSize.x, renderSize.y, 16, RenderTextureFormat.ARGB32) { filterMode = FilterMode.Point, name = "DemoTexture" };
            demoCamera.targetTexture = texture;

            var r = new GameObject("DemoView", typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(window, false);
            r.SetAsFirstSibling();   // sous les textes et les cases
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f);
            r.anchoredPosition = new Vector2(viewPosition.x, -viewPosition.y);
            r.sizeDelta = new Vector2(renderSize.x * scale, renderSize.y * scale);
            view = r.gameObject.AddComponent<RawImage>();
            view.texture = texture;
            view.raycastTarget = false;

            // Awake de la copie : en mode démo (ni clavier, ni PlayerState, ni porte d'arrivée)
            PlayerController.SpawningDemo = true;
            studio.SetActive(true);
            PlayerController.SpawningDemo = false;
            var health = copy.GetComponent<Health>();
            if (health != null) health.IsInvulnerable = true;
            return actor != null;
        }

        private void OnDestroy()
        {
            if (studio != null) Destroy(studio);
            if (texture != null)
            {
                texture.Release();
                Destroy(texture);
            }
        }
    }
}
