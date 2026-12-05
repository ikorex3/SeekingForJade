using System.Collections.Generic;
using SeekingForJade.Jade;
using SeekingForJade.Player;
using SeekingForJade.UI;
using Unity.Netcode;
using UnityEngine;

namespace SeekingForJade.Economy
{
    [RequireComponent(typeof(NetworkObject))]
    public class JadeTraderNPC : NetworkBehaviour
    {
        [Header("Trader Identity")]
        [SerializeField] private string traderName = "Master Chen (Jade Merchant)";

        [Header("Scale & Sell Zone")]
        [SerializeField] private Transform scaleZone;
        [SerializeField] private float scaleCheckRadius = 1.2f;

        [Header("Shop Catalog & Display Table")]
        [SerializeField] private RockData[] availableBoulders;
        [SerializeField] private int[] boulderPrices;
        [SerializeField] private Transform[] displaySlots;
        [SerializeField] private Transform purchaseSpawnPoint;

        [Header("Audio & Animation")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip coinSound;
        [SerializeField] private MasterChenAnimator merchantAnimator;

        private ProceduralRock[] activeDisplayRocks;
        private float[] restockTimers;
        private const float RESTOCK_DELAY = 12f;

        private readonly HashSet<ProceduralRock> scaleRockBuffer = new();

        public string TraderName => traderName;

        private void Awake()
        {
            if (audioSource == null)
            {
                audioSource = GetComponent<AudioSource>();
            }
            if (audioSource != null)
            {
                audioSource.spatialBlend = 1.0f;
                audioSource.playOnAwake = false;
            }

            if (merchantAnimator == null)
            {
                merchantAnimator = GetComponentInChildren<MasterChenAnimator>(true);
            }
        }

        private void Start()
        {
            // Offline / non-networked testing fallback only
            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsListening)
            {
                InitializeDisplayTable();
            }
        }

        public override void OnNetworkSpawn()
        {
            if (IsServer)
            {
                InitializeDisplayTable();
            }
        }

        private void Update()
        {
            if (adviceDisplayTimer > 0f)
            {
                adviceDisplayTimer -= Time.deltaTime;
            }

            // Only server (or offline host) manages display restock timers
            if (IsSpawned && !IsServer) return;
            if (displaySlots == null || displaySlots.Length == 0 || activeDisplayRocks == null) return;

            for (int i = 0; i < displaySlots.Length; i++)
            {
                if (activeDisplayRocks[i] == null || !activeDisplayRocks[i].IsMarketDisplay)
                {
                    activeDisplayRocks[i] = null;
                    restockTimers[i] -= Time.deltaTime;
                    if (restockTimers[i] <= 0f)
                    {
                        RestockSlot(i);
                    }
                }
            }
        }

        public void InitializeDisplayTable()
        {
            if (displaySlots == null || displaySlots.Length == 0) return;

            if (activeDisplayRocks != null)
            {
                for (int i = 0; i < activeDisplayRocks.Length; i++)
                {
                    if (activeDisplayRocks[i] != null)
                    {
                        if (activeDisplayRocks[i].TryGetComponent<NetworkObject>(out var netObj) && netObj.IsSpawned)
                        {
                            netObj.Despawn(true);
                        }
                        else
                        {
                            Destroy(activeDisplayRocks[i].gameObject);
                        }
                    }
                }
            }

            activeDisplayRocks = new ProceduralRock[displaySlots.Length];
            restockTimers = new float[displaySlots.Length];

            for (int i = 0; i < displaySlots.Length; i++)
            {
                RestockSlot(i);
            }
        }

