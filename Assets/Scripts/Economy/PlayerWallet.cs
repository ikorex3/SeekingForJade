using System;
using SeekingForJade.UI;
using Unity.Netcode;
using UnityEngine;

namespace SeekingForJade.Economy
{
    public class PlayerWallet : NetworkBehaviour
    {
        public static PlayerWallet LocalInstance { get; private set; }
        public static PlayerWallet Instance => LocalInstance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            LocalInstance = null;
        }

        [Header("Starting Funds")]
        [SerializeField] private int cash = 150;

        [Header("Notifications")]
        [SerializeField] private string lastTransactionMessage = "";
        [SerializeField] private float messageTimer = 0f;

        private readonly NetworkVariable<int> netCash = new(
            150,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        public int Cash => IsSpawned ? netCash.Value : cash;

        public event Action<int> OnCashChanged;

        private void Awake()
        {
            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsListening)
            {
                if (LocalInstance == null)
                {
                    LocalInstance = this;
                }
            }
        }

        private void Start()
        {
            if (!IsSpawned && (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsListening))
            {
                GameHUD.EnsureExists().SetWallet(cash);
            }
        }

        public override void OnNetworkSpawn()
        {
            netCash.OnValueChanged += HandleCashChanged;

            if (IsServer)
            {
                netCash.Value = cash;
            }
            else
            {
                cash = netCash.Value;
            }

            if (IsOwner)
            {
                LocalInstance = this;
                GameHUD.EnsureExists().SetWallet(netCash.Value);
                OnCashChanged?.Invoke(netCash.Value);
            }
        }

        public override void OnNetworkDespawn()
        {
            netCash.OnValueChanged -= HandleCashChanged;

            if (LocalInstance == this)
            {
                LocalInstance = null;
            }
        }

        private void Update()
        {
            if (messageTimer > 0f)
            {
                messageTimer -= Time.deltaTime;
                if (messageTimer <= 0f)
                {
                    lastTransactionMessage = "";
                }
            }
        }

        private void HandleCashChanged(int previousValue, int newValue)
        {
            cash = newValue;
            if (IsOwner)
            {
                GameHUD.EnsureExists().SetWallet(newValue);
                OnCashChanged?.Invoke(newValue);
            }
        }

        public void AddMoney(int amount, string reason = "")
        {
            ServerAddMoney(amount, reason);
        }

        public void ServerSetCash(int exactCash)
        {
            if (IsSpawned && !IsServer) return;

            int clamped = Mathf.Max(0, exactCash);
            cash = clamped;
            if (IsSpawned)
            {
                netCash.Value = clamped;
            }

            if (IsOwner || !IsSpawned)
            {
                GameHUD.EnsureExists().SetWallet(clamped);
                OnCashChanged?.Invoke(clamped);
            }
        }

        public bool TrySpendMoney(int amount, string item = "")
        {
            return ServerTrySpendMoney(amount, item);
        }

        public void ServerAddMoney(int amount, string reason = "")
        {
            if (amount <= 0) return;
            if (IsSpawned && !IsServer) return;

            int newBalance = Cash + amount;
            cash = newBalance;
            lastTransactionMessage = $"+${amount:N0} ({reason})";
            messageTimer = 3.5f;

            if (IsSpawned)
            {
                netCash.Value = newBalance;
                NotifyTransactionClientRpc(newBalance, lastTransactionMessage, true, BuildOwnerClientRpcParams());
            }
            else
            {
                GameHUD.EnsureExists().SetWallet(newBalance, lastTransactionMessage);
                OnCashChanged?.Invoke(newBalance);
            }
        }

        public bool ServerTrySpendMoney(int amount, string item = "")
        {
            if (amount <= 0) return false;
            if (IsSpawned && !IsServer) return false;
            if (Cash < amount) return false;

            int newBalance = Cash - amount;
            cash = newBalance;
            lastTransactionMessage = $"-${amount:N0} ({item})";
            messageTimer = 3.5f;

            if (IsSpawned)
            {
                netCash.Value = newBalance;
                NotifyTransactionClientRpc(newBalance, lastTransactionMessage, false, BuildOwnerClientRpcParams());
            }
            else
            {
                GameHUD.EnsureExists().SetWallet(newBalance, lastTransactionMessage);
                OnCashChanged?.Invoke(newBalance);
            }

            return true;
        }

        public void ServerNotifyToast(string message, bool isPositive = false)
        {
            if (string.IsNullOrEmpty(message)) return;

            if (IsSpawned)
            {
                if (!IsServer) return;
                NotifyToastClientRpc(message, isPositive, BuildOwnerClientRpcParams());
            }
            else
            {
                GameHUD.EnsureExists().ShowToast(message, isPositive);
            }
        }

        public static PlayerWallet GetForClient(ulong clientId)
        {
            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsListening)
            {
                return LocalInstance;
            }

            if (NetworkManager.Singleton.ConnectedClients != null &&
                NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out var client) &&
                client.PlayerObject != null &&
                client.PlayerObject.TryGetComponent<PlayerWallet>(out var wallet))
            {
                return wallet;
            }

            return null;
        }

        private ClientRpcParams BuildOwnerClientRpcParams()
        {
            return new ClientRpcParams
            {
                Send = new ClientRpcSendParams
                {
                    TargetClientIds = new[] { OwnerClientId }
                }
            };
        }

        [ClientRpc]
        private void NotifyTransactionClientRpc(int updatedCash, string message, bool isPositive, ClientRpcParams rpcParams = default)
        {
            GameHUD hud = GameHUD.EnsureExists();
            hud.SetWallet(updatedCash);
            hud.ShowToast(message, isPositive);
        }

        [ClientRpc]
        private void NotifyToastClientRpc(string message, bool isPositive, ClientRpcParams rpcParams = default)
        {
            GameHUD.EnsureExists().ShowToast(message, isPositive);
        }
    }
}
