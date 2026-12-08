using System.Collections.Generic;
using SeekingForJade.Economy;
using SeekingForJade.Jade;
using SeekingForJade.Tools;
using SeekingForJade.UI;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SeekingForJade.Player
{
    public enum ShopFocusMode
    {
        None = 0,
        TraderStall = 1,
        UpgradeBench = 2,
        CuriositiesStall = 3
    }

    public class ShopCameraController : MonoBehaviour
    {
        public static ShopCameraController LocalInstance { get; private set; }
        public static bool IsInShopFocus => LocalInstance != null && LocalInstance.mode != ShopFocusMode.None;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            LocalInstance = null;
        }

        [Header("Framing Offsets")]
        [SerializeField] private float traderFocusDistance = 0.82f;
        [SerializeField] private float traderFocusHeight = 0.36f;
        [SerializeField] private float upgradeFocusDistance = 0.90f;
        [SerializeField] private float upgradeFocusHeight = 0.28f;
        [SerializeField] private float curiositiesFocusDistance = 0.88f;
        [SerializeField] private float curiositiesFocusHeight = 0.28f;
        [SerializeField] private float cameraBlendSpeed = 10f;
        [SerializeField] private float boulderRotateSpeed = 0.42f;

        private NetworkObject ownerNetObj;
        private PlayerVisuals playerVisuals;
        private PlayerToysController toysController;
        private InspectionFlashlight flashlight;
        private Transform playerCamera;
        private GameObject fpHands;

        private Vector3 savedCamLocalPos;
        private Quaternion savedCamLocalRot;
        private bool cameraSaved;

        private ShopFocusMode mode = ShopFocusMode.None;
        private JadeTraderNPC activeTrader;
        private WorkshopUpgradeStation activeBench;
        private CuriositiesShop activeCuriosities;
        private readonly List<ProceduralRock> displayRocks = new();
        private int activeRockIndex = -1;
        private ProceduralRock focusedRock;
        private Quaternion focusedRockBaseRot = Quaternion.identity;
        private bool hasSavedRockRot;
        private Vector3 customerApproachDir = Vector3.back;

        // Dirty-check HUD cache & focus entry input-bleed guards
        private int lastHudHash;
        private int enteredFocusFrame = -1;
        private float enteredFocusTime = -10f;

        public ShopFocusMode Mode => mode;
        public ProceduralRock FocusedRock => mode == ShopFocusMode.TraderStall ? focusedRock : null;

        private bool IsLocalOwner => ownerNetObj == null || !ownerNetObj.IsSpawned || ownerNetObj.IsOwner;

        private void Awake()
        {
            ownerNetObj = GetComponent<NetworkObject>();
            playerVisuals = GetComponent<PlayerVisuals>();
            TryGetComponent(out toysController);
            Camera cam = GetComponentInChildren<Camera>(true);
            if (cam != null)
            {
                playerCamera = cam.transform;
                flashlight = cam.GetComponentInChildren<InspectionFlashlight>(true);
            }
            if (playerVisuals != null)
            {
                fpHands = playerVisuals.FirstPersonHands;
            }

            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsListening)
            {
                if (LocalInstance == null) LocalInstance = this;
            }
        }

        private void Start()
        {
            if (IsLocalOwner)
            {
                LocalInstance = this;
                if (playerVisuals != null && fpHands == null)
                {
                    fpHands = playerVisuals.FirstPersonHands;
                }
            }
        }

        private void OnDestroy()
        {
            if (mode != ShopFocusMode.None)
            {
                ExitShopFocus(restoreImmediate: true);
            }
            if (LocalInstance == this)
            {
                LocalInstance = null;
            }
        }

        public void EnterTraderFocus(JadeTraderNPC trader, ProceduralRock initialRock)
        {
            if (!IsLocalOwner || trader == null) return;

            trader.GetLiveDisplayRocks(displayRocks);
            if (displayRocks.Count == 0)
            {
                GameHUD.EnsureExists().ShowToast("All display slots are currently empty.", false);
                return;
            }

            PrepareCameraForFocus();
            activeTrader = trader;
            activeBench = null;
            mode = ShopFocusMode.TraderStall;
            enteredFocusFrame = Time.frameCount;
            enteredFocusTime = Time.unscaledTime;

            Vector3 customerNormal = -trader.transform.forward;
            customerNormal.y = 0f;
            customerNormal = customerNormal.sqrMagnitude > 0.01f ? customerNormal.normalized : Vector3.back;

            Vector3 pivot = initialRock != null ? initialRock.transform.position : trader.transform.position;
            Vector3 flatApproach = transform.position - pivot;
            flatApproach.y = 0f;

            // Clamp camera approach to the courtyard customer arc so adjacent stall boulders or scale trays never block the lens.
            if (flatApproach.sqrMagnitude < 0.04f || Vector3.Dot(flatApproach.normalized, customerNormal) < 0.35f)
            {
                customerApproachDir = customerNormal;
            }
            else
            {
                customerApproachDir = Vector3.RotateTowards(customerNormal, flatApproach.normalized, 24f * Mathf.Deg2Rad, 0f).normalized;
            }

            int startIdx = initialRock != null ? displayRocks.IndexOf(initialRock) : 0;
            if (startIdx < 0) startIdx = 0;

            SetFocusedRockIndex(startIdx);
            lastHudHash = 0;
            PushFocusHud();
        }

        public void EnterUpgradeBenchFocus(WorkshopUpgradeStation bench)
        {
            if (!IsLocalOwner || bench == null) return;

            PrepareCameraForFocus();
            activeBench = bench;
            activeTrader = null;
            activeCuriosities = null;
            focusedRock = null;
            hasSavedRockRot = false;
            mode = ShopFocusMode.UpgradeBench;
            enteredFocusFrame = Time.frameCount;
            enteredFocusTime = Time.unscaledTime;

            Vector3 flatApproach = transform.position - bench.transform.position;
            flatApproach.y = 0f;
            customerApproachDir = flatApproach.sqrMagnitude > 0.04f ? flatApproach.normalized : -bench.transform.forward;

            lastHudHash = 0;
            PushFocusHud();
        }

        public void EnterCuriositiesFocus(CuriositiesShop shop)
        {
            if (!IsLocalOwner || shop == null) return;

            PrepareCameraForFocus();
            activeCuriosities = shop;
            activeTrader = null;
            activeBench = null;
            focusedRock = null;
            hasSavedRockRot = false;
            mode = ShopFocusMode.CuriositiesStall;
            enteredFocusFrame = Time.frameCount;
            enteredFocusTime = Time.unscaledTime;

            Vector3 customerNormal = -shop.transform.forward;
            customerNormal.y = 0f;
            customerNormal = customerNormal.sqrMagnitude > 0.01f ? customerNormal.normalized : Vector3.back;

            Vector3 flatApproach = transform.position - shop.transform.position;
            flatApproach.y = 0f;
            if (flatApproach.sqrMagnitude < 0.04f || Vector3.Dot(flatApproach.normalized, customerNormal) < 0.35f)
            {
                customerApproachDir = customerNormal;
            }
            else
            {
                customerApproachDir = Vector3.RotateTowards(customerNormal, flatApproach.normalized, 24f * Mathf.Deg2Rad, 0f).normalized;
            }

            lastHudHash = 0;
            PushFocusHud();
        }

        public void ExitShopFocus(bool restoreImmediate = false)
        {
            RestoreFocusedRockRotation();
            mode = ShopFocusMode.None;
            activeTrader = null;
            activeBench = null;
            activeCuriosities = null;
            focusedRock = null;
            activeRockIndex = -1;
            displayRocks.Clear();
            lastHudHash = 0;

            if (cameraSaved && playerCamera != null)
            {
                playerCamera.localPosition = savedCamLocalPos;
                playerCamera.localRotation = savedCamLocalRot;
            }
            cameraSaved = false;

            if (fpHands != null)
            {
                fpHands.SetActive(true);
            }

            GameHUD.Instance?.SetShopFocusBar(false, null, null, null);
        }

        private void PrepareCameraForFocus()
        {
            if (mode == ShopFocusMode.None && playerCamera != null)
            {
                savedCamLocalPos = playerCamera.localPosition;
                savedCamLocalRot = playerCamera.localRotation;
                cameraSaved = true;
            }

            if (fpHands == null && playerVisuals != null)
            {
                fpHands = playerVisuals.FirstPersonHands;
            }
            if (fpHands != null)
            {
                fpHands.SetActive(false);
            }
        }

        private void Update()
        {
            if (!IsLocalOwner || mode == ShopFocusMode.None) return;

            if (GameMenuController.IsGameplayBlocked)
            {
                ExitShopFocus(restoreImmediate: true);
                return;
            }

            if (Time.frameCount == enteredFocusFrame)
            {
                PushFocusHud();
                return;
            }

            if (mode == ShopFocusMode.TraderStall)
            {
                HandleTraderFocusInput();
            }
            else if (mode == ShopFocusMode.UpgradeBench)
            {
                HandleUpgradeBenchFocusInput();
            }
            else if (mode == ShopFocusMode.CuriositiesStall)
            {
                HandleCuriositiesFocusInput();
            }

            PushFocusHud();
        }

        private void LateUpdate()
        {
            if (!IsLocalOwner || mode == ShopFocusMode.None || playerCamera == null) return;

            Vector3 targetPos;
            Vector3 lookTarget;

            if (mode == ShopFocusMode.TraderStall && focusedRock != null)
            {
                Vector3 rockPos = focusedRock.transform.position;
                targetPos = rockPos + customerApproachDir * traderFocusDistance + Vector3.up * traderFocusHeight;
                lookTarget = rockPos + Vector3.up * 0.04f;
            }
            else if (mode == ShopFocusMode.UpgradeBench && activeBench != null)
            {
                Vector3 exhibitPos = activeBench.GetExhibitWorldPosition(activeBench.SelectedUpgrade);
                targetPos = exhibitPos + customerApproachDir * upgradeFocusDistance + Vector3.up * upgradeFocusHeight;
                lookTarget = exhibitPos;
            }
            else if (mode == ShopFocusMode.CuriositiesStall && activeCuriosities != null)
            {
                Vector3 exhibitPos = activeCuriosities.GetExhibitWorldPosition(activeCuriosities.SelectedItem);
                targetPos = exhibitPos + customerApproachDir * curiositiesFocusDistance + Vector3.up * curiositiesFocusHeight;
                lookTarget = exhibitPos;
            }
            else
            {
                return;
            }

            float t = Mathf.Clamp01(Time.deltaTime * cameraBlendSpeed);
            playerCamera.position = Vector3.Lerp(playerCamera.position, targetPos, t);

            Vector3 lookDir = lookTarget - playerCamera.position;
            if (lookDir.sqrMagnitude > 0.001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(lookDir.normalized, Vector3.up);
                playerCamera.rotation = Quaternion.Slerp(playerCamera.rotation, targetRot, t);
            }
        }

        private void HandleTraderFocusInput()
        {
            if (activeTrader == null)
            {
                ExitShopFocus();
                return;
            }

            // Detect if another player bought or cleared the focused boulder mid-browsing
            if (focusedRock == null || !focusedRock.IsMarketDisplay)
            {
                hasSavedRockRot = false;
                activeTrader.GetLiveDisplayRocks(displayRocks);
                if (displayRocks.Count == 0)
                {
                    GameHUD.EnsureExists().ShowToast("All display boulders were purchased!", false);
                    ExitShopFocus();
                    return;
                }

                int nextIdx = Mathf.Clamp(activeRockIndex, 0, displayRocks.Count - 1);
                SetFocusedRockIndex(nextIdx);
                GameHUD.EnsureExists().ShowToast("That boulder was claimed — shifted to next lot!", false);
            }

            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;
            if (kb == null) return;

            if (kb.qKey.wasPressedThisFrame || (mouse != null && mouse.rightButton.wasPressedThisFrame))
            {
                ExitShopFocus();
                return;
            }

            float scrollY = mouse != null ? mouse.scroll.ReadValue().y : 0f;
            if (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame || scrollY > 0.1f)
            {
                StepFocusedRock(1);
                return;
            }
            if (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame || scrollY < -0.1f)
            {
                StepFocusedRock(-1);
                return;
            }

            // 360-degree boulder rotation while holding Left Mouse Button
            if (mouse != null && mouse.leftButton.isPressed && focusedRock != null && playerCamera != null)
            {
                Vector2 delta = mouse.delta.ReadValue();
                if (delta.sqrMagnitude > 0.01f)
                {
                    focusedRock.transform.Rotate(playerCamera.up, -delta.x * boulderRotateSpeed, Space.World);
                    focusedRock.transform.Rotate(playerCamera.right, delta.y * boulderRotateSpeed, Space.World);
                }
            }

            if (kb.hKey.wasPressedThisFrame && focusedRock != null)
            {
                activeTrader.TryHaggleDisplayRockLocal(focusedRock);
                lastHudHash = 0;
            }

            if (kb.bKey.wasPressedThisFrame && Time.unscaledTime - enteredFocusTime >= 0.12f && focusedRock != null)
            {
                ProceduralRock target = focusedRock;
                JadeTraderNPC trader = activeTrader;
                ExitShopFocus();

                if (ownerNetObj != null && ownerNetObj.IsSpawned && trader.IsSpawned && target.TryGetComponent<NetworkObject>(out var netObj) && netObj.IsSpawned)
                {
                    trader.RequestBuyDisplayRockServerRpc(netObj);
                }
                else if (trader.TryBuyDisplayRock(target))
                {
                    PlayerInteraction interaction = GetComponent<PlayerInteraction>();
                    interaction?.PickUpPurchasedOffline(target);
                }
            }
        }

        private void HandleUpgradeBenchFocusInput()
        {
            if (activeBench == null)
            {
                ExitShopFocus();
                return;
            }

            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;
            if (kb == null) return;

            if (kb.qKey.wasPressedThisFrame || (mouse != null && mouse.rightButton.wasPressedThisFrame))
            {
                ExitShopFocus();
                return;
            }

            float scrollY = mouse != null ? mouse.scroll.ReadValue().y : 0f;
            if (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame || kb.rKey.wasPressedThisFrame || scrollY > 0.1f)
            {
                activeBench.CycleSelectionLocal();
                lastHudHash = 0;
            }
            else if (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame || scrollY < -0.1f)
            {
                activeBench.SelectUpgradeIndexLocal((int)activeBench.SelectedUpgrade - 1);
                lastHudHash = 0;
            }

            if ((kb.eKey.wasPressedThisFrame || kb.bKey.wasPressedThisFrame) && Time.unscaledTime - enteredFocusTime >= 0.18f)
            {
                activeBench.RequestPurchaseSelectedLocal();
                lastHudHash = 0;
            }
        }

        private void HandleCuriositiesFocusInput()
        {
            if (activeCuriosities == null)
            {
                ExitShopFocus();
                return;
            }

            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;
            if (kb == null) return;

            if (kb.qKey.wasPressedThisFrame || (mouse != null && mouse.rightButton.wasPressedThisFrame))
            {
                ExitShopFocus();
                return;
            }

            float scrollY = mouse != null ? mouse.scroll.ReadValue().y : 0f;
            if (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame || kb.rKey.wasPressedThisFrame || scrollY > 0.1f)
            {
                activeCuriosities.CycleSelectionLocal();
                lastHudHash = 0;
            }
            else if (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame || scrollY < -0.1f)
            {
                activeCuriosities.SelectIndexLocal((int)activeCuriosities.SelectedItem - 1);
                lastHudHash = 0;
            }

            if ((kb.eKey.wasPressedThisFrame || kb.bKey.wasPressedThisFrame) && Time.unscaledTime - enteredFocusTime >= 0.18f)
            {
                activeCuriosities.RequestPurchaseOrUseLocal(toysController);
                lastHudHash = 0;
            }
        }

        private void StepFocusedRock(int delta)
        {
            if (activeTrader == null) return;
            activeTrader.GetLiveDisplayRocks(displayRocks);
            if (displayRocks.Count == 0)
            {
                ExitShopFocus();
                return;
            }

            int next = (activeRockIndex + delta + displayRocks.Count) % displayRocks.Count;
            SetFocusedRockIndex(next);
        }

        private void SetFocusedRockIndex(int index)
        {
            RestoreFocusedRockRotation();

            if (index < 0 || index >= displayRocks.Count)
            {
                focusedRock = null;
                activeRockIndex = -1;
                return;
            }

            activeRockIndex = index;
            focusedRock = displayRocks[index];
            if (focusedRock != null)
            {
                focusedRockBaseRot = focusedRock.transform.rotation;
                hasSavedRockRot = true;
            }
            lastHudHash = 0;
        }

        private void RestoreFocusedRockRotation()
        {
            if (hasSavedRockRot && focusedRock != null && focusedRock.IsMarketDisplay)
            {
                focusedRock.transform.rotation = focusedRockBaseRot;
            }
            hasSavedRockRot = false;
        }

        private void PushFocusHud()
        {
            if (mode == ShopFocusMode.TraderStall && focusedRock != null && activeTrader != null)
            {
                string rockName = focusedRock.Data != null ? focusedRock.Data.rockName : "Raw Jade Boulder";
                string originTag = BoulderOriginUtility.GetShortTag(focusedRock.Origin);
                bool haggled = activeTrader.HasHaggledRock(focusedRock);
                int price = focusedRock.MarketPrice;

                int hash = System.HashCode.Combine((int)mode, activeRockIndex, displayRocks.Count, price, haggled, rockName);
                if (hash == lastHudHash) return;
                lastHudHash = hash;

                string title = $"{rockName}  ({activeRockIndex + 1}/{displayRocks.Count})";
                string haggleState = haggled ? "<color=#C2C7BA>Final Price</color>" : "<color=#6EEB82>Negotiable</color>";
                string sub = $"Origin: <color=#88D9AA>{originTag}</color>  ·  {focusedRock.WeightKg:F1} kg  ·  Price: <color=#F2CB63><b>${price:N0}</b></color> ({haggleState})";
                string haggleKey = haggled ? "" : "[H] Haggle  ·  ";
                string hint = $"[A]/[D] Next Lot  ·  [L-Click] Rotate 360°  ·  [F]/[T] Torch  ·  {haggleKey}[B] Buy  ·  [Q]/[Esc] Exit";

                GameHUD.EnsureExists().SetShopFocusBar(true, title, sub, hint);
            }
            else if (mode == ShopFocusMode.UpgradeBench && activeBench != null)
            {
                WorkshopUpgradeType upg = activeBench.SelectedUpgrade;
                bool owned = activeBench.IsOwned(upg);
                int cost = activeBench.GetCost(upg);
                LapidaryRank reqRank = activeBench.GetRequiredRank(upg);
                LapidaryRank playerRank = PlayerProgression.LocalInstance != null ? PlayerProgression.LocalInstance.Rank : LapidaryRank.Apprentice;
                int cash = PlayerWallet.LocalInstance != null ? PlayerWallet.LocalInstance.Cash : 0;

                int hash = System.HashCode.Combine((int)mode, (int)upg, owned, cost, (int)playerRank, cash >= cost);
                if (hash == lastHudHash) return;
                lastHudHash = hash;

                string title = $"{WorkshopUpgradeStation.GetDisplayName(upg)}  ({(int)upg + 1}/{WorkshopUpgradeStation.TotalCatalogCount})";
                bool isExclusive = WorkshopUpgradeStation.IsNightAuctionExclusive(upg);
                string statusText = owned
                    ? "<color=#6EEB82><b>INSTALLED</b></color>"
                    : (isExclusive
                        ? "<color=#B48EF5><b>NIGHT SHADOW AUCTION EXCLUSIVE (20:00+)</b></color>"
                        : (playerRank < reqRank
                            ? $"<color=#F56B47>Requires {PlayerProgression.GetRankTitle(reqRank)}</color> · ${cost:N0}"
                            : (cash >= cost ? $"<color=#F2CB63><b>${cost:N0}</b></color>" : $"<color=#F56B47>Need ${cost:N0}</color>")));

                string sub = $"{statusText}  ·  {WorkshopUpgradeStation.GetDescription(upg)}";
                string buyAction = (owned || isExclusive) ? "" : "[E] Purchase  ·  ";
                string hint = $"[A]/[D] Next Item  ·  {buyAction}[Q]/[Esc] Exit";

                GameHUD.EnsureExists().SetShopFocusBar(true, title, sub, hint);
            }
            else if (mode == ShopFocusMode.CuriositiesStall && activeCuriosities != null)
            {
                CuriosityItemType item = activeCuriosities.SelectedItem;
                bool repeatable = CuriositiesShop.IsRepeatable(item);
                bool owned = !repeatable && activeCuriosities.IsUnlocked(item);
                int cost = CuriositiesShop.GetCost(item);
                int charges = activeCuriosities.CurrentFireworkCharges;
                int cash = PlayerWallet.LocalInstance != null ? PlayerWallet.LocalInstance.Cash : 0;

                int hash = System.HashCode.Combine((int)mode, (int)item, owned, charges, cash >= cost);
                if (hash == lastHudHash) return;
                lastHudHash = hash;

                string title = $"{CuriositiesShop.GetDisplayName(item)}  ({(int)item + 1}/{CuriositiesShop.ItemCount})";
                string statusText;
                string actionWord;
                if (repeatable)
                {
                    statusText = cash >= cost
                        ? $"<color=#F2CB63><b>${cost:N0}</b></color> · <color=#88D9AA>Charges: {charges}</color>"
                        : $"<color=#F56B47>Need ${cost:N0}</color> · <color=#88D9AA>Charges: {charges}</color>";
                    actionWord = "[E]/[B] Buy +5 Rockets  ·  ";
                }
                else if (owned)
                {
                    statusText = "<color=#6EEB82><b>OWNED</b></color>";
                    actionWord = item == CuriosityItemType.HandcartUnlock
                        ? "[E]/[B] Recall Handcart  ·  "
                        : "[E]/[B] Equip / Toggle  ·  ";
                }
                else
                {
                    statusText = cash >= cost
                        ? $"<color=#F2CB63><b>${cost:N0}</b></color>"
                        : $"<color=#F56B47>Need ${cost:N0}</color>";
                    actionWord = "[E]/[B] Purchase  ·  ";
                }

                string sub = $"{statusText}  ·  {CuriositiesShop.GetDescription(item)}";
                string hint = $"[A]/[D] Next Item  ·  {actionWord}[Q]/[Esc] Exit";

                GameHUD.EnsureExists().SetShopFocusBar(true, title, sub, hint);
            }
        }
    }
}
