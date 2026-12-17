using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace DBZ.UI
{
    // Menu du joueur : fenêtre Personnage + fenêtre à onglets (Inventaire / Statistiques / Quêtes / Social),
    // chacune déplaçable (MenuWindow). M ouvre / ferme, Échap ferme ; onglets à la souris seulement (choix util.).
    // Le jeu continue derrière (pas de pause) : Goku garde ses touches.
    // Chaque onglet = une image entière de la fenêtre à onglets (onglet actif dessiné dedans), au pixel près.
    public class PlayerMenu : MonoBehaviour
    {
        [Tooltip("Objet affiché quand le menu est ouvert (les deux fenêtres)")]
        [SerializeField] private GameObject panel;
        [Tooltip("Image de la fenêtre à onglets, changée selon l'onglet")]
        [SerializeField] private Image menuImage;
        [Tooltip("Une image par onglet, dans l'ordre : Inventaire, Statistiques, Quêtes, Social")]
        [SerializeField] private Sprite[] tabSprites = new Sprite[4];
        [Tooltip("Onglets cliquables (survol + clic), même ordre")]
        [SerializeField] private MenuTab[] tabs = new MenuTab[4];
        [Tooltip("Contenu affiché seulement sur son onglet, même ordre (vide = rien)")]
        [SerializeField] private GameObject[] tabContents = new GameObject[4];

        private InputSystem_Actions controls;
        private int currentTab;

        public bool IsOpen => panel != null && panel.activeSelf;
        public int CurrentTab => currentTab;

        private void Awake()
        {
            controls = new InputSystem_Actions();
            for (int i = 0; i < tabs.Length; i++)
            {
                int tab = i; // copie pour la fermeture
                if (tabs[i] != null) tabs[i].Clicked += () => ShowTab(tab);
            }
            ShowTab(0);
            if (panel != null) panel.SetActive(false);
        }

        private void OnEnable()
        {
            controls.Player.Menu.Enable();
            controls.Player.CloseMenu.Enable();
        }

        private void OnDisable()
        {
            controls.Player.Menu.Disable();
            controls.Player.CloseMenu.Disable();
        }

        private void OnDestroy()
        {
            controls?.Dispose();
        }

        private void Update()
        {
            // Valeur tapée au clavier (onglet Statistiques) : M et Échap servent à la saisie
            if (TextEntry.BlocksKeys) return;
            if (controls.Player.Menu.WasPressedThisFrame()) SetOpen(!IsOpen);
            else if (IsOpen && controls.Player.CloseMenu.WasPressedThisFrame()) SetOpen(false);
        }

        public void SetOpen(bool open)
        {
            if (panel == null) return;
            if (open) EnsureEventSystem();   // nécessaire aux clics et au survol
            panel.SetActive(open);           // rouvert sur le dernier onglet, fenêtres à leur place
        }

        public void ShowTab(int tab)
        {
            if (tab < 0 || tab >= tabSprites.Length) return;
            currentTab = tab;
            if (menuImage != null && tabSprites[tab] != null) menuImage.sprite = tabSprites[tab];
            for (int i = 0; i < tabs.Length; i++)
                if (tabs[i] != null) tabs[i].SetActive(i == tab);
            for (int i = 0; i < tabContents.Length; i++)
                if (tabContents[i] != null) tabContents[i].SetActive(i == tab);
        }

        // Aucune scène n'a d'EventSystem : on en crée un (module de l'Input System) à la 1re ouverture
        private static void EnsureEventSystem()
        {
            if (EventSystem.current != null || FindAnyObjectByType<EventSystem>() != null) return;
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        }
    }
}
