using System;
using SeekingForJade.UI;
using UnityEngine;

namespace SeekingForJade.Economy
{
    public class PlayerWallet : MonoBehaviour
    {
        public static PlayerWallet Instance { get; private set; }

        [Header("Starting Funds")]
        [SerializeField] private int cash = 150;

        [Header("Notifications")]
        [SerializeField] private string lastTransactionMessage = "";
        [SerializeField] private float messageTimer = 0f;

        public int Cash => cash;

        public event Action<int> OnCashChanged;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
            }
        }

        private void Start()
        {
            GameHUD.EnsureExists().SetWallet(cash);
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

        public void AddMoney(int amount, string reason = "")
        {
            if (amount <= 0) return;
            cash += amount;
            lastTransactionMessage = $"+${amount:N0} ({reason})";
            messageTimer = 3.5f;
            GameHUD.EnsureExists().SetWallet(cash, lastTransactionMessage);
            OnCashChanged?.Invoke(cash);
        }

        public bool TrySpendMoney(int amount, string item = "")
        {
            if (amount <= 0 || cash < amount) return false;
            cash -= amount;
            lastTransactionMessage = $"-${amount:N0} ({item})";
            messageTimer = 3.5f;
            GameHUD.EnsureExists().SetWallet(cash, lastTransactionMessage);
            OnCashChanged?.Invoke(cash);
            return true;
        }
    }
}
