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
        [SerializeField] private float scaleCheckRadius = 0.85f;

        [Header("Dedicated Appraisal Scale Animation")]
        [SerializeField] private Transform scaleBeamPivot;
        [SerializeField] private Transform scaleLeftPan;
        [SerializeField] private Transform scaleRightPan;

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
        private const float RESTOCK_DELAY = 45f;

        private readonly HashSet<ProceduralRock> scaleRockBuffer = new();
        private readonly Collider[] scaleOverlapBuffer = new Collider[32];
        private readonly HashSet<ulong> haggledRocksServer = new();
        private readonly HashSet<ulong> haggledRocksClient = new();

        private float scaleAnimPollTimer = 0f;
        private float targetBeamTiltDeg = 0f;
        private float currentBeamTiltDeg = 0f;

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

            UpdateAppraisalScaleVisuals(Time.deltaTime);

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
            haggledRocksServer.Clear();
            haggledRocksClient.Clear();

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

            int progressionTier = GetCurrentMarketProgressionTier();
            int maxCatIndex = progressionTier switch
            {
                0 => Mathf.Min(2, availableBoulders.Length), // Apprentice: starter River / White Salt only
                1 => Mathf.Min(3, availableBoulders.Length), // Cutter: adds Tape / Mountain
                2 => Mathf.Min(4, availableBoulders.Length), // Master: adds Mo-Sha
                _ => availableBoulders.Length
            };

            int catIdx = slotIndex % Mathf.Max(1, maxCatIndex);
            RockData data = availableBoulders[catIdx];
            int price = (boulderPrices != null && catIdx < boulderPrices.Length) ? boulderPrices[catIdx] : 200;
            bool isApprenticeMysterySlot = progressionTier == 0 && slotIndex == displaySlots.Length - 1;
            if (progressionTier == 0)
            {
                price = isApprenticeMysterySlot ? 160 : (slotIndex <= 1 ? 65 : 110);
            }

            int seed = UnityEngine.Random.Range(100000, 999999);
            GameObject rockObj = ProceduralRockGenerator.CreateRockGameObject(data, seed, slot.position);
            rockObj.transform.rotation = slot.rotation;

            if (rockObj.TryGetComponent<ProceduralRock>(out var rock))
            {
                if (isApprenticeMysterySlot)
                {
                    // Mystery tape-wrapped lot gets a +1 rarity nudge so blind gambling has real upside
                    rock.ServerApplyHotspotBonus(raritySteps: 1, extraValueMultiplier: 1.15f, extraModifierLuck: 0.15f, guaranteeModifier: false);
                }

                JadeRarity maxRarity = progressionTier switch
                {
                    0 => isApprenticeMysterySlot ? JadeRarity.IceWhite : JadeRarity.AppleGreen,
                    1 => JadeRarity.Lavender,
                    2 => JadeRarity.ImperialGlass,
                    _ => JadeRarity.CelestialEmerald
                };
                float maxWeight = progressionTier switch
                {
                    0 => isApprenticeMysterySlot ? 5.2f : 4.5f,
                    1 => 7.0f,
                    2 => 9.5f,
                    _ => 13.0f
                };
                rock.ServerClampToProgressionCap(maxRarity, maxWeight);
                if (isApprenticeMysterySlot)
                {
                    // Mystery high-tier candidate is tape-wrapped so players can't free X-ray it on Day 1
                    rock.SetTapeWrapped(true);
                }
                rock.SetMarketDisplay(true, price);
                activeDisplayRocks[slotIndex] = rock;
            }
        }

        private static int GetCurrentMarketProgressionTier()
        {
            var vz = SeekingForJade.Environment.ValleyZoneManager.Instance;
            if (vz != null)
            {
                if (vz.IsZoneUnlocked(SeekingForJade.Environment.ValleyZoneId.OldMineLaoKeng)) return 3;
                if (vz.IsZoneUnlocked(SeekingForJade.Environment.ValleyZoneId.HighlandMountainQuarry)) return 2;
                if (vz.IsZoneUnlocked(SeekingForJade.Environment.ValleyZoneId.HpakantRiverbed)) return 1;
            }
            return 0;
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
                NotifyTutorialTradeClientRpc(false, BuildClientRpcParams(buyerClientId));
            }
            else
            {
                merchantAnimator?.TriggerReaction(TraderAnimReaction.Greet);
                SeekingForJade.Core.TutorialManager.Instance?.NotifyTraderRockBought();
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
            if (rock != null)
            {
                ulong key = GetRockHaggleKey(rock);
                haggledRocksServer.Remove(key);
                haggledRocksClient.Remove(key);
            }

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

        public bool HasHaggledRock(ProceduralRock rock)
        {
            if (rock == null) return false;
            ulong key = GetRockHaggleKey(rock);
            if (!IsSpawned || IsServer)
            {
                return haggledRocksServer.Contains(key) || haggledRocksClient.Contains(key);
            }
            return haggledRocksClient.Contains(key);
        }

        public void GetLiveDisplayRocks(List<ProceduralRock> results)
        {
            results.Clear();
            Vector3 stallRef = transform.position;
            ProceduralRock[] allRocks = UnityEngine.Object.FindObjectsByType<ProceduralRock>();

            for (int i = 0; i < allRocks.Length; i++)
            {
                ProceduralRock rock = allRocks[i];
                if (rock == null || !rock.IsMarketDisplay) continue;
                if (VipAuctionHouse.Instance != null && VipAuctionHouse.Instance.IsAuctionLotRock(rock)) continue;

                Vector3 diff = rock.transform.position - stallRef;
                diff.y = 0f;
                if (diff.sqrMagnitude <= 14.0f)
                {
                    results.Add(rock);
                }
            }

            results.Sort((a, b) =>
            {
                float ax = transform.InverseTransformPoint(a.transform.position).x;
                float bx = transform.InverseTransformPoint(b.transform.position).x;
                return ax.CompareTo(bx);
            });
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void RequestHaggleDisplayRockServerRpc(NetworkObjectReference rockRef, RpcParams rpcParams = default)
        {
            if (!rockRef.TryGet(out NetworkObject rockNetObj)) return;
            if (!rockNetObj.TryGetComponent<ProceduralRock>(out var rock)) return;

            ServerHaggleDisplayRock(rock, rpcParams.Receive.SenderClientId, isNetworked: true);
        }

        public void TryHaggleDisplayRockLocal(ProceduralRock rock)
        {
            if (rock == null) return;

            if (IsSpawned)
            {
                if (rock.TryGetComponent<NetworkObject>(out var netObj) && netObj.IsSpawned)
                {
                    RequestHaggleDisplayRockServerRpc(netObj);
                }
            }
            else
            {
                ServerHaggleDisplayRock(rock, 0, isNetworked: false);
            }
        }

        private void ServerHaggleDisplayRock(ProceduralRock rock, ulong buyerClientId, bool isNetworked)
        {
            if (rock == null || !rock.IsMarketDisplay) return;

            PlayerWallet buyerWallet = isNetworked ? PlayerWallet.GetForClient(buyerClientId) : PlayerWallet.LocalInstance;
            ulong key = GetRockHaggleKey(rock);

            if (haggledRocksServer.Contains(key))
            {
                buyerWallet?.ServerNotifyToast("Master Chen already gave his final price on that boulder!", false);
                return;
            }

            haggledRocksServer.Add(key);
            haggledRocksClient.Add(key);

            PlayerProgression prog = isNetworked ? PlayerProgression.GetForClient(buyerClientId) : PlayerProgression.LocalInstance;
            LapidaryRank rank = prog != null ? prog.Rank : LapidaryRank.Apprentice;

            float successChance;
            int discountPct;
            switch (rank)
            {
                case LapidaryRank.JadeTycoon:
                    successChance = 0.85f;
                    discountPct = 15;
                    break;
                case LapidaryRank.MasterAppraiser:
                    successChance = 0.75f;
                    discountPct = 14;
                    break;
                case LapidaryRank.Cutter:
                    successChance = 0.60f;
                    discountPct = 12;
                    break;
                default:
                    successChance = 0.45f;
                    discountPct = 10;
                    break;
            }

            bool succeeded = UnityEngine.Random.value <= successChance;
            int finalPrice = rock.MarketPrice;

            if (succeeded)
            {
                finalPrice = Mathf.Max(25, Mathf.RoundToInt(rock.MarketPrice * (1f - discountPct / 100f) / 5f) * 5);
                if (finalPrice >= rock.MarketPrice && rock.MarketPrice > 25)
                {
                    finalPrice = Mathf.Max(25, rock.MarketPrice - 5);
                }
                rock.SetMarketDisplay(true, finalPrice);
            }

            if (isNetworked && rock.TryGetComponent<NetworkObject>(out var rockNetObj))
            {
                NotifyHaggleResultClientRpc(rockNetObj, succeeded, finalPrice, discountPct, buyerClientId);
                PlayTraderReactionClientRpc(succeeded ? TraderAnimReaction.Greet : TraderAnimReaction.Appraise);

                string line = succeeded
                    ? $"Alright, for a {PlayerProgression.GetRankTitle(rank)}, I'll trim {discountPct}% off — ${finalPrice:N0} final offer!"
                    : "Haha, good try! That crust hides real value — the ticket price stands!";
                ShowTraderDialogueClientRpc(line, BuildClientRpcParams(buyerClientId));
            }
            else
            {
                merchantAnimator?.TriggerReaction(succeeded ? TraderAnimReaction.Greet : TraderAnimReaction.Appraise);
                if (audioSource != null && coinSound != null && succeeded)
                {
                    audioSource.PlayOneShot(coinSound, 0.55f);
                }
                GameHUD.EnsureExists().ShowToast(
                    succeeded ? $"Bargain accepted (-{discountPct}%): ${finalPrice:N0}!" : "Master Chen declined the discount.",
                    succeeded,
                    3.2f
                );
            }
        }

        private static ulong GetRockHaggleKey(ProceduralRock rock)
        {
            if (rock.TryGetComponent<NetworkObject>(out var netObj) && netObj.IsSpawned)
            {
                return netObj.NetworkObjectId;
            }
            return rock.Seed != 0 ? (ulong)(uint)rock.Seed : (ulong)(uint)rock.GetHashCode();
        }

        [ClientRpc]
        private void NotifyHaggleResultClientRpc(NetworkObjectReference rockRef, bool succeeded, int finalPrice, int discountPct, ulong buyerClientId)
        {
            if (rockRef.TryGet(out NetworkObject rockNetObj) && rockNetObj.TryGetComponent<ProceduralRock>(out var rock))
            {
                haggledRocksClient.Add(GetRockHaggleKey(rock));
            }

            if (NetworkManager.Singleton != null && NetworkManager.Singleton.LocalClientId == buyerClientId)
            {
                if (succeeded && audioSource != null && coinSound != null)
                {
                    audioSource.PlayOneShot(coinSound, 0.55f);
                }
                GameHUD.EnsureExists().ShowToast(
                    succeeded ? $"Bargain accepted (-{discountPct}%): ${finalPrice:N0}!" : "Master Chen stood firm on the price.",
                    succeeded,
                    3.2f
                );
            }
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void RequestSellPlacedSlicesServerRpc(RpcParams rpcParams = default)
        {
            ulong sellerClientId = rpcParams.Receive.SenderClientId;
            PlayerWallet sellerWallet = PlayerWallet.GetForClient(sellerClientId);

            if (TrySellPlacedSlicesInternal(sellerClientId, sellerWallet, out int totalEarnings, out int count, out int smashCount, out int craftedCount, out int flawedCount, out int relicCount, out int masterworkCount, out int rankBonusPct, out bool foundHighTierJade, out string lastRelicName))
            {
                if (IsSpawned)
                {
                    PlayCoinAudioClientRpc();
                    TraderAnimReaction reaction = (relicCount > 0 || foundHighTierJade || masterworkCount > 0 || totalEarnings >= 800)
                        ? TraderAnimReaction.Celebrate
                        : TraderAnimReaction.Appraise;
                    PlayTraderReactionClientRpc(reaction);
                    string rankNote = rankBonusPct > 0 ? $" (+{rankBonusPct}% bonus included)" : "";
                    string methodMsg;
                    if (relicCount > 0)
                    {
                        methodMsg = $"BY THE JADE DEITY! {lastRelicName} appraised at ${totalEarnings:N0}{rankNote}! (Tip: Showcase Relics on your Trophy Pedestal for permanent team auras!)";
                    }
                    else if (flawedCount > 0 && craftedCount == 0 && masterworkCount == 0)
                    {
                        methodMsg = $"Haha! An 'abstract' chisel experiment for ${totalEarnings:N0}{rankNote}! Keep your chisel inside the green zone next time!";
                    }
                    else if (smashCount > 0)
                    {
                        methodMsg = $"Sold {count} piece{(count > 1 ? "s" : "")} for ${totalEarnings:N0}{rankNote}. Shame about the smash cracks — use the saw next time!";
                    }
                    else if (masterworkCount > 0)
                    {
                        methodMsg = $"Grandmaster heirloom artistry! Paid ${totalEarnings:N0} for {count} museum-grade piece{(count > 1 ? "s" : "")}{rankNote}!";
                    }
                    else if (craftedCount > 0)
                    {
                        methodMsg = $"Exquisite craftsmanship! Paid ${totalEarnings:N0} for {count} piece{(count > 1 ? "s" : "")}{rankNote}!";
                    }
                    else
                    {
                        methodMsg = $"Clean work! Paid ${totalEarnings:N0} for {count} precision-cut jade piece{(count > 1 ? "s" : "")}{rankNote}!";
                    }
                    ShowTraderDialogueClientRpc(methodMsg, BuildClientRpcParams(sellerClientId));
                    NotifyTutorialTradeClientRpc(true, BuildClientRpcParams(sellerClientId));
                }
            }
            else
            {
                sellerWallet?.ServerNotifyToast("Place exposed or crafted jade on Master Chen's brass scale first!", false);
            }
        }

        public bool TrySellPlacedSlices(out int totalEarnings, out int count)
        {
            return TrySellPlacedSlicesInternal(0, PlayerWallet.Instance, out totalEarnings, out count, out _, out _, out _, out _, out _, out _, out _, out _);
        }

        private bool TrySellPlacedSlicesInternal(
            ulong sellerClientId,
            PlayerWallet sellerWallet,
            out int totalEarnings,
            out int count,
            out int smashCount,
            out int craftedCount,
            out int flawedCount,
            out int relicCount,
            out int masterworkCount,
            out int rankBonusPct,
            out bool foundHighTierJade,
            out string lastRelicName)
        {
            totalEarnings = 0;
            count = 0;
            smashCount = 0;
            craftedCount = 0;
            flawedCount = 0;
            relicCount = 0;
            masterworkCount = 0;
            rankBonusPct = 0;
            foundHighTierJade = false;
            lastRelicName = "";

            if (IsSpawned && !IsServer) return false;

            CollectScaleRocks(scaleRockBuffer);
            QuestManager.Instance?.ServerEvaluateScaleSale(scaleRockBuffer, sellerClientId);

            PlayerProgression sellerProg = IsSpawned
                ? PlayerProgression.GetForClient(sellerClientId)
                : PlayerProgression.LocalInstance;
            float appraisalMult = sellerProg != null ? sellerProg.GetAppraisalMultiplier() : 1.0f;
            int trophyBonusPct = TrophyShowcaseStation.GetActivePrestigeBonusPercent();
            int relicBonusPct = TrophyShowcaseStation.GetRelicAppraisalBonusPercent();
            bool isNight = SeekingForJade.Environment.DayNightCycleManager.Instance != null &&
                           SeekingForJade.Environment.DayNightCycleManager.Instance.IsNightMarketActive;
            int charmBonusPct = WorkshopUpgradeStation.GetCharmAppraisalBonusPercent(isNight);
            appraisalMult += (trophyBonusPct + relicBonusPct + charmBonusPct) / 100f;

            int rawSubtotal = 0;
            foreach (var rock in scaleRockBuffer)
            {
                if (rock == null) continue;

                JadeCompendiumManager.Instance?.ServerRecordRockDiscovery(rock, true);
                int value = rock.GetEstimatedValue();
                JadeCompendiumManager.Instance?.ServerRecordGalleryMasterpiece(
                    rock,
                    Mathf.Max(1, Mathf.RoundToInt(value * appraisalMult)),
                    isShowcased: false
                );
                rawSubtotal += value;
                count++;
                if (JadeRarityUtility.IsAtLeast(rock.Quality.rarity, JadeRarity.Lavender)) foundHighTierJade = true;
                if (rock.IsDeityRelic)
                {
                    relicCount++;
                    lastRelicName = JadeRelicUtility.GetDisplayName(rock.RelicType);
                }
                else if (rock.Form == CraftedForm.FlawedCarving)
                {
                    flawedCount++;
                }
                else if (rock.Form == CraftedForm.CarvedNecklace ||
                         rock.Form == CraftedForm.CarvedFigurine ||
                         rock.Form == CraftedForm.CarvedCeremonialHat)
                {
                    masterworkCount++;
                    craftedCount++;
                }
                else if (CraftedFormUtility.IsHeirloomJewelry(rock.Form) || rock.Form == CraftedForm.CylindricalCore)
                {
                    craftedCount++;
                }
                if (rock.Method == CutMethod.RoughSmash) smashCount++;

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
                rankBonusPct = (sellerProg != null ? sellerProg.GetAppraisalBonusPercent() : 0) + trophyBonusPct + relicBonusPct + charmBonusPct;
                totalEarnings = Mathf.Max(1, Mathf.RoundToInt(rawSubtotal * appraisalMult));

                sellerWallet?.ServerAddMoney(totalEarnings, $"Sold {count} Jade Piece{(count > 1 ? "s" : "")}");
                sellerProg?.ServerRecordSale(totalEarnings, count, craftedCount);
                JadeCompendiumManager.Instance?.ServerRecordSale(totalEarnings);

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
            int flawedCount = 0;
            int relicCount = 0;
            int polishedCount = 0;

            foreach (var rock in scaleRockBuffer)
            {
                if (rock == null) continue;
                totalVal += rock.GetEstimatedValue();
                if (rock.IsDeityRelic)
                {
                    relicCount++;
                }
                else if (rock.Form == CraftedForm.FlawedCarving)
                {
                    flawedCount++;
                }
                else if (CraftedFormUtility.IsHeirloomJewelry(rock.Form) || rock.Form == CraftedForm.CylindricalCore)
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

            int count = sawCount + smashCount + craftedCount + flawedCount + relicCount;
            if (count > 0)
            {
                PlayerProgression localProg = PlayerProgression.LocalInstance;
                float appraisalMult = localProg != null ? localProg.GetAppraisalMultiplier() : 1.0f;
                int bonusPct = localProg != null ? localProg.GetAppraisalBonusPercent() : 0;
                int trophyBonusPct = TrophyShowcaseStation.GetActivePrestigeBonusPercent();
                int relicBonusPct = TrophyShowcaseStation.GetRelicAppraisalBonusPercent();
                bool isNight = SeekingForJade.Environment.DayNightCycleManager.Instance != null &&
                               SeekingForJade.Environment.DayNightCycleManager.Instance.IsNightMarketActive;
                int charmBonusPct = WorkshopUpgradeStation.GetCharmAppraisalBonusPercent(isNight);
                appraisalMult += (trophyBonusPct + relicBonusPct + charmBonusPct) / 100f;
                int finalEstimate = Mathf.Max(1, Mathf.RoundToInt(totalVal * appraisalMult));

                string breakdown;
                if (relicCount > 0)
                {
                    breakdown = $" ({relicCount} DEITY RELIC!)";
                }
                else if (craftedCount > 0)
                {
                    breakdown = $" ({craftedCount} Crafted Jewelry/Core)";
                }
                else if (flawedCount > 0 && sawCount == 0 && smashCount == 0)
                {
                    breakdown = $" ({flawedCount} Flawed Carving)";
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

                if (trophyBonusPct > 0)
                {
                    breakdown += $" [+{trophyBonusPct}% Trophy]";
                }

                if (relicBonusPct > 0)
                {
                    breakdown += $" [+{relicBonusPct}% Dragon Seal]";
                }

                if (charmBonusPct > 0)
                {
                    breakdown += $" [+{charmBonusPct}% Charms]";
                }

                return $"[E] Sell {count} Jade Piece{(count > 1 ? "s" : "")}{breakdown} for ${finalEstimate:N0}";
            }

            return "Scale Empty: Place Sliced, Windowed, or Crafted Jade here to sell";
        }

        public void PlaceCarriedRockOnScaleLocal(PlayerInteraction player)
        {
            if (player == null || !player.IsCarryingRock) return;

            if (IsSpawned)
            {
                RequestPlaceCarriedRockOnScaleServerRpc();
            }
            else if (player.ServerConsumeCarriedRock(out ProceduralRock rock) && rock != null)
            {
                if (!rock.HasExposedJade)
                {
                    player.PickUpPurchasedOffline(rock);
                    GameHUD.EnsureExists().ShowToast("Slice, drill, or grind a Kai Chuang window before weighing!", false, 3.2f);
                    return;
                }
                PositionRockOnScaleTray(rock);
                if (audioSource != null && coinSound != null) audioSource.PlayOneShot(coinSound, 0.35f);
            }
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void RequestPlaceCarriedRockOnScaleServerRpc(RpcParams rpcParams = default)
        {
            ulong senderId = rpcParams.Receive.SenderClientId;
            PlayerInteraction interaction = GetPlayerInteractionForClient(senderId);
            if (interaction == null) return;

            Vector3 refPos = scaleZone != null ? scaleZone.position : transform.position;
            if (Vector3.Distance(interaction.transform.position, refPos) > 5.5f) return;

            if (!interaction.ServerConsumeCarriedRock(out ProceduralRock rock) || rock == null) return;

            if (!rock.HasExposedJade)
            {
                if (rock.TryGetComponent<NetworkObject>(out var netObj) && netObj.IsSpawned)
                {
                    interaction.ServerGiveRockToPlayer(netObj);
                }
                PlayerWallet.GetForClient(senderId)?.ServerNotifyToast("Slice, drill, or grind a Kai Chuang window before weighing!", false);
                return;
            }

            PositionRockOnScaleTray(rock);
            NotifyScalePlacedClientRpc();
        }

        [ClientRpc]
        private void NotifyScalePlacedClientRpc()
        {
            if (audioSource != null && coinSound != null)
            {
                audioSource.PlayOneShot(coinSound, 0.35f);
            }
            scaleAnimPollTimer = 0f;
        }

        private void PositionRockOnScaleTray(ProceduralRock rock)
        {
            if (rock == null) return;
            Vector3 trayCenter = scaleZone != null ? scaleZone.position : transform.position + Vector3.up * 0.9f;
            Vector2 jitter = UnityEngine.Random.insideUnitCircle * 0.12f;
            rock.transform.position = trayCenter + new Vector3(jitter.x, 0.18f, jitter.y);

            if (rock.TryGetComponent<Rigidbody>(out var rb))
            {
                rb.isKinematic = false;
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
            if (rock.TryGetComponent<RockImpactBreaker>(out var breaker))
            {
                breaker.ResetBreaker();
            }
        }

        private void UpdateAppraisalScaleVisuals(float dt)
        {
            if (scaleBeamPivot == null) return;

            scaleAnimPollTimer -= dt;
            if (scaleAnimPollTimer <= 0f)
            {
                scaleAnimPollTimer = 0.20f;
                CollectScaleRocks(scaleRockBuffer);
                float totalWeight = 0f;
                foreach (var rock in scaleRockBuffer)
                {
                    if (rock != null) totalWeight += rock.WeightKg;
                }
                targetBeamTiltDeg = scaleRockBuffer.Count > 0
                    ? Mathf.Clamp(4.5f + totalWeight * 1.4f, 5.5f, 16.0f)
                    : 0f;
            }

            if (Mathf.Abs(currentBeamTiltDeg - targetBeamTiltDeg) > 0.02f)
            {
                currentBeamTiltDeg = Mathf.Lerp(currentBeamTiltDeg, targetBeamTiltDeg, dt * 7.0f);
                scaleBeamPivot.localRotation = Quaternion.Euler(0f, 0f, currentBeamTiltDeg);
                if (scaleLeftPan != null) scaleLeftPan.localRotation = Quaternion.Euler(0f, 0f, -currentBeamTiltDeg);
                if (scaleRightPan != null) scaleRightPan.localRotation = Quaternion.Euler(0f, 0f, -currentBeamTiltDeg);
            }
        }

        private void CollectScaleRocks(HashSet<ProceduralRock> results)
        {
            results.Clear();
            Vector3 center = scaleZone != null ? scaleZone.position : transform.position;
            int hitCount = Physics.OverlapSphereNonAlloc(center, scaleCheckRadius, scaleOverlapBuffer);

            for (int i = 0; i < hitCount; i++)
            {
                Collider col = scaleOverlapBuffer[i];
                if (col == null) continue;
                ProceduralRock rock = col.GetComponentInParent<ProceduralRock>();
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
            "\"Look at any stone on my table and press [E] to inspect it up close, [H] to haggle, or [B] to buy. Place cut slabs on my scale to cash out!\"",
            "\"Press [R] on the Carving Lathe to cycle all 6 master blueprints — Figurines and Ceremonial Hats pay fortunes, but rush below 40% quality and you'll chip a Flawed Carving!\"",
            "\"If you ever unearth a mythic Relic of the Jade Deity, think twice before selling: mounting one on your Trophy Pedestal blesses the whole co-op team!\""
        };

        public string GetGreetingPrompt()
        {
            return $"Master Chen: [E] Browse Shop  |  [R] Talk / Advice  |  [B] Quick Buy (${GetFirstAvailablePrice()})";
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

        [ClientRpc]
        private void NotifyTutorialTradeClientRpc(bool isSale, ClientRpcParams rpcParams = default)
        {
            if (isSale)
            {
                SeekingForJade.Core.TutorialManager.Instance?.NotifyJadeSold();
            }
            else
            {
                SeekingForJade.Core.TutorialManager.Instance?.NotifyTraderRockBought();
            }
        }
    }
}
