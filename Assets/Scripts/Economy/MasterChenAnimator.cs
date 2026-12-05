using Unity.Netcode;
using UnityEngine;

namespace SeekingForJade.Economy
{
    public enum TraderAnimReaction : byte
    {
        Idle = 0,
        Greet = 1,
        Appraise = 2,
        Celebrate = 3
    }

    public class MasterChenAnimator : MonoBehaviour
    {
        [Header("Head Look-At Settings")]
        [SerializeField] private float lookRange = 7.0f;
        [SerializeField] private float maxYawDegrees = 40f;
        [SerializeField] private float maxPitchDegrees = 16f;
        [SerializeField] private float lookSmoothSpeed = 6.5f;

        private static readonly int GreetTriggerHash = Animator.StringToHash("Greet");
        private static readonly int AppraiseTriggerHash = Animator.StringToHash("Appraise");
        private static readonly int CelebrateTriggerHash = Animator.StringToHash("Celebrate");

        private Animator animator;
        private Transform neckBone;
        private Transform headBone;

        private Transform targetLookTransform;
        private float searchTimer;
        private float currentYaw;
        private float currentPitch;
        private float nodTimer;

        private void Awake()
        {
            animator = GetComponentInChildren<Animator>(true);
            if (animator != null && animator.isHuman)
            {
                neckBone = animator.GetBoneTransform(HumanBodyBones.Neck);
                headBone = animator.GetBoneTransform(HumanBodyBones.Head);
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            searchTimer -= dt;
            if (searchTimer <= 0f)
            {
                searchTimer = 0.25f;
                RefreshNearestPlayerTarget();
            }

            if (nodTimer > 0f)
            {
                nodTimer = Mathf.Max(0f, nodTimer - dt);
            }

            float goalYaw = 0f;
            float goalPitch = 0f;

            if (targetLookTransform != null)
            {
                Vector3 origin = headBone != null ? headBone.position : transform.position + Vector3.up * 1.65f;
                Vector3 targetPos = targetLookTransform.position + Vector3.up * 1.55f;
                Vector3 toTarget = targetPos - origin;

                if (toTarget.sqrMagnitude <= lookRange * lookRange && toTarget.sqrMagnitude > 0.05f)
                {
                    Vector3 flatDir = new Vector3(toTarget.x, 0f, toTarget.z);
                    if (flatDir.sqrMagnitude > 0.001f)
                    {
                        float signedYaw = Vector3.SignedAngle(transform.forward, flatDir.normalized, Vector3.up);
                        if (Mathf.Abs(signedYaw) < 95f)
                        {
                            goalYaw = Mathf.Clamp(signedYaw, -maxYawDegrees, maxYawDegrees);
                            float horizDist = flatDir.magnitude;
                            float pitchAngle = -Mathf.Atan2(toTarget.y, Mathf.Max(0.2f, horizDist)) * Mathf.Rad2Deg;
                            goalPitch = Mathf.Clamp(pitchAngle, -maxPitchDegrees, maxPitchDegrees);
                        }
                    }
                }
            }

            float t = Mathf.Clamp01(dt * lookSmoothSpeed);
            currentYaw = Mathf.Lerp(currentYaw, goalYaw, t);
            currentPitch = Mathf.Lerp(currentPitch, goalPitch, t);
        }

        private void LateUpdate()
        {
            if (animator == null || !animator.isHuman) return;

            float nodPitchOffset = nodTimer > 0f ? Mathf.Sin((nodTimer / 0.45f) * Mathf.PI * 2f) * 7f : 0f;
            float totalPitch = currentPitch + nodPitchOffset;

            if (Mathf.Abs(currentYaw) < 0.2f && Mathf.Abs(totalPitch) < 0.2f) return;

            Quaternion neckRot = Quaternion.AngleAxis(currentYaw * 0.35f, transform.up)
                               * Quaternion.AngleAxis(totalPitch * 0.35f, transform.right);
            Quaternion headRot = Quaternion.AngleAxis(currentYaw * 0.65f, transform.up)
                               * Quaternion.AngleAxis(totalPitch * 0.65f, transform.right);

            if (neckBone != null)
            {
                neckBone.rotation = neckRot * neckBone.rotation;
            }
            if (headBone != null)
            {
                headBone.rotation = headRot * headBone.rotation;
            }
        }

        public void TriggerReaction(TraderAnimReaction reaction)
        {
            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>(true);
            }

            nodTimer = 0.45f;

            if (animator == null) return;

            switch (reaction)
            {
                case TraderAnimReaction.Greet:
                    animator.SetTrigger(GreetTriggerHash);
                    break;
                case TraderAnimReaction.Appraise:
                    animator.SetTrigger(AppraiseTriggerHash);
                    break;
                case TraderAnimReaction.Celebrate:
                    animator.SetTrigger(CelebrateTriggerHash);
                    break;
            }
        }

        private void RefreshNearestPlayerTarget()
        {
            targetLookTransform = null;
            float bestDistSq = lookRange * lookRange;
            Vector3 myPos = transform.position;

            NetworkManager nm = NetworkManager.Singleton;
            if (nm != null && nm.IsListening && nm.ConnectedClientsList != null)
            {
                var clients = nm.ConnectedClientsList;
                for (int i = 0; i < clients.Count; i++)
                {
                    NetworkObject playerObj = clients[i].PlayerObject;
                    if (playerObj == null) continue;

                    float distSq = (playerObj.transform.position - myPos).sqrMagnitude;
                    if (distSq < bestDistSq)
                    {
                        bestDistSq = distSq;
                        targetLookTransform = playerObj.transform;
                    }
                }
            }
            else if (Camera.main != null)
            {
                float distSq = (Camera.main.transform.position - myPos).sqrMagnitude;
                if (distSq < bestDistSq)
                {
                    targetLookTransform = Camera.main.transform;
                }
            }
        }
    }
}
