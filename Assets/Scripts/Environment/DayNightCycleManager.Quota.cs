using SeekingForJade.Core;
using SeekingForJade.Economy;
using SeekingForJade.UI;
using Unity.Netcode;
using UnityEngine;

namespace SeekingForJade.Environment
{
    /// <summary>
    /// Server-authoritative Hardcore 3-Day Rent / Quota progression attached to DayNightCycleManager.
    /// Automatically deducts rent from player/team balance at dawn after Day 3; fails into Hardcore Game Over if short.
    /// </summary>
    public partial class DayNightCycleManager
    {
        public const int DaysPerQuotaCycle = 3;
        public const int InitialQuotaAmount = 450;
        public const int QuotaMultiplier = 3;

        private readonly NetworkVariable<int> netDayNumber = new(
            1,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        private readonly NetworkVariable<int> netQuotaCycle = new(
            1,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        private readonly NetworkVariable<int> netQuotasPaid = new(
            0,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        private readonly NetworkVariable<bool> netQuotaFailed = new(
            false,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        private int localDayNumber = 1;
        private int localQuotaCycle = 1;
        private int localQuotasPaid = 0;
        private bool localQuotaFailed = false;
        private float quotaHudTimer = 0f;
        private int lastQuotaHudHash = int.MinValue;

        public int CurrentDayNumber => IsSpawned ? netDayNumber.Value : localDayNumber;
        public int CurrentQuotaCycle => IsSpawned ? netQuotaCycle.Value : localQuotaCycle;
        public int QuotasPaidCount => IsSpawned ? netQuotasPaid.Value : localQuotasPaid;
        public bool IsQuotaFailed => IsSpawned ? netQuotaFailed.Value : localQuotaFailed;

        public int CurrentQuotaAmount => ComputeQuotaAmount(CurrentQuotaCycle);
        public int DayInCurrentCycle => ((Mathf.Max(1, CurrentDayNumber) - 1) % DaysPerQuotaCycle) + 1;

        public static int ComputeQuotaAmount(int cycleIndex)
        {
            int c = Mathf.Max(1, cycleIndex);
            long val = InitialQuotaAmount;
            for (int i = 1; i < c; i++)
            {
                val *= QuotaMultiplier;
                if (val > 999_999_999) return 999_999_999;
            }
            return (int)val;
        }

        private static bool CrossedMidnight(float prevTime01, float nextTime01)
        {
            // Midnight rollover: 23:59 (0.999) -> 00:00 (0.000)
            return nextTime01 < prevTime01;
        }

        private bool IsQuotaClockPaused()
        {
            if (IsQuotaFailed) return true;
            if (GameMenuController.Instance != null)
            {
                MenuState st = GameMenuController.Instance.CurrentState;
                if (st == MenuState.MainMenu || st == MenuState.NewGame || st == MenuState.LoadGame ||
                    st == MenuState.JoinMultiplayer || st == MenuState.GameOver || st == MenuState.TutorialComplete)
                {
                    return true;
                }
            }
            return false;
        }

        private bool IsQuotaEnforced()
        {
            if (TutorialManager.Instance != null && TutorialManager.Instance.IsStandaloneTutorialMode)
            {
                return false;
            }
            return true;
        }

        private void OnQuotaNetworkSpawn()
        {
            netDayNumber.OnValueChanged += HandleQuotaNetIntChanged;
            netQuotaCycle.OnValueChanged += HandleQuotaNetIntChanged;
            netQuotasPaid.OnValueChanged += HandleQuotaNetIntChanged;
            netQuotaFailed.OnValueChanged += HandleQuotaFailedChanged;

            if (IsServer)
            {
                netDayNumber.Value = localDayNumber;
                netQuotaCycle.Value = localQuotaCycle;
                netQuotasPaid.Value = localQuotasPaid;
                netQuotaFailed.Value = localQuotaFailed;
            }
            else
            {
                localDayNumber = netDayNumber.Value;
                localQuotaCycle = netQuotaCycle.Value;
                localQuotasPaid = netQuotasPaid.Value;
                localQuotaFailed = netQuotaFailed.Value;
            }

            lastQuotaHudHash = int.MinValue;
            PushQuotaToHud();
        }

        private void OnQuotaNetworkDespawn()
        {
            netDayNumber.OnValueChanged -= HandleQuotaNetIntChanged;
            netQuotaCycle.OnValueChanged -= HandleQuotaNetIntChanged;
            netQuotasPaid.OnValueChanged -= HandleQuotaNetIntChanged;
            netQuotaFailed.OnValueChanged -= HandleQuotaFailedChanged;
        }

        private void HandleQuotaNetIntChanged(int prev, int next)
        {
            if (!IsServer)
            {
                localDayNumber = netDayNumber.Value;
                localQuotaCycle = netQuotaCycle.Value;
                localQuotasPaid = netQuotasPaid.Value;
            }
            lastQuotaHudHash = int.MinValue;
            PushQuotaToHud();
        }

        private void HandleQuotaFailedChanged(bool prev, bool next)
        {
            if (!IsServer)
            {
                localQuotaFailed = next;
            }
            lastQuotaHudHash = int.MinValue;
            PushQuotaToHud();
        }

        private void ServerAdvanceNewDay()
        {
            if (IsSpawned && !IsServer) return;
            if (IsQuotaFailed) return;

            int nextDay = CurrentDayNumber + 1;
            localDayNumber = nextDay;
            if (IsSpawned) netDayNumber.Value = nextDay;

            // Check if a 3-day rent cycle just ended (e.g., Day 4, Day 7, Day 10...)
            if (IsQuotaEnforced() && ((nextDay - 1) % DaysPerQuotaCycle == 0))
            {
                ServerEvaluateQuotaDeadline();
            }

            lastQuotaHudHash = int.MinValue;
            PushQuotaToHud();
        }

        private void ServerEvaluateQuotaDeadline()
        {
            int required = CurrentQuotaAmount;
            PlayerWallet[] wallets = FindObjectsByType<PlayerWallet>(FindObjectsSortMode.None);

            int totalCash = 0;
            for (int i = 0; i < wallets.Length; i++)
            {
                if (wallets[i] != null) totalCash += Mathf.Max(0, wallets[i].Cash);
            }

            if (totalCash >= required)
            {
                // Automatically deduct rent from team wallets
                int remaining = required;
                for (int i = 0; i < wallets.Length && remaining > 0; i++)
                {
                    PlayerWallet w = wallets[i];
                    if (w == null || w.Cash <= 0) continue;
                    int take = Mathf.Min(w.Cash, remaining);
                    if (w.ServerTrySpendMoney(take, $"Rent Quota #{CurrentQuotaCycle}"))
                    {
                        remaining -= take;
                    }
                }

                int paidCycle = CurrentQuotaCycle;
                int nextCycle = paidCycle + 1;
                localQuotasPaid = paidCycle;
                localQuotaCycle = nextCycle;

                if (IsSpawned)
                {
                    netQuotasPaid.Value = paidCycle;
                    netQuotaCycle.Value = nextCycle;
                    BroadcastQuotaPaidClientRpc(required, ComputeQuotaAmount(nextCycle), nextCycle);
                }
                else
                {
                    ShowQuotaPaidFeedbackLocal(required, ComputeQuotaAmount(nextCycle), nextCycle);
                }
            }
            else
            {
                // Hardcore Failure: Workshop Seized for Debt!
                localQuotaFailed = true;
                if (IsSpawned) netQuotaFailed.Value = true;

                // Delete the failed hardcore save slot
                if (SaveSlotManager.HasActiveSave && SaveSlotManager.ActiveSave != null)
                {
                    SaveSlotManager.DeleteSave(SaveSlotManager.ActiveSave.slotId);
                }

                int totalEarnings = 0;
                PlayerProgression[] progs = FindObjectsByType<PlayerProgression>(FindObjectsSortMode.None);
                for (int i = 0; i < progs.Length; i++)
                {
                    if (progs[i] != null) totalEarnings += progs[i].LifetimeEarnings;
                }

                int daysSurvived = Mathf.Max(1, CurrentDayNumber - 1);
                if (IsSpawned)
                {
                    BroadcastQuotaFailedClientRpc(required, totalCash, daysSurvived, QuotasPaidCount, totalEarnings);
                }
                else
                {
                    ShowQuotaFailedFeedbackLocal(required, totalCash, daysSurvived, QuotasPaidCount, totalEarnings);
                }
            }
        }

        [ClientRpc]
        private void BroadcastQuotaPaidClientRpc(int paidAmount, int nextQuotaAmount, int nextCycleIndex)
        {
            ShowQuotaPaidFeedbackLocal(paidAmount, nextQuotaAmount, nextCycleIndex);
        }

        private void ShowQuotaPaidFeedbackLocal(int paidAmount, int nextQuotaAmount, int nextCycleIndex)
        {
            GameHUD hud = GameHUD.EnsureExists();
            hud.ShowToast($"RENT QUOTA PAID! -${paidAmount:N0} · Next Quota #{nextCycleIndex}: ${nextQuotaAmount:N0} (3 Days)", true, 5.5f);
            hud.ShowDialogue(
                "Master Chen · Jade Merchant",
                $"Rent paid on time (-${paidAmount:N0})! The guild raised your next 3-day quota to ${nextQuotaAmount:N0} — invest in better stations and deeper zones!",
                7.0f
            );
            lastQuotaHudHash = int.MinValue;
            PushQuotaToHud();
        }

        [ClientRpc]
        private void BroadcastQuotaFailedClientRpc(int requiredAmount, int hadCash, int daysSurvived, int quotasPaid, int lifetimeEarnings)
        {
            ShowQuotaFailedFeedbackLocal(requiredAmount, hadCash, daysSurvived, quotasPaid, lifetimeEarnings);
        }

        private void ShowQuotaFailedFeedbackLocal(int requiredAmount, int hadCash, int daysSurvived, int quotasPaid, int lifetimeEarnings)
        {
            GameMenuController.Instance?.ShowGameOverScreen(requiredAmount, hadCash, daysSurvived, quotasPaid, lifetimeEarnings);
        }

        private void PushQuotaToHudThrottled(float dt)
        {
            quotaHudTimer += dt;
            if (quotaHudTimer < 0.35f) return;
            quotaHudTimer = 0f;
            PushQuotaToHud();
        }

        private void PushQuotaToHud()
        {
            GameHUD hud = GameHUD.Instance;
            if (hud == null) return;

            if (!IsQuotaEnforced() || IsQuotaFailed)
            {
                if (lastQuotaHudHash != -999)
                {
                    lastQuotaHudHash = -999;
                    hud.SetQuotaBadge(false, "", Color.white);
                }
                return;
            }

            int cycle = CurrentQuotaCycle;
            int quota = CurrentQuotaAmount;
            int dayInCycle = DayInCurrentCycle;
            int localCash = PlayerWallet.LocalInstance != null ? PlayerWallet.LocalInstance.Cash : 0;
            bool affordable = localCash >= quota;
            bool urgent = !affordable && dayInCycle >= DaysPerQuotaCycle;

            int hash = (cycle * 100000) ^ (dayInCycle * 1000) ^ (affordable ? 1 : 0) ^ (urgent ? 2 : 0);
            if (hash == lastQuotaHudHash) return;
            lastQuotaHudHash = hash;

            string label = affordable
                ? $"RENT #{cycle}: ${quota:N0} (READY) · Day {dayInCycle}/{DaysPerQuotaCycle}"
                : $"RENT #{cycle}: ${quota:N0} · Day {dayInCycle}/{DaysPerQuotaCycle}";

            Color accent = affordable
                ? new Color(0.43f, 0.92f, 0.51f, 1f)
                : (urgent ? new Color(0.96f, 0.42f, 0.28f, 1f) : new Color(0.82f, 0.675f, 0.275f, 1f));

            hud.SetQuotaBadge(true, label, accent);
        }

        public void CaptureQuotaSaveData(out int dayNum, out int quotaCycle, out int quotasPaid)
        {
            dayNum = CurrentDayNumber;
            quotaCycle = CurrentQuotaCycle;
            quotasPaid = QuotasPaidCount;
        }

        public void ServerRestoreQuotaState(int dayNum, int quotaCycle, int quotasPaid)
        {
            if (IsSpawned && !IsServer) return;

            localDayNumber = Mathf.Max(1, dayNum);
            localQuotaCycle = Mathf.Max(1, quotaCycle);
            localQuotasPaid = Mathf.Max(0, quotasPaid);
            localQuotaFailed = false;

            if (IsSpawned)
            {
                netDayNumber.Value = localDayNumber;
                netQuotaCycle.Value = localQuotaCycle;
                netQuotasPaid.Value = localQuotasPaid;
                netQuotaFailed.Value = false;
            }

            lastQuotaHudHash = int.MinValue;
            PushQuotaToHud();
        }

        public void AdminAdvanceDay()
        {
            if (IsSpawned && !IsServer) return;
            ServerAdvanceNewDay();
        }

        public void AdminToggleDayNight()
        {
            if (IsSpawned && !IsServer) return;
            ServerToggleDayNight();
        }

        public void AdminTriggerQuotaFailDemo()
        {
            if (IsSpawned && !IsServer) return;
            PlayerWallet[] wallets = FindObjectsByType<PlayerWallet>(FindObjectsSortMode.None);
            for (int i = 0; i < wallets.Length; i++)
            {
                if (wallets[i] != null) wallets[i].ServerSetCash(0);
            }
            ServerEvaluateQuotaDeadline();
        }
    }
}
