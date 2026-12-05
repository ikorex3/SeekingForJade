using UnityEngine;

namespace SeekingForJade.Environment
{
    /// <summary>
    /// Physical valley barrier that stays sealed while its ValleyZoneId is locked
    /// and smoothly opens without loading screens as soon as ValleyZoneManager unlocks the zone.
    /// </summary>
    public class ValleyZoneGate : MonoBehaviour
    {
        [Header("Gate Configuration")]
        [SerializeField] private ValleyZoneId zoneId = ValleyZoneId.HpakantRiverbed;
        [SerializeField] private Transform leftDoor;
        [SerializeField] private Transform rightDoor;
        [SerializeField] private Collider blockingCollider;
        [SerializeField] private GameObject lockSignVisual;

        [Header("Animation")]
        [SerializeField] private bool isVerticalStoneSeal = false;
        [SerializeField] private float openSwingAngle = 78f;
        [SerializeField] private float sealDropDistance = 3.2f;
        [SerializeField] private float openSpeed = 2.6f;

        private Quaternion leftClosedRot;
        private Quaternion rightClosedRot;
        private Vector3 leftClosedPos;
        private Vector3 rightClosedPos;
        private float openBlend = 0f;
        private bool hasInitialized = false;

        public ValleyZoneId ZoneId => zoneId;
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

            if (leftDoor != null)
            {
                leftClosedRot = leftDoor.localRotation;
                leftClosedPos = leftDoor.localPosition;
            }
            if (rightDoor != null)
            {
                rightClosedRot = rightDoor.localRotation;
                rightClosedPos = rightDoor.localPosition;
            }
        }

        private void ApplyInstantState(bool unlocked)
        {
            openBlend = unlocked ? 1f : 0f;
            if (blockingCollider != null) blockingCollider.enabled = !unlocked;
            if (lockSignVisual != null) lockSignVisual.SetActive(!unlocked);
            ApplyDoorBlend(openBlend);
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

            openBlend = Mathf.MoveTowards(openBlend, target, Time.deltaTime * openSpeed);
            ApplyDoorBlend(openBlend);
        }

        private void ApplyDoorBlend(float blend)
        {
            if (isVerticalStoneSeal)
            {
                if (leftDoor != null)
                {
                    leftDoor.localPosition = leftClosedPos + Vector3.down * (sealDropDistance * blend);
                }
                if (rightDoor != null)
                {
                    rightDoor.localPosition = rightClosedPos + Vector3.down * (sealDropDistance * blend);
                }
            }
            else
            {
                if (leftDoor != null)
                {
                    leftDoor.localRotation = leftClosedRot * Quaternion.Euler(0f, -openSwingAngle * blend, 0f);
                }
                if (rightDoor != null)
                {
                    rightDoor.localRotation = rightClosedRot * Quaternion.Euler(0f, openSwingAngle * blend, 0f);
                }
            }
        }

        public string GetLockedPrompt()
        {
            string zoneName = ValleyZoneManager.GetZoneDisplayName(zoneId);
            string req = ValleyZoneManager.GetUnlockRequirementLabel(zoneId);
            return $"{zoneName} Sealed  —  {req}";
        }
    }
}
