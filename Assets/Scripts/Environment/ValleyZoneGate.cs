using UnityEngine;

namespace SeekingForJade.Environment
{
    public enum ValleyBarrierStyle : byte
    {
        BrokenBridge = 0,
        Rockslide = 1,
        FloodedMineBlockade = 2,
        SwingGate = 3
    }

    /// <summary>
    /// Diegetic environmental barrier sealing each valley expansion until unlocked:
    /// - BrokenBridge: collapsed planks while locked; restores the timber bridge on unlock.
    /// - Rockslide: fallen mountain boulders plugging the canyon; settles & clears on unlock.
    /// - FloodedMineBlockade: dark flood pool & timber seal; drains & clears on unlock.
    /// - SwingGate: double hinged wooden doors.
    /// </summary>
    public class ValleyZoneGate : MonoBehaviour
    {
        [Header("Gate Configuration")]
        [SerializeField] private ValleyZoneId zoneId = ValleyZoneId.HpakantRiverbed;
        [SerializeField] private ValleyBarrierStyle barrierStyle = ValleyBarrierStyle.BrokenBridge;

        [Header("Diegetic Environmental Groups")]
        [SerializeField] private GameObject lockedObstacleGroup;
        [SerializeField] private GameObject unlockedPassageGroup;
        [SerializeField] private Transform animatedObstacleRoot;
        [SerializeField] private Collider blockingCollider;

        [Header("Legacy Swing Door Fallback")]
        [SerializeField] private Transform leftDoor;
        [SerializeField] private Transform rightDoor;
        [SerializeField] private GameObject lockSignVisual;
        [SerializeField] private float openSwingAngle = 78f;

        [Header("Transition Timing")]
        [SerializeField] private float transitionSpeed = 1.6f;

        private Quaternion leftClosedRot;
        private Quaternion rightClosedRot;
        private Vector3 obstacleBaseLocalPos;
        private Vector3 passageBaseLocalPos;
        private float openBlend;
        private bool hasInitialized;

        public ValleyZoneId ZoneId => zoneId;
        public ValleyBarrierStyle BarrierStyle => barrierStyle;
        public bool IsUnlocked => ValleyZoneManager.Instance != null && ValleyZoneManager.Instance.IsZoneUnlocked(zoneId);

        private void Awake()
        {
            CacheClosedTransforms();
        }

        private void Start()
        {
            CacheClosedTransforms();
            ApplyInstantState(IsUnlocked);
        }

        private void CacheClosedTransforms()
        {
            if (hasInitialized) return;
            hasInitialized = true;

            if (leftDoor != null) leftClosedRot = leftDoor.localRotation;
            if (rightDoor != null) rightClosedRot = rightDoor.localRotation;
            if (animatedObstacleRoot != null) obstacleBaseLocalPos = animatedObstacleRoot.localPosition;
            if (unlockedPassageGroup != null) passageBaseLocalPos = unlockedPassageGroup.transform.localPosition;
        }

        private void ApplyInstantState(bool unlocked)
        {
            openBlend = unlocked ? 1f : 0f;
            if (blockingCollider != null) blockingCollider.enabled = !unlocked;
            if (lockSignVisual != null) lockSignVisual.SetActive(!unlocked);
            ApplyBarrierState(openBlend, unlocked);
        }

        private void Update()
        {
            bool unlocked = IsUnlocked;

            if (blockingCollider != null && blockingCollider.enabled == unlocked)
            {
                blockingCollider.enabled = !unlocked;
            }
            if (lockSignVisual != null && lockSignVisual.activeSelf == unlocked)
            {
                lockSignVisual.SetActive(!unlocked);
            }

            float target = unlocked ? 1f : 0f;
            if (Mathf.Approximately(openBlend, target)) return;

            openBlend = Mathf.MoveTowards(openBlend, target, Time.deltaTime * transitionSpeed);
            ApplyBarrierState(openBlend, unlocked);
        }

        private void ApplyBarrierState(float blend, bool unlocked)
        {
            if (barrierStyle == ValleyBarrierStyle.SwingGate)
            {
                if (leftDoor != null)
                {
                    leftDoor.localRotation = leftClosedRot * Quaternion.Euler(0f, -openSwingAngle * blend, 0f);
                }
                if (rightDoor != null)
                {
                    rightDoor.localRotation = rightClosedRot * Quaternion.Euler(0f, openSwingAngle * blend, 0f);
                }
                return;
            }

            if (unlocked)
            {
                if (lockedObstacleGroup != null)
                {
                    bool stillClearing = blend < 0.98f;
                    if (lockedObstacleGroup.activeSelf != stillClearing)
                    {
                        lockedObstacleGroup.SetActive(stillClearing);
                    }
                    if (animatedObstacleRoot != null && stillClearing)
                    {
                        animatedObstacleRoot.localPosition = obstacleBaseLocalPos + Vector3.down * (3.6f * blend);
                    }
                }

                if (unlockedPassageGroup != null)
                {
                    if (!unlockedPassageGroup.activeSelf) unlockedPassageGroup.SetActive(true);
                    if (barrierStyle == ValleyBarrierStyle.BrokenBridge)
                    {
                        unlockedPassageGroup.transform.localPosition = passageBaseLocalPos + Vector3.down * ((1f - blend) * 1.4f);
                    }
                }
            }
            else
            {
                if (lockedObstacleGroup != null && !lockedObstacleGroup.activeSelf)
                {
                    lockedObstacleGroup.SetActive(true);
                }
                if (animatedObstacleRoot != null)
                {
                    animatedObstacleRoot.localPosition = obstacleBaseLocalPos;
                }
                if (unlockedPassageGroup != null && unlockedPassageGroup.activeSelf)
                {
                    unlockedPassageGroup.SetActive(false);
                }
            }
        }

        public string GetLockedPrompt()
        {
            string req = ValleyZoneManager.GetUnlockRequirementLabel(zoneId);
            return barrierStyle switch
            {
                ValleyBarrierStyle.BrokenBridge => $"Collapsed River Bridge — {req}",
                ValleyBarrierStyle.Rockslide => $"Blocked Mountain Pass (Rockslide) — {req}",
                ValleyBarrierStyle.FloodedMineBlockade => $"Flooded & Sealed Mine Entrance — {req}",
                _ => $"{ValleyZoneManager.GetZoneDisplayName(zoneId)} Sealed — {req}"
            };
        }
    }
}
