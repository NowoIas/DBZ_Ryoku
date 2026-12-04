using DBZ.Combat;
using DBZ.Player;
using DBZ.World;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace DBZ.Enemies
{
    // Sortie du ventre de Majin Buu (scène InsideBuu, 2026-12-04) : posé sur un objet de la scène.
    // Porte fermée au départ (tuile du calque closedLayer sur doorCell, case bloquée par une case pleine posée en jeu sur
    // le calque de collision du sol). Tous les ennemis de la scène K.O. (après en avoir vu au moins un) : après openDelay,
    // la tuile fermée est retirée (la porte ouverte peinte dessous apparaît) et la case libérée. Goku arrivé sur la case :
    // fondu, retour dans la scène d'où il vient (BellyTrip), sur sa case d'avant, à côté de Buu.
    // Lancé directement dans InsideBuu (sans voyage en cours) : retour dans fallbackScene, à la place du joueur de cette scène
    public class BellyExit : MonoBehaviour
    {
        [Tooltip("Case de la porte (coordonnées de case de la Grid)")]
        [SerializeField] private Vector3Int doorCell = new Vector3Int(0, 3, 0);
        [Tooltip("Calque de la porte fermée (vide = calque nommé « Decor 2 »)")]
        [SerializeField] private Tilemap closedLayer;
        [Tooltip("Case pleine posée en jeu sur le calque de collision du sol tant que la porte est fermée")]
        [SerializeField] private TileBase blockingTile;
        [Tooltip("Temps entre le dernier K.O. et l'ouverture de la porte (secondes)")]
        [SerializeField] private float openDelay = 0.5f;
        [Tooltip("Durée du fondu au noir et du retour de l'image (secondes)")]
        [SerializeField] private float fadeDuration = 0.3f;
        [Tooltip("Scène de retour si Goku n'est pas arrivé par Buu (essai direct de la scène)")]
        [SerializeField] private string fallbackScene = "Overworld";

        private bool sawEnemies;
        private float clearTime = -1f;
        private bool leaving;
        private bool isOpen;
        private float nextCheck;
        private Tilemap collisionLayer;
        private Transform player;

        private void Start()
        {
            if (closedLayer == null)
                closedLayer = FindLayer("Decor 2");
            foreach (var map in FindObjectsByType<CollisionMap>())
            {
                if (map.Level == 0 && map.gameObject.scene == gameObject.scene)
                {
                    collisionLayer = map.GetComponent<Tilemap>();
                    break;
                }
            }
            // Porte fermée : case bloquée (rien de déjà peint sur la case de collision)
            if (collisionLayer != null && blockingTile != null && !collisionLayer.HasTile(doorCell))
                collisionLayer.SetTile(doorCell, blockingTile);
            else
                collisionLayer = null;
        }

        private Tilemap FindLayer(string layerName)
        {
            foreach (var tilemap in FindObjectsByType<Tilemap>())
            {
                if (tilemap.name == layerName && tilemap.gameObject.scene == gameObject.scene)
                    return tilemap;
            }
            return null;
        }

        private void Update()
        {
            if (leaving)
                return;
            if (isOpen)
            {
                CheckPlayerAtDoor();
                return;
            }
            if (Time.time < nextCheck)
                return;
            nextCheck = Time.time + 0.2f;

            int alive = 0;
            // Ennemis qui se déplacent, Blisters (fixes) et tourelles
            foreach (var health in FindObjectsByType<Health>())
            {
                if (health.IsDead || health.gameObject.scene != gameObject.scene)
                    continue;
                if (health.GetComponent<EnemyController>() != null || health.GetComponent<Blister>() != null
                    || health.GetComponent<Turret>() != null)
                    alive++;
            }
            if (alive > 0)
            {
                sawEnemies = true;
                clearTime = -1f;
                return;
            }
            if (!sawEnemies)
                return;
            if (clearTime < 0f)
                clearTime = Time.time;
            if (Time.time - clearTime >= openDelay)
                Open();
        }

        // Tous K.O. : tuile fermée retirée (la porte ouverte peinte dessous apparaît), case libérée
        private void Open()
        {
            isOpen = true;
            if (closedLayer != null)
                closedLayer.SetTile(doorCell, null);
            if (collisionLayer != null)
                collisionLayer.SetTile(doorCell, null);
        }

        // Goku arrivé (à pied, pas en train d'avancer) sur la case de la porte
        private void CheckPlayerAtDoor()
        {
            if (player == null)
            {
                var found = GameObject.FindWithTag("Player");
                if (found == null)
                    return;
                player = found.transform;
            }
            var controller = player.GetComponent<PlayerController>();
            if (controller == null || controller.IsFlying)
                return;
            Vector3 position = player.position;
            if ((controller.OccupiedCell - position).sqrMagnitude > 0.0001f)
                return;
            Vector3 doorCenter = closedLayer != null ? closedLayer.GetCellCenterWorld(doorCell)
                : new Vector3(doorCell.x + 0.5f, doorCell.y + 0.5f, 0f);
            doorCenter.z = position.z;
            if ((position - doorCenter).sqrMagnitude < 0.01f)
                Leave();
        }

        private void Leave()
        {
            var player = GameObject.FindWithTag("Player");
            if (player == null)
                return;
            var health = player.GetComponent<Health>();
            if (health == null || health.IsDead)
                return;
            var controller = player.GetComponent<PlayerController>();
            var ki = player.GetComponent<PlayerKi>();

            var arrival = new SceneTransition.Arrival { FromScene = gameObject.scene.name };
            string target = fallbackScene;
            if (BellyTrip.Pending && !string.IsNullOrEmpty(BellyTrip.ReturnScene))
            {
                target = BellyTrip.ReturnScene;
                arrival.UsePosition = true;
                arrival.Position = BellyTrip.PlayerCell;
                // Tourné vers Buu
                Vector2 towardBoss = BellyTrip.BossPosition - BellyTrip.PlayerCell;
                arrival.Direction = new Vector2(Mathf.Sign(towardBoss.x), 0f);
            }
            if (ki != null)
                PlayerState.Save(health, ki, controller != null && controller.IsGhost);
            if (SceneTransition.Go(target, arrival, fadeDuration, fadeDuration))
            {
                leaving = true;
                if (BellyTrip.Pending)
                {
                    BellyTrip.Pending = false;
                    BellyTrip.Returning = true;
                }
            }
        }
    }
}