        private void RestockSlot(int slotIndex)
        {
            if (IsSpawned && !IsServer) return;
            if (displaySlots == null || slotIndex < 0 || slotIndex >= displaySlots.Length) return;
            if (availableBoulders == null || availableBoulders.Length == 0) return;

            Transform slot = displaySlots[slotIndex];
            if (slot == null) return;

            int catIdx = slotIndex % availableBoulders.Length;
            RockData data = availableBoulders[catIdx];
            int price = (boulderPrices != null && catIdx < boulderPrices.Length) ? boulderPrices[catIdx] : 200;

            int seed = UnityEngine.Random.Range(100000, 999999);
            GameObject rockObj = ProceduralRockGenerator.CreateRockGameObject(data, seed, slot.position);
            rockObj.transform.rotation = slot.rotation;

            if (rockObj.TryGetComponent<ProceduralRock>(out var rock))
            {
                rock.SetMarketDisplay(true, price);
                activeDisplayRocks[slotIndex] = rock;
            }
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void RequestBuyDisplayRockServerRpc(NetworkObjectReference rockRef, RpcParams rpcParams = default)
        {
            if (!rockRef.TryGet(out NetworkObject rockNetObj)) return;
            if (!rockNetObj.TryGetComponent<ProceduralRock>(out var rock)) return;

            ServerBuyDisplayRock(rock, rpcParams.Receive.SenderClientId);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void RequestBuyFirstAvailableServerRpc(RpcParams rpcParams = default)
        {
            if (activeDisplayRocks == null) return;

            for (int i = 0; i < activeDisplayRocks.Length; i++)
            {
                if (activeDisplayRocks[i] != null && activeDisplayRocks[i].IsMarketDisplay)
                {
                    ServerBuyDisplayRock(activeDisplayRocks[i], rpcParams.Receive.SenderClientId);
                    return;
                }
            }

            PlayerWallet buyerWallet = PlayerWallet.GetForClient(rpcParams.Receive.SenderClientId);
            buyerWallet?.ServerNotifyToast("All display slots are restocking — wait a moment!", false);
        }

        private bool ServerBuyDisplayRock(ProceduralRock rock, ulong buyerClientId)
        {
            if (rock == null || !rock.IsMarketDisplay) return false;

            PlayerWallet buyerWallet = PlayerWallet.GetForClient(buyerClientId);
            PlayerInteraction buyerInteraction = GetPlayerInteractionForClient(buyerClientId);

            if (buyerInteraction != null && buyerInteraction.IsCarryingRock)
            {
                buyerWallet?.ServerNotifyToast("Drop or clamp your current rock first!", false);
                return false;
            }

            int price = rock.MarketPrice;
            string stoneName = rock.Data != null ? rock.Data.rockName : "Rough Boulder";

            if (buyerWallet == null || !buyerWallet.ServerTrySpendMoney(price, stoneName))
            {
                buyerWallet?.ServerNotifyToast($"Need ${price:N0} for {stoneName}!", false);
                return false;
            }

            ClearDisplaySlotForRock(rock);
            rock.PurchaseFromMarket();

            if (buyerInteraction != null && rock.TryGetComponent<NetworkObject>(out var rockNetObj))
            {
                buyerInteraction.ServerGiveRockToPlayer(rockNetObj);
            }

            if (IsSpawned)
            {
                PlayCoinAudioClientRpc();
                PlayTraderReactionClientRpc(TraderAnimReaction.Greet);
                ShowTraderDialogueClientRpc(
                    $"Good eye! That {stoneName} is yours for ${price:N0}. Take it to the saw or inspect it closely!",
                    BuildClientRpcParams(buyerClientId)
                );
            }
            else
            {
                merchantAnimator?.TriggerReaction(TraderAnimReaction.Greet);
            }

            return true;
        }

        public bool TryBuyDisplayRock(ProceduralRock rock)
        {
            if (rock == null || !rock.IsMarketDisplay) return false;

            int price = rock.MarketPrice;
            string stoneName = rock.Data != null ? rock.Data.rockName : "Rough Boulder";

            if (PlayerWallet.Instance == null || !PlayerWallet.Instance.TrySpendMoney(price, stoneName))
            {
                PlayerWallet.Instance?.ServerNotifyToast($"Need ${price:N0} for {stoneName}!", false);
                return false;
            }

            ClearDisplaySlotForRock(rock);
            rock.PurchaseFromMarket();

            if (audioSource != null && coinSound != null)
            {
                audioSource.PlayOneShot(coinSound);
            }

            return true;
        }

        private void ClearDisplaySlotForRock(ProceduralRock rock)
        {
            if (activeDisplayRocks == null) return;
            for (int i = 0; i < activeDisplayRocks.Length; i++)
            {
                if (activeDisplayRocks[i] == rock)
                {
                    activeDisplayRocks[i] = null;
                    restockTimers[i] = RESTOCK_DELAY;
                    break;
                }
            }
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void RequestSellPlacedSlicesServerRpc(RpcParams rpcParams = default)
        {
            ulong sellerClientId = rpcParams.Receive.SenderClientId;
            PlayerWallet sellerWallet = PlayerWallet.GetForClient(sellerClientId);

            if (TrySellPlacedSlicesInternal(sellerClientId, sellerWallet, out int totalEarnings, out int count, out int smashCount, out int craftedCount, out int rankBonusPct, out bool foundHighTierJade))
            {
                if (IsSpawned)
                {
                    PlayCoinAudioClientRpc();
                    TraderAnimReaction reaction = (foundHighTierJade || totalEarnings >= 800)
                        ? TraderAnimReaction.Celebrate
                        : TraderAnimReaction.Appraise;
                    PlayTraderReactionClientRpc(reaction);
                    string rankNote = rankBonusPct > 0 ? $" (+{rankBonusPct}% rank bonus included)" : "";
                    string methodMsg = smashCount > 0
                        ? $"Sold {count} piece{(count > 1 ? "s" : "")} for ${totalEarnings:N0}{rankNote}. Shame about the smash cracks — use the saw next time!"
                        : (craftedCount > 0
                            ? $"Exquisite craftsmanship! Paid ${totalEarnings:N0} for {count} piece{(count > 1 ? "s" : "")}{rankNote}!"
                            : $"Clean work! Paid ${totalEarnings:N0} for {count} precision-cut jade piece{(count > 1 ? "s" : "")}{rankNote}!");
                    ShowTraderDialogueClientRpc(methodMsg, BuildClientRpcParams(sellerClientId));
                }
            }
            else
            {
                sellerWallet?.ServerNotifyToast("Place exposed or crafted jade on Master Chen's brass scale first!", false);
            }
        }

        public bool TrySellPlacedSlices(out int totalEarnings, out int count)
        {
            return TrySellPlacedSlicesInternal(0, PlayerWallet.Instance, out totalEarnings, out count, out _, out _, out _, out _);
        }

        private bool TrySellPlacedSlicesInternal(ulong sellerClientId, PlayerWallet sellerWallet, out int totalEarnings, out int count, out int smashCount, out int craftedCount, out int rankBonusPct, out bool foundHighTierJade)
        {
            totalEarnings = 0;
            count = 0;
            smashCount = 0;
            craftedCount = 0;
            rankBonusPct = 0;
            foundHighTierJade = false;

            if (IsSpawned && !IsServer) return false;

            CollectScaleRocks(scaleRockBuffer);

            int rawSubtotal = 0;
            foreach (var rock in scaleRockBuffer)
            {
                if (rock == null) continue;

                int value = rock.GetEstimatedValue();
                rawSubtotal += value;
                count++;
                if (rock.Quality.rarity >= JadeRarity.Lavender) foundHighTierJade = true;
                if (rock.Method == CutMethod.RoughSmash) smashCount++;
                if (rock.Form == CraftedForm.CylindricalCore ||
                    rock.Form == CraftedForm.CarvedPendant ||
                    rock.Form == CraftedForm.CarvedBangle)
                {
                    craftedCount++;
                }

                if (rock.TryGetComponent<NetworkObject>(out var netObj) && netObj.IsSpawned)
                {
                    netObj.Despawn(true);
                }
                else
                {
                    Destroy(rock.gameObject);
                }
            }

            if (rawSubtotal > 0)
            {
                PlayerProgression sellerProg = IsSpawned
                    ? PlayerProgression.GetForClient(sellerClientId)
                    : PlayerProgression.LocalInstance;

                float appraisalMult = sellerProg != null ? sellerProg.GetAppraisalMultiplier() : 1.0f;
                rankBonusPct = sellerProg != null ? sellerProg.GetAppraisalBonusPercent() : 0;
                totalEarnings = Mathf.Max(1, Mathf.RoundToInt(rawSubtotal * appraisalMult));

                sellerWallet?.ServerAddMoney(totalEarnings, $"Sold {count} Jade Piece{(count > 1 ? "s" : "")}");
                sellerProg?.ServerRecordSale(totalEarnings, count, craftedCount);

                if (!IsSpawned && audioSource != null && coinSound != null)
                {
                    audioSource.PlayOneShot(coinSound);
                    merchantAnimator?.TriggerReaction((foundHighTierJade || totalEarnings >= 800)
                        ? TraderAnimReaction.Celebrate
                        : TraderAnimReaction.Appraise);
                }
                return true;
            }

            return false;
        }

        public string GetAppraisalPrompt()
        {
            CollectScaleRocks(scaleRockBuffer);

            int totalVal = 0;
            int sawCount = 0;
            int smashCount = 0;
            int craftedCount = 0;
            int polishedCount = 0;

            foreach (var rock in scaleRockBuffer)
            {
                if (rock == null) continue;
                totalVal += rock.GetEstimatedValue();
                if (rock.Form == CraftedForm.CylindricalCore ||
                    rock.Form == CraftedForm.CarvedPendant ||
                    rock.Form == CraftedForm.CarvedBangle)
                {
                    craftedCount++;
                }
                else if (rock.Method == CutMethod.RoughSmash)
                {
                    smashCount++;
                }
                else
                {
                    sawCount++;
                }

                if (rock.PolishLevel >= 0.95f) polishedCount++;
            }

            int count = sawCount + smashCount + craftedCount;
            if (count > 0)
            {
                PlayerProgression localProg = PlayerProgression.LocalInstance;
                float appraisalMult = localProg != null ? localProg.GetAppraisalMultiplier() : 1.0f;
                int bonusPct = localProg != null ? localProg.GetAppraisalBonusPercent() : 0;
                int finalEstimate = Mathf.Max(1, Mathf.RoundToInt(totalVal * appraisalMult));

                string breakdown = "";
                if (craftedCount > 0)
                {
                    breakdown = $" ({craftedCount} Crafted Jewelry/Core)";
                }
                else if (sawCount > 0 && smashCount > 0)
                {
                    breakdown = $" ({sawCount} Clean Saw / {smashCount} Smashed)";
                }
                else if (smashCount > 0)
                {
                    breakdown = " (Rough Smashed: -60% Value Penalty!)";
                }
                else
                {
                    breakdown = " (Exposed / Precision Cut)";
                }

                if (polishedCount > 0)
                {
                    breakdown += " [Mirror Polished +35%]";
                }

                if (bonusPct > 0)
                {
                    breakdown += $" [+{bonusPct}% Rank]";
                }

                return $"[E] Sell {count} Jade Piece{(count > 1 ? "s" : "")}{breakdown} for ${finalEstimate:N0}";
            }

            return "Scale Empty: Place Sliced, Windowed, or Crafted Jade here to sell";
        }

        private void CollectScaleRocks(HashSet<ProceduralRock> results)
        {
            results.Clear();
            Vector3 center = scaleZone != null ? scaleZone.position : transform.position;
            Collider[] hits = Physics.OverlapSphere(center, scaleCheckRadius);

            for (int i = 0; i < hits.Length; i++)
            {
                ProceduralRock rock = hits[i].GetComponentInParent<ProceduralRock>();
                if (rock != null && !rock.IsMarketDisplay && rock.HasExposedJade)
                {
                    results.Add(rock);
                }
            }
        }

        // --- Master Chen Dialogue & Guidance ---
        private int dialogueIndex = 0;
        private string activeAdvice = "";
        private float adviceDisplayTimer = 0f;

        private static readonly string[] MerchantWisdom = new string[]
        {
            "\"One knife poor, one knife rich! Shine your torch [F] on that White Salt boulder to check the water level!\"",
            "\"Beware the yellow tape, traveler! Shrewd sellers wrap cracked stones in tape to blind your flashlight. High risk, high reward!\"",
            "\"Never smash a fine stone on the ground! Crude breaks lose 60% of their value in shattered cracks. Use the workshop saw!\"",
            "\"Mo-Sha black stones look dark as coal outside, but inside hides glassy emperor green. Inspect closely!\"",
            "\"Look at any stone on my table and press [E] or [B] to buy it. Place cut slabs on my scale to cash out!\""
        };

        public string GetGreetingPrompt()
        {
            return $"Master Chen: [E] Talk / Advice  |  [B] Quick Buy (${GetFirstAvailablePrice()})  |  [F] Torch Stones";
        }

        public string SpeakNextAdvice()
        {
            activeAdvice = MerchantWisdom[dialogueIndex % MerchantWisdom.Length];
            dialogueIndex++;
            adviceDisplayTimer = 6.0f;
            Debug.Log($"<color=yellow>[Master Chen]</color> {activeAdvice}");
            return activeAdvice;
        }

        public int GetFirstAvailablePrice()
        {
            if (activeDisplayRocks != null)
            {
                for (int i = 0; i < activeDisplayRocks.Length; i++)
                {
                    if (activeDisplayRocks[i] != null && activeDisplayRocks[i].IsMarketDisplay)
                    {
                        return activeDisplayRocks[i].MarketPrice;
                    }
                }
            }

            return (boulderPrices != null && boulderPrices.Length > 0) ? boulderPrices[0] : 150;
        }

        public bool TryBuyFirstAvailable(out ProceduralRock boughtRock)
        {
            boughtRock = null;
            if (activeDisplayRocks == null) return false;

            for (int i = 0; i < activeDisplayRocks.Length; i++)
            {
                if (activeDisplayRocks[i] != null)
                {
                    boughtRock = activeDisplayRocks[i];
                    return TryBuyDisplayRock(boughtRock);
                }
            }
            return false;
        }

        private static PlayerInteraction GetPlayerInteractionForClient(ulong clientId)
        {
            if (NetworkManager.Singleton == null || NetworkManager.Singleton.ConnectedClients == null)
                return null;

            if (NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out var client) &&
                client.PlayerObject != null &&
                client.PlayerObject.TryGetComponent<PlayerInteraction>(out var interaction))
            {
                return interaction;
            }
            return null;
        }

        private static ClientRpcParams BuildClientRpcParams(ulong clientId)
        {
            return new ClientRpcParams
            {
                Send = new ClientRpcSendParams
                {
                    TargetClientIds = new[] { clientId }
                }
            };
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void RequestGreetReactionServerRpc()
        {
            PlayTraderReactionClientRpc(TraderAnimReaction.Greet);
        }

        public void TriggerGreetReactionLocal()
        {
            merchantAnimator?.TriggerReaction(TraderAnimReaction.Greet);
        }

        [ClientRpc]
        private void PlayCoinAudioClientRpc()
        {
            if (audioSource != null && coinSound != null)
            {
                audioSource.PlayOneShot(coinSound);
            }
        }

        [ClientRpc]
        private void PlayTraderReactionClientRpc(TraderAnimReaction reaction)
        {
            merchantAnimator?.TriggerReaction(reaction);
        }

        [ClientRpc]
        private void ShowTraderDialogueClientRpc(string message, ClientRpcParams rpcParams = default)
        {
            GameHUD.EnsureExists().ShowDialogue("Master Chen · Jade Merchant", message, 6.5f);
        }
    }
}
