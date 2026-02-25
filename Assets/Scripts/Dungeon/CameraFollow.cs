using UnityEngine;

namespace RogueDice.Dungeon
{
    /// <summary>
    /// Smooth camera follow for dungeon exploration.
    /// Attach to the Main Camera.
    /// </summary>
    public class CameraFollow : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private float smoothSpeed = 8f;
        [SerializeField] private Vector3 offset = new(0, 0, -10f);

        void LateUpdate()
        {
            if (target == null)
            {
                // Try to find the player
                var player = FindFirstObjectByType<Player.PlayerController>();
                if (player != null)
                    target = player.transform;
                return;
            }

            Vector3 desired = target.position + offset;
            transform.position = Vector3.Lerp(transform.position, desired, smoothSpeed * Time.deltaTime);
        }

        public void SetTarget(Transform t) => target = t;
    }
}
