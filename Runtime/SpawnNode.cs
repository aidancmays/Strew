using UnityEngine;

namespace Strew
{
    /// <summary>
    /// A place an item can turn up: on the ground by a wall, on a slab, inside a niche. The node's position is where
    /// the item's bottom rests and its forward is the way the item faces (turned by up to Yaw Jitter). It takes items
    /// of its size and smaller whose tags match its query. Put nodes inside level pieces; something that knows the
    /// level (a spawner) collects them after the level is built and asks an <see cref="ItemTable"/> what goes where.
    /// </summary>
    [AddComponentMenu("Strew/Spawn Node")]
    public class SpawnNode : MonoBehaviour
    {
        [Tooltip("The biggest item that fits here. Smaller items fit too.")]
        [SerializeField] ItemSize size = ItemSize.Small;
        [Tooltip("Which items may go here, by their tags. Empty = any item that fits.")]
        [SerializeField] TagQuery query = new TagQuery();
        [Tooltip("Use Fill Chance below instead of the spawner's.")]
        [SerializeField] bool overrideChance;
        [Range(0f, 1f)]
        [SerializeField] float fillChance = 0.5f;
        [Tooltip("The item is turned about the node's up axis by a seeded angle up to this, either way. 180 = any way.")]
        [Range(0f, 180f)]
        [SerializeField] float yawJitter = 180f;

        public ItemSize Size { get => size; set => size = value; }
        public TagQuery Query => query;
        public float YawJitter { get => yawJitter; set => yawJitter = Mathf.Clamp(value, 0f, 180f); }

        /// <summary>How likely this node is filled: its own chance when it overrides, else <paramref name="fallback"/>.</summary>
        public float ChanceOr(float fallback) => overrideChance ? fillChance : fallback;

        /// <summary>Sets the node's own fill chance (it then ignores the spawner's).</summary>
        public void SetChance(float chance)
        {
            overrideChance = true;
            fillChance = Mathf.Clamp01(chance);
        }

        /// <summary>Can this item go here?</summary>
        public bool Accepts(IStrewable item) => item != null && StrewPicker.Fits(size, query, item.Size, item.Tags);

        /// <summary>Where the item's bottom goes and how it faces, with a seeded turn.</summary>
        public Pose PoseFor(int seed)
        {
            var random = new StrewRandom(seed);
            float yaw = (random.Value() * 2f - 1f) * yawJitter;
            Transform t = transform;
            return new Pose(t.position, Quaternion.AngleAxis(yaw, t.up) * t.rotation);
        }

        void OnDrawGizmos() => Draw(false);
        void OnDrawGizmosSelected() => Draw(true);

        void Draw(bool selected)
        {
            Vector3 box = ItemSizes.Box(size);
            Color color = ItemSizes.GizmoColor(size);
            Matrix4x4 previous = Gizmos.matrix;
            Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);

            Vector3 center = new Vector3(0f, box.y * 0.5f, 0f);
            if (selected)
            {
                Gizmos.color = new Color(color.r, color.g, color.b, 0.25f);
                Gizmos.DrawCube(center, box);
            }
            Gizmos.color = color;
            Gizmos.DrawWireCube(center, box);
            // Facing, and a mark where it rests.
            Gizmos.DrawLine(Vector3.zero, new Vector3(0f, 0f, box.z * 0.75f));
            Gizmos.DrawWireSphere(Vector3.zero, 0.04f);
            if (!query.IsEmpty) Gizmos.DrawWireCube(center, box * 0.9f);

            Gizmos.matrix = previous;
        }
    }
}
