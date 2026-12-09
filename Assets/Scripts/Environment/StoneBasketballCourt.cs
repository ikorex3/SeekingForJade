using System.Collections.Generic;
using SeekingForJade.Jade;
using SeekingForJade.UI;
using SeekingForJade.VFX;
using TMPro;
using Unity.Netcode;
using UnityEngine;

namespace SeekingForJade.Environment
{
    /// <summary>
    /// Helper trigger component attached on the hoop rim sphere collider.
    /// </summary>
    public class HoopRimTrigger : MonoBehaviour
    {
        [SerializeField] private StoneBasketballCourt ownerCourt;

        public void SetOwner(StoneBasketballCourt court) => ownerCourt = court;

        private void OnTriggerEnter(Collider other)
        {
            if (ownerCourt != null)
            {
                ownerCourt.ServerHandleRimTrigger(other);
            }
        }
    }

    /// <summary>
    /// Courtyard Stone Basketball Hoop Court: throw any jade boulder into the brass rim without shattering it
    /// to rack up co-op synced baskets, streaks, and emerald celebration mini-firework bursts.
    /// </summary>
    [RequireComponent(typeof(NetworkObject))]
    public class StoneBasketballCourt : NetworkBehaviour
    {
        public const float NonShatterRadiusMeters = 5.6f;

        public static StoneBasketballCourt Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        [Header("Court References")]
        [SerializeField] private Transform rimCenterPoint;
        [SerializeField] private TMP_Text scoreboardText;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip swishCheerSound;

        private readonly NetworkVariable<int> netTotalBaskets = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<int> netCurrentStreak = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<int> netBestStreak = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private int localTotalBaskets;
        private int localCurrentStreak;
        private int localBestStreak;
        private readonly Dictionary<ProceduralRock, float> rockCooldowns = new Dictionary<ProceduralRock, float>();

        public int TotalBaskets => IsSpawned ? netTotalBaskets.Value : localTotalBaskets;
        public int CurrentStreak => IsSpawned ? netCurrentStreak.Value : localCurrentStreak;
        public int BestStreak => IsSpawned ? netBestStreak.Value : localBestStreak;

        public static bool IsInsideNonShatterCourt(Vector3 worldPos)
        {
            if (Instance == null) return false;
            Vector3 delta = worldPos - Instance.transform.position;
            delta.y = 0f;
            return delta.sqrMagnitude <= NonShatterRadiusMeters * NonShatterRadiusMeters;
        }

        private void Awake()
        {
            Instance = this;
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            if (audioSource != null)
            {
                audioSource.spatialBlend = 1f;
                audioSource.playOnAwake = false;
            }
            UpdateScoreboardVisual();
        }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            netTotalBaskets.OnValueChanged += HandleScoreChanged;
            netCurrentStreak.OnValueChanged += HandleScoreChanged;
            netBestStreak.OnValueChanged += HandleScoreChanged;

            if (IsServer)
            {
                netTotalBaskets.Value = localTotalBaskets;
                netCurrentStreak.Value = localCurrentStreak;
                netBestStreak.Value = localBestStreak;
            }
            else
            {
                localTotalBaskets = netTotalBaskets.Value;
                localCurrentStreak = netCurrentStreak.Value;
                localBestStreak = netBestStreak.Value;
            }
            UpdateScoreboardVisual();
        }

        public override void OnNetworkDespawn()
        {
            netTotalBaskets.OnValueChanged -= HandleScoreChanged;
            netCurrentStreak.OnValueChanged -= HandleScoreChanged;
            netBestStreak.OnValueChanged -= HandleScoreChanged;
            if (Instance == this) Instance = null;
        }

        private void HandleScoreChanged(int prev, int next)
        {
            UpdateScoreboardVisual();
        }

        public string GetScoreboardPrompt()
        {
            return $"Jade Hoop Score: {TotalBaskets} (Best: {BestStreak})  ·  [E] Reset Court Score";
        }

        public void RequestResetScoreLocal()
        {
            if (IsSpawned) RequestResetScoreServerRpc();
            else ServerResetScores();
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void RequestResetScoreServerRpc(RpcParams rpcParams = default)
        {
            ServerResetScores();
        }

        private void ServerResetScores()
        {
            if (IsSpawned && !IsServer) return;
            localTotalBaskets = 0;
            localCurrentStreak = 0;
            if (IsSpawned)
            {
                netTotalBaskets.Value = 0;
                netCurrentStreak.Value = 0;
                BroadcastResetToastClientRpc();
            }
            else
            {
                UpdateScoreboardVisual();
                GameHUD.EnsureExists().ShowToast("Stone Basketball Court scoreboard reset!", false, 2.2f);
            }
        }

        public void ServerHandleRimTrigger(Collider other)
        {
            if (IsSpawned && !IsServer) return;
            if (other == null) return;

            ProceduralRock rock = other.GetComponentInParent<ProceduralRock>();
            if (rock == null) return;

            Rigidbody rb = rock.GetComponent<Rigidbody>();
            if (rb != null && rb.linearVelocity.y > -0.10f) return;

            float now = Time.unscaledTime;
            if (rockCooldowns.TryGetValue(rock, out float nextAllowed) && now < nextAllowed) return;
            rockCooldowns[rock] = now + 1.8f;

            // Disarm impact breaker cleanly so the "basketball" boulder bounces instead of breaking
            if (rock.TryGetComponent<RockImpactBreaker>(out var breaker))
            {
                breaker.ResetBreaker();
            }

            localTotalBaskets = TotalBaskets + 1;
            localCurrentStreak = CurrentStreak + 1;
            if (localCurrentStreak > BestStreak) localBestStreak = localCurrentStreak;
            else localBestStreak = BestStreak;

            if (IsSpawned)
            {
                netTotalBaskets.Value = localTotalBaskets;
                netCurrentStreak.Value = localCurrentStreak;
                netBestStreak.Value = localBestStreak;
            }

            Vector3 rimPos = rimCenterPoint != null ? rimCenterPoint.position : transform.position + Vector3.up * 2.8f;
            if (IsSpawned)
            {
                BroadcastBasketScoredClientRpc(rimPos, localTotalBaskets, localCurrentStreak, localBestStreak);
            }
            else
            {
                PlaySwishEffectsLocal(rimPos, localTotalBaskets, localCurrentStreak, localBestStreak);
            }
        }

        [ClientRpc]
        private void BroadcastBasketScoredClientRpc(Vector3 rimPos, int total, int streak, int best)
        {
            PlaySwishEffectsLocal(rimPos, total, streak, best);
        }

        [ClientRpc]
        private void BroadcastResetToastClientRpc()
        {
            UpdateScoreboardVisual();
            GameHUD.EnsureExists().ShowToast("Stone Basketball Court scoreboard reset!", false, 2.2f);
        }

        private void PlaySwishEffectsLocal(Vector3 rimPos, int total, int streak, int best)
        {
            UpdateScoreboardVisual();
            JadeFireworkLauncher.SpawnMiniCelebrationBurst(rimPos);

            if (audioSource != null && swishCheerSound != null)
            {
                audioSource.PlayOneShot(swishCheerSound, 0.85f);
            }

            GameHUD.EnsureExists().ShowToast($"SWISH! Jade Hoop Score: {total} (Best: {best})", true, 2.8f);
        }

        private void UpdateScoreboardVisual()
        {
            if (scoreboardText == null) return;
            scoreboardText.text = $"JADE HOOP\nSCORE: {TotalBaskets}\nBEST: {BestStreak}";
        }
    }
}
