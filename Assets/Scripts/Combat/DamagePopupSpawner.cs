using DBZ.Player;
using UnityEngine;

namespace DBZ.Combat
{
    // À poser sur tout ce qui a des PV (cibles, ennemis, joueur) :
    // affiche un DamagePopup au-dessus de l'objet à chaque coup reçu (chiffres rouges) et à chaque soin (chiffres verts)
    [RequireComponent(typeof(Health))]
    public class DamagePopupSpawner : MonoBehaviour
    {
        [SerializeField] private DamagePopup popupPrefab;

        [Tooltip("Afficher les dégâts reçus (décoché sur le joueur : seuls ses soins s'affichent)")]
        [SerializeField] private bool showDamage = true;
        [Tooltip("Afficher les PV rendus par un soin")]
        [SerializeField] private bool showHeal = true;
        [Tooltip("Chiffres des dégâts reçus propres à cet objet, 0 à 9 (vide = chiffres rouges du DamagePopup ; Goku : blancs, player_damage_digits)")]
        [SerializeField] private Sprite[] damageDigitSprites = new Sprite[0];
        [Tooltip("Afficher « 0 » en gris quand un coup ne fait rien (stase des boss)")]
        [SerializeField] private bool showBlocked = true;

        [Tooltip("Chiffres du Ki perdu (coups de Yakon), 0 à 9 ; vide = pas de chiffre. Joueur seulement (PlayerKi)")]
        [SerializeField] private Sprite[] kiLossDigitSprites = new Sprite[0];
        [Tooltip("Le chiffre du Ki perdu apparaît ces pixels au-dessus de celui des PV (lisibles tous les deux)")]
        [SerializeField] private int kiLossRaisePixels = 9;

        [Tooltip("Position d'apparition par rapport à l'objet, en cases")]
        [SerializeField] private Vector2 offset = new Vector2(0f, 0.5f);

        [Tooltip("Décalage horizontal aléatoire maximum, en pixels, pour que les coups rapprochés ne se superposent pas")]
        [SerializeField] private int horizontalJitter = 4;

        private Health health;
        private PlayerKi ki;

        private void Awake()
        {
            health = GetComponent<Health>();
            ki = GetComponent<PlayerKi>();
        }

        private void OnEnable()
        {
            health.Damaged += OnDamaged;
            health.Healed += OnHealed;
            health.BlockedHit += OnBlockedHit;
            if (ki != null)
                ki.Drained += OnKiDrained;
        }

        private void OnDisable()
        {
            health.Damaged -= OnDamaged;
            health.Healed -= OnHealed;
            health.BlockedHit -= OnBlockedHit;
            if (ki != null)
                ki.Drained -= OnKiDrained;
        }

        private void OnKiDrained(float amount)
        {
            if (kiLossDigitSprites == null || kiLossDigitSprites.Length < 10 || popupPrefab == null)
                return;
            float jitter = Random.Range(-horizontalJitter, horizontalJitter + 1) / 32f;
            Vector3 position = transform.position + (Vector3)offset + new Vector3(jitter, kiLossRaisePixels / 32f, 0f);
            DamagePopup popup = Instantiate(popupPrefab, position, Quaternion.identity);
            popup.Show(Mathf.Max(1, Mathf.RoundToInt(amount)), false, false, false, kiLossDigitSprites);
        }

        private void OnBlockedHit()
        {
            if (showBlocked)
                Spawn(0f, false, false, true);
        }

        private void OnDamaged(float amount, bool isCritical)
        {
            if (showDamage)
                Spawn(amount, isCritical, false);
        }

        private void OnHealed(float amount)
        {
            if (showHeal)
                Spawn(amount, false, true);
        }

        private void Spawn(float amount, bool isCritical, bool isHeal, bool isBlocked = false)
        {
            if (popupPrefab == null)
                return;

            float jitter = Random.Range(-horizontalJitter, horizontalJitter + 1) / 32f;
            Vector3 position = transform.position + (Vector3)offset + Vector3.right * jitter;

            // Pas de parent : le nombre reste en place même si la cible bouge ou disparaît
            DamagePopup popup = Instantiate(popupPrefab, position, Quaternion.identity);
            Sprite[] customDigits = !isHeal && !isBlocked ? damageDigitSprites : null;
            popup.Show(Mathf.RoundToInt(amount), isCritical, isHeal, isBlocked, customDigits);
        }
    }
}
