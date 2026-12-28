using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using Swordigo.Core;
using Swordigo.Player;
using Swordigo.World;

namespace Swordigo.UI
{
    public class SwordigoHUD : MonoBehaviour
    {
        public static SwordigoHUD Instance { get; private set; }

        private Canvas canvas;
        private Font uiFont;

        // Top HUD elements
        private Transform heartsContainer;
        private readonly List<Image> heartImages = new List<Image>();
        private Text shardCountText;
        private Image energyFill;
        private Text spellLabel;
        private Image spellSlotBg;

        // Target Enemy Bar ("Level 2 Bush Beetle   37%")
        private GameObject enemyBarRoot;
        private Image enemyBarFill;
        private Text enemyBarText;

        // Toast Banner
        private Text toastText;
        private float toastTimer = 0f;

        // Modals
        private GameObject levelUpModal;
        private GameObject mapModal;
        private GameObject gearModal;
        private GameObject shopModal;
        private Transform mapNodesRoot;
        private Text mapStatsText;
        private Text mapSelectedText;
        private string selectedMapNodeId;
        private Transform gearContentRoot;
        private Transform shopContentRoot;

        // Dimension Rift red vignette
        private Image riftVignette;
        private Text activeQuestText;
        private GrimoireCanvasUI grimoireUI;
        private StoryDialogueUI storyUI;

        private void Awake()
        {
            Instance = this;
            uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (uiFont == null) uiFont = Font.CreateDynamicFontFromOSFont("Arial", 20);
            EnsureEventSystem();
            BuildCanvas();
        }

        private void Start()
        {
            var gs = GameState.Instance;
            if (gs != null)
            {
                gs.OnStatsChanged += RefreshHUD;
                gs.OnGearChanged += RefreshHUD;
                gs.OnSpellChanged += RefreshHUD;
                gs.OnTargetChanged += RefreshTargetBar;
                gs.OnToastMessage += ShowToast;
                gs.OnLevelUpAvailable += OpenLevelUpModal;
                gs.OnDimensionRiftToggled += OnRiftToggled;
            }
            NPCInteractable.OnShopRequested += OpenShopModal;
            RefreshHUD();
            RefreshTargetBar();
        }

        private void OnDestroy()
        {
            var gs = GameState.Instance;
            if (gs != null)
            {
                gs.OnStatsChanged -= RefreshHUD;
                gs.OnGearChanged -= RefreshHUD;
                gs.OnSpellChanged -= RefreshHUD;
                gs.OnTargetChanged -= RefreshTargetBar;
                gs.OnToastMessage -= ShowToast;
                gs.OnLevelUpAvailable -= OpenLevelUpModal;
                gs.OnDimensionRiftToggled -= OnRiftToggled;
            }
            NPCInteractable.OnShopRequested -= OpenShopModal;
        }

        private void Update()
        {
            if (toastTimer > 0f)
            {
                toastTimer -= Time.unscaledDeltaTime;
                if (toastTimer <= 0f && toastText != null) toastText.gameObject.SetActive(false);
            }

            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.mKey.wasPressedThisFrame) ToggleMapModal();
                if (kb.iKey.wasPressedThisFrame) ToggleGearModal();
                if (kb.gKey.wasPressedThisFrame) GrimoireSystem.Instance?.OpenCanvas(GrimoireSystem.Instance.SelectedSigil, false);
                if (kb.escapeKey.wasPressedThisFrame) CloseAllModals();
            }
        }

        private void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
        }

        private void BuildCanvas()
        {
            var go = new GameObject("SwordigoHUD_Canvas");
            go.transform.SetParent(transform, false);
            canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();

            // Red Dimension Rift overlay vignette
            riftVignette = MakeImage("RiftVignette", canvas.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.85f, 0.05f, 0.08f, 0.16f));
            riftVignette.raycastTarget = false;
            riftVignette.gameObject.SetActive(false);

            BuildTopLeft();
            BuildTopCenter();
            BuildTopRight();
            BuildTouchControls();
            BuildToast();
            BuildModals();

            // Witch Hat Atelier Grimoire Canvas + Story Dialogue & Epilogue Scroll
            grimoireUI = gameObject.AddComponent<GrimoireCanvasUI>();
            grimoireUI.Build(canvas.transform, uiFont);

            storyUI = gameObject.AddComponent<StoryDialogueUI>();
            storyUI.Build(canvas.transform, uiFont);

            // Live active quest label under top-left shard counter
            activeQuestText = MakeText("ActiveQuest", canvas.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(185, -148), new Vector2(340, 26), "", 14, new Color(1f, 0.90f, 0.45f), TextAnchor.MiddleLeft, FontStyle.Bold);
            if (GrimoireSystem.Instance != null)
            {
                GrimoireSystem.Instance.OnQuestChanged += RefreshQuestLabel;
                GrimoireSystem.Instance.OnGrimoireChanged += RefreshHUD;
            }
            RefreshQuestLabel();
        }

        private void RefreshQuestLabel()
        {
            if (activeQuestText == null || GrimoireSystem.Instance == null) return;
            var q = GrimoireSystem.GetQuest(GrimoireSystem.Instance.ActiveQuest);
            activeQuestText.text = $"[{q.Code}] {q.Title}";
        }

        private void BuildTopLeft()
        {
            // Map button
            var mapBtn = MakeButton("MapBtn", canvas.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(46, -42), new Vector2(62, 56), new Color(0.92f, 0.80f, 0.45f, 0.92f), "MAP", 15, new Color(0.22f, 0.12f, 0.04f));
            mapBtn.onClick.AddListener(ToggleMapModal);

            // Gear / Trinket button
            var gearBtn = MakeButton("GearBtn", canvas.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(118, -42), new Vector2(68, 56), new Color(0.32f, 0.48f, 0.72f, 0.92f), "GEAR", 15, Color.white);
            gearBtn.onClick.AddListener(ToggleGearModal);

            // Blue Soul Shard Icon + "x 27"
            var shardIcon = MakeImage("ShardIcon", canvas.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(42, -104), new Vector2(36, 40), Color.white);
            shardIcon.sprite = ProceduralTextures.GetShardSprite();

            shardCountText = MakeText("ShardCount", canvas.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(115, -104), new Vector2(120, 40), "x 27", 28, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
        }

        private void BuildTopCenter()
        {
            // Red Hearts Row
            var heartsGo = new GameObject("HeartsRow");
            heartsGo.transform.SetParent(canvas.transform, false);
            var rt = heartsGo.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -38f);
            rt.sizeDelta = new Vector2(420f, 48f);
            var hlg = heartsGo.AddComponent<HorizontalLayoutGroup>();
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.spacing = 6f;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;
            heartsContainer = heartsGo.transform;

            // Iconic Enemy HP Bar ("Level 2 Bush Beetle   37%")
            enemyBarRoot = new GameObject("EnemyBar");
            enemyBarRoot.transform.SetParent(canvas.transform, false);
            var eRt = enemyBarRoot.AddComponent<RectTransform>();
            eRt.anchorMin = eRt.anchorMax = new Vector2(0.5f, 1f);
            eRt.anchoredPosition = new Vector2(0f, -92f);
            eRt.sizeDelta = new Vector2(420f, 36f);

            MakeImage("Border", enemyBarRoot.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.86f, 0.66f, 0.25f));
            MakeImage("Bg", enemyBarRoot.transform, Vector2.zero, Vector2.one, new Vector2(3, 3), new Vector2(-3, -3), new Color(0.18f, 0.14f, 0.12f, 0.94f));
            enemyBarFill = MakeImage("Fill", enemyBarRoot.transform, new Vector2(0, 0), new Vector2(1, 1), new Vector2(4, 4), new Vector2(-4, -4), new Color(0.75f, 0.14f, 0.12f));
            enemyBarFill.type = Image.Type.Filled;
            enemyBarFill.fillMethod = Image.FillMethod.Horizontal;
            enemyBarFill.fillAmount = 0.5f;

            enemyBarText = MakeText("Label", enemyBarRoot.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, "Level 2 Bush Beetle  37%", 20, new Color(1f, 0.92f, 0.65f), TextAnchor.MiddleCenter, FontStyle.Bold);
            enemyBarRoot.SetActive(false);
        }

        private void BuildTopRight()
        {
            // Blue Energy Bar
            var eRoot = new GameObject("EnergyBar");
            eRoot.transform.SetParent(canvas.transform, false);
            var rt = eRoot.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-108f, -26f);
            rt.sizeDelta = new Vector2(180f, 20f);

            MakeImage("Border", eRoot.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.95f, 0.95f, 1f, 0.85f));
            MakeImage("Bg", eRoot.transform, Vector2.zero, Vector2.one, new Vector2(2, 2), new Vector2(-2, -2), new Color(0.06f, 0.08f, 0.16f, 0.9f));
            energyFill = MakeImage("Fill", eRoot.transform, Vector2.zero, Vector2.one, new Vector2(3, 3), new Vector2(-3, -3), new Color(0.18f, 0.45f, 0.98f));
            energyFill.type = Image.Type.Filled;
            energyFill.fillMethod = Image.FillMethod.Horizontal;

            // Golden Ornate Grimoire / Spell Slot (click to open Drawing Canvas!)
            var spellBtn = MakeButton("SpellSlot", canvas.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-62, -82), new Vector2(96, 74), new Color(0.58f, 0.36f, 0.10f, 0.95f), "", 14, Color.white);
            spellSlotBg = spellBtn.GetComponent<Image>();
            spellBtn.onClick.AddListener(() =>
            {
                if (GrimoireSystem.Instance != null && GrimoireSystem.Instance.HasGrimoire)
                    GrimoireSystem.Instance.OpenCanvas(GrimoireSystem.Instance.SelectedSigil, false);
                else
                    GameState.Instance?.CycleSpell();
            });

            spellLabel = MakeText("SpellName", spellBtn.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, "Grimoire\n[G]", 15, new Color(1f, 0.92f, 0.55f), TextAnchor.MiddleCenter, FontStyle.Bold);
        }

        private void BuildTouchControls()
        {
            // Bottom-left translucent Left / Right buttons using REAL Swordigo UI Atlas sprites!
            var btnBgSprite = Resources.Load<Sprite>("SwordigoUI/ui_controls_button");
            var leftSprite = Resources.Load<Sprite>("SwordigoUI/ui_controls_left");
            var rightSprite = Resources.Load<Sprite>("SwordigoUI/ui_controls_right");
            var swingSprite = Resources.Load<Sprite>("SwordigoUI/ui_controls_swing");
            var jumpSprite = Resources.Load<Sprite>("SwordigoUI/ui_controls_jump");

            var leftBtn = MakeImage("BtnLeft", canvas.transform, Vector2.zero, Vector2.zero, new Vector2(88, 68), new Vector2(124, 82), new Color(1f, 1f, 1f, 0.72f));
            if (btnBgSprite != null) leftBtn.sprite = btnBgSprite;
            if (leftSprite != null)
            {
                var ico = MakeImage("Icon", leftBtn.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(78, 42), Color.white);
                ico.sprite = leftSprite; ico.raycastTarget = false;
            }
            else MakeText("Arrow", leftBtn.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, "◀", 42, new Color(1f, 1f, 1f, 0.72f), TextAnchor.MiddleCenter, FontStyle.Bold);
            AddHoldTrigger(leftBtn.gameObject, () => { if (PlayerController.Instance != null) PlayerController.Instance.VirtualMoveX = -1f; }, () => { if (PlayerController.Instance != null) PlayerController.Instance.VirtualMoveX = 0f; });

            var rightBtn = MakeImage("BtnRight", canvas.transform, Vector2.zero, Vector2.zero, new Vector2(236, 68), new Vector2(124, 82), new Color(1f, 1f, 1f, 0.72f));
            if (btnBgSprite != null) rightBtn.sprite = btnBgSprite;
            if (rightSprite != null)
            {
                var ico = MakeImage("Icon", rightBtn.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(78, 42), Color.white);
                ico.sprite = rightSprite; ico.raycastTarget = false;
            }
            else MakeText("Arrow", rightBtn.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, "▶", 42, new Color(1f, 1f, 1f, 0.72f), TextAnchor.MiddleCenter, FontStyle.Bold);
            AddHoldTrigger(rightBtn.gameObject, () => { if (PlayerController.Instance != null) PlayerController.Instance.VirtualMoveX = 1f; }, () => { if (PlayerController.Instance != null) PlayerController.Instance.VirtualMoveX = 0f; });

            // Bottom-right Sword, Jump, and Spell buttons
            var atkBtn = MakeButton("BtnAttack", canvas.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-245, 68), new Vector2(124, 82), new Color(1f, 1f, 1f, 0.72f), swingSprite != null ? "" : "SLASH", 20, new Color(1f, 1f, 1f, 0.9f));
            if (btnBgSprite != null) atkBtn.GetComponent<Image>().sprite = btnBgSprite;
            if (swingSprite != null) { var ico = MakeImage("Icon", atkBtn.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(84, 50), Color.white); ico.sprite = swingSprite; ico.raycastTarget = false; }
            atkBtn.onClick.AddListener(() => PlayerController.Instance?.TriggerAttack());

            var jmpBtn = MakeButton("BtnJump", canvas.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-95, 68), new Vector2(124, 82), new Color(1f, 1f, 1f, 0.72f), jumpSprite != null ? "" : "JUMP", 20, new Color(1f, 1f, 1f, 0.9f));
            if (btnBgSprite != null) jmpBtn.GetComponent<Image>().sprite = btnBgSprite;
            if (jumpSprite != null) { var ico = MakeImage("Icon", jmpBtn.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(68, 66), Color.white); ico.sprite = jumpSprite; ico.raycastTarget = false; }
            jmpBtn.onClick.AddListener(() => PlayerController.Instance?.TriggerJump());

            var splBtn = MakeButton("BtnSpell", canvas.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-95, 166), new Vector2(124, 72), new Color(0.28f, 0.58f, 1f, 0.35f), "SPELL", 18, new Color(0.9f, 0.98f, 1f));
            splBtn.onClick.AddListener(() => PlayerController.Instance?.TriggerSpell());

            // Small bottom-center controls hint
            MakeText("Hint", canvas.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 18), new Vector2(620, 26), "A/D Move • Double-tap Sprint • Space Jump x2 • J Slash • K Spell • Q/1-4 Switch • E Interact • H Potion", 13, new Color(1f, 1f, 1f, 0.72f), TextAnchor.MiddleCenter, FontStyle.Normal);
        }

        private void BuildToast()
        {
            toastText = MakeText("Toast", canvas.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -138f), new Vector2(720f, 38f), "", 20, new Color(1f, 0.96f, 0.72f), TextAnchor.MiddleCenter, FontStyle.Bold);
            toastText.gameObject.SetActive(false);
        }

        private void BuildModals()
        {
            // Level Up Choice Modal
            levelUpModal = MakePanel("LevelUpModal", new Vector2(480, 310), new Color(0.10f, 0.08f, 0.14f, 0.96f));
            MakeText("Title", levelUpModal.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -34), new Vector2(420, 44), "LEVEL UP! Choose 1 Upgrade", 24, new Color(1f, 0.85f, 0.25f), TextAnchor.MiddleCenter, FontStyle.Bold);

            var hBtn = MakeButton("HealthUp", levelUpModal.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 42), new Vector2(360, 52), new Color(0.75f, 0.16f, 0.16f), "+1 Heart (Max Health)", 20, Color.white);
            hBtn.onClick.AddListener(() => { GameState.Instance?.ApplyLevelUpChoice("health"); CloseAllModals(); });

            var aBtn = MakeButton("AttackUp", levelUpModal.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -24), new Vector2(360, 52), new Color(0.82f, 0.48f, 0.12f), "+4 Attack Power (Sword)", 20, Color.white);
            aBtn.onClick.AddListener(() => { GameState.Instance?.ApplyLevelUpChoice("attack"); CloseAllModals(); });

            var mBtn = MakeButton("MagicUp", levelUpModal.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -90), new Vector2(360, 52), new Color(0.18f, 0.42f, 0.86f), "+25% Spell Power & Energy", 20, Color.white);
            mBtn.onClick.AddListener(() => { GameState.Instance?.ApplyLevelUpChoice("magic"); CloseAllModals(); });
            levelUpModal.SetActive(false);

            // Full 52-Node Interactive Hexagon World Map Modal
            mapModal = MakePanel("MapModal", new Vector2(1180, 560), new Color(0.11f, 0.09f, 0.07f, 0.97f));
            MakeText("Title", mapModal.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -28), new Vector2(900, 38), "KINGDOM OF FLORENNUM — HEXAGON WORLD MAP (52 NODES)", 22, new Color(1f, 0.88f, 0.45f), TextAnchor.MiddleCenter, FontStyle.Bold);
            mapStatsText = MakeText("Stats", mapModal.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -60), new Vector2(1100, 26), "", 15, new Color(0.9f, 0.92f, 0.96f), TextAnchor.MiddleCenter, FontStyle.Normal);

            var nGo = new GameObject("MapNodes", typeof(RectTransform));
            nGo.transform.SetParent(mapModal.transform, false);
            var nRt = nGo.GetComponent<RectTransform>();
            nRt.anchorMin = Vector2.zero; nRt.anchorMax = Vector2.one;
            nRt.offsetMin = new Vector2(28, 128); nRt.offsetMax = new Vector2(-28, -82);
            mapNodesRoot = nRt;

            mapSelectedText = MakeText("SelectedInfo", mapModal.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-110, 80), new Vector2(880, 62), "Click any hexagon to inspect landmarks & connections, or warp there.", 15, new Color(1f, 0.95f, 0.78f), TextAnchor.MiddleLeft, FontStyle.Normal);

            var travelBtn = MakeButton("WarpBtn", mapModal.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-215, 76), new Vector2(160, 44), new Color(0.18f, 0.58f, 0.28f), "WARP / TRAVEL", 15, Color.white);
            travelBtn.onClick.AddListener(() =>
            {
                if (!string.IsNullOrEmpty(selectedMapNodeId))
                {
                    string target = selectedMapNodeId;
                    CloseAllModals();
                    WorldBuilder.Instance?.LoadNode(target, new Vector3(-8f, 1.2f, 0f), 0);
                }
            });

            var closeMap = MakeButton("Close", mapModal.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-80, 76), new Vector2(96, 44), new Color(0.55f, 0.22f, 0.18f), "CLOSE", 15, Color.white);
            closeMap.onClick.AddListener(CloseAllModals);

            MakeText("Legend", mapModal.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 24), new Vector2(1100, 26),
                "Legend:  H = Hub/Shop   •   P = Portal   •   B = Boss   •   ? = Active Quest   •   ★/☆ = Chests Collected/Uncollected   •   Gold Border = You Are Here", 13, new Color(0.8f, 0.78f, 0.72f), TextAnchor.MiddleCenter, FontStyle.Normal);
            mapModal.SetActive(false);

            // Gear & 3x3 Trinkets Modal
            gearModal = MakePanel("GearModal", new Vector2(660, 460), new Color(0.08f, 0.10f, 0.16f, 0.96f));
            MakeText("Title", gearModal.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -30), new Vector2(560, 40), "EQUIPMENT & 3×3 TRINKET SOCKETS", 22, new Color(0.65f, 0.9f, 1f), TextAnchor.MiddleCenter, FontStyle.Bold);
            var gGo = new GameObject("GearContent", typeof(RectTransform));
            gGo.transform.SetParent(gearModal.transform, false);
            var gRt = gGo.GetComponent<RectTransform>();
            gRt.anchorMin = Vector2.zero; gRt.anchorMax = Vector2.one;
            gRt.offsetMin = new Vector2(28, 60); gRt.offsetMax = new Vector2(-28, -64);
            gearContentRoot = gRt;
            var closeGear = MakeButton("Close", gearModal.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(140, 40), new Color(0.55f, 0.22f, 0.18f), "CLOSE", 16, Color.white);
            closeGear.onClick.AddListener(CloseAllModals);
            gearModal.SetActive(false);

            // Shop Modal
            shopModal = MakePanel("ShopModal", new Vector2(620, 460), new Color(0.14f, 0.10f, 0.06f, 0.96f));
            MakeText("Title", shopModal.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -30), new Vector2(540, 40), "VILLAGE SHOP", 24, new Color(1f, 0.85f, 0.35f), TextAnchor.MiddleCenter, FontStyle.Bold);
            var sGo = new GameObject("ShopContent", typeof(RectTransform));
            sGo.transform.SetParent(shopModal.transform, false);
            var sRt = sGo.GetComponent<RectTransform>();
            sRt.anchorMin = Vector2.zero; sRt.anchorMax = Vector2.one;
            sRt.offsetMin = new Vector2(28, 60); sRt.offsetMax = new Vector2(-28, -64);
            shopContentRoot = sRt;
            var closeShop = MakeButton("Close", shopModal.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(140, 40), new Color(0.55f, 0.22f, 0.18f), "CLOSE", 16, Color.white);
            closeShop.onClick.AddListener(CloseAllModals);
            shopModal.SetActive(false);
        }

        private void RefreshHUD()
        {
            var gs = GameState.Instance;
            if (gs == null) return;

            // Rebuild Hearts row if MaxHP changed
            int maxHearts = Mathf.CeilToInt(gs.MaxHP / 2f);
            var realHeartFull = Resources.Load<Sprite>("SwordigoUI/ui_heartfull");
            var realHeartHalf = Resources.Load<Sprite>("SwordigoUI/ui_hearthalf");
            var realHeartEmpty = Resources.Load<Sprite>("SwordigoUI/ui_heartempty");

            while (heartImages.Count < maxHearts)
            {
                var h = MakeImage("Heart" + heartImages.Count, heartsContainer, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(40, 40), Color.white);
                h.sprite = realHeartFull ?? ProceduralTextures.GetHeartSprite();
                heartImages.Add(h);
            }
            for (int i = 0; i < heartImages.Count; i++)
            {
                heartImages[i].gameObject.SetActive(i < maxHearts);
                int hpForHeart = gs.CurrentHP - i * 2;
                if (realHeartFull != null && realHeartHalf != null && realHeartEmpty != null)
                {
                    heartImages[i].color = Color.white;
                    heartImages[i].sprite = hpForHeart >= 2 ? realHeartFull : (hpForHeart == 1 ? realHeartHalf : realHeartEmpty);
                }
                else
                {
                    if (hpForHeart >= 2) heartImages[i].color = Color.white;
                    else if (hpForHeart == 1) heartImages[i].color = new Color(1f, 0.55f, 0.55f, 0.72f);
                    else heartImages[i].color = new Color(0.35f, 0.35f, 0.45f, 0.48f);
                }
            }

            if (shardCountText != null) shardCountText.text = $"x {gs.SoulShards}";
            if (energyFill != null) energyFill.fillAmount = gs.CurrentEnergy / Mathf.Max(1f, gs.MaxEnergy);

            var sp = SwordigoDatabase.GetSpell(gs.EquippedSpell);
            if (spellLabel != null) spellLabel.text = sp.Name.Replace(" ", "\n");
            if (spellSlotBg != null) spellSlotBg.color = Color.Lerp(new Color(0.36f, 0.22f, 0.06f, 0.95f), sp.Color, 0.42f);
        }

        private void RefreshTargetBar()
        {
            var gs = GameState.Instance;
            if (gs == null || string.IsNullOrEmpty(gs.TargetedEnemyName))
            {
                if (enemyBarRoot != null) enemyBarRoot.SetActive(false);
                return;
            }
            enemyBarRoot.SetActive(true);
            int pct = Mathf.RoundToInt(gs.TargetedEnemyRatio * 100f);
            enemyBarFill.fillAmount = gs.TargetedEnemyRatio;
            enemyBarText.text = $"Level {gs.TargetedEnemyLevel} {gs.TargetedEnemyName}   {pct}%";
        }

        private void ShowToast(string msg)
        {
            if (toastText == null) return;
            toastText.text = msg;
            toastText.gameObject.SetActive(true);
            toastTimer = 3.2f;
        }

        private void OnRiftToggled(bool active)
        {
            if (riftVignette != null) riftVignette.gameObject.SetActive(active);
        }

        private void OpenLevelUpModal()
        {
            CloseAllModals();
            levelUpModal.SetActive(true);
            SetPaused(true);
        }

        public void ToggleMapModal()
        {
            if (mapModal.activeSelf) { CloseAllModals(); return; }
            CloseAllModals();
            PopulateMap();
            mapModal.SetActive(true);
            SetPaused(true);
        }

        private void PopulateMap()
        {
            foreach (Transform c in mapNodesRoot) Destroy(c.gameObject);
            var gs = GameState.Instance;

            // Render ALL 112 EXACT Swordigo scenes & 237 real portal links extracted from the APK!
            if (ExactApkWorldDatabase.IsAvailable)
            {
                var rooms = ExactApkWorldDatabase.Rooms;
                mapStatsText.text = $"EXACT APK MAP  •  {ExactApkWorldDatabase.TotalScenes} Scenes  •  {ExactApkWorldDatabase.TotalLinks} Real Portal Links  •  Discovered: {gs.DiscoveredNodeIds.Count}/{rooms.Count}";
                if (string.IsNullOrEmpty(selectedMapNodeId) || ExactApkWorldDatabase.GetRoom(selectedMapNodeId) == null)
                    selectedMapNodeId = gs.CurrentNodeId;

                float aMinX = 999f, aMaxX = -999f, aMinY = 999f, aMaxY = -999f;
                foreach (var r in rooms)
                {
                    if (r.mapX < aMinX) aMinX = r.mapX;
                    if (r.mapX > aMaxX) aMaxX = r.mapX;
                    if (r.mapY < aMinY) aMinY = r.mapY;
                    if (r.mapY > aMaxY) aMaxY = r.mapY;
                }
                if (aMaxX <= aMinX) aMaxX = aMinX + 1f;
                if (aMaxY <= aMinY) aMaxY = aMinY + 1f;

                Vector2 ToNormApk(ApkRoomData r) => new Vector2(
                    Mathf.Lerp(0.03f, 0.97f, (r.mapX - aMinX) / (aMaxX - aMinX)),
                    Mathf.Lerp(0.08f, 0.92f, (r.mapY - aMinY) / (aMaxY - aMinY))
                );

                // Draw all 237 real portal links!
                float aRootW = 1124f;
                float aRootH = 350f;
                var drawn = new HashSet<string>();
                foreach (var a in rooms)
                {
                    if (a.neighbors == null) continue;
                    foreach (var nid in a.neighbors)
                    {
                        string key = string.CompareOrdinal(a.id, nid) < 0 ? $"{a.id}|{nid}" : $"{nid}|{a.id}";
                        if (!drawn.Add(key)) continue;
                        var b = ExactApkWorldDatabase.GetRoom(nid);
                        if (b == null) continue;

                        Vector2 pA = Vector2.Scale(ToNormApk(a), new Vector2(aRootW, aRootH));
                        Vector2 pB = Vector2.Scale(ToNormApk(b), new Vector2(aRootW, aRootH));
                        Vector2 mid = (ToNormApk(a) + ToNormApk(b)) * 0.5f;
                        float dist = Vector2.Distance(pA, pB);
                        float angle = Mathf.Atan2(pB.y - pA.y, pB.x - pA.x) * Mathf.Rad2Deg;

                        var line = MakeImage("ApkLink", mapNodesRoot, mid, mid, Vector2.zero, new Vector2(dist, 2f), new Color(0.9f, 0.85f, 0.7f, 0.30f));
                        line.raycastTarget = false;
                        line.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
                    }
                }

                // Draw all 112 real APK scene nodes!
                var aHexSp = ProceduralTextures.GetHexSprite();
                foreach (var r in rooms)
                {
                    Vector2 norm = ToNormApk(r);
                    bool current = gs.CurrentNodeId == r.id;
                    bool isBoss = r.id.ToLower().Contains("boss") || r.id == "worldsend_part9";
                    Color col = current ? new Color(1f, 0.86f, 0.22f) :
                                isBoss ? new Color(0.92f, 0.22f, 0.24f) :
                                GetApkBiomeColor(ExactApkWorldDatabase.ParseBiome(r.biome));

                    var img = MakeImage("Apk_" + r.id, mapNodesRoot, norm, norm, Vector2.zero, new Vector2(current ? 26f : 18f, current ? 26f : 18f), col);
                    img.sprite = aHexSp;
                    var btn = img.gameObject.AddComponent<Button>();
                    string rid = r.id;
                    btn.onClick.AddListener(() =>
                    {
                        selectedMapNodeId = rid;
                        UpdateSelectedMapInfo(rid);
                    });
                }

                UpdateSelectedMapInfo(selectedMapNodeId);
                return;
            }

            var all = WorldGraphDatabase.AllNodes;
            mapStatsText.text = $"Lv {gs.Level}  •  Discovered: {gs.DiscoveredNodeIds.Count}/{all.Count}  •  Mageblade Shards: {gs.MagebladeShards}/4  •  Completion: {gs.GetCompletionPercent():0}%";

            if (string.IsNullOrEmpty(selectedMapNodeId)) selectedMapNodeId = gs.CurrentNodeId;

            float minX = -1f, maxX = 22f;
            float minY = -1f, maxY = 2f;

            Vector2 ToNorm(Vector2Int c) => new Vector2(
                Mathf.Lerp(0.03f, 0.97f, (c.x - minX) / (maxX - minX)),
                Mathf.Lerp(0.14f, 0.86f, (c.y - minY) / (maxY - minY))
            );

            // Draw connection lines first (behind hexagons)
            float rootW = 1124f;
            float rootH = 350f;
            foreach (var n in all)
            {
                DrawLinkLine(n, n.EastId, ToNorm, rootW, rootH);
                DrawLinkLine(n, n.NorthId, ToNorm, rootW, rootH);
            }

            // Draw hexagon nodes
            var hexSp = ProceduralTextures.GetHexSprite();
            foreach (var n in all)
            {
                Vector2 norm = ToNorm(n.Coord);
                bool current = gs.CurrentNodeId == n.Id;
                bool discovered = gs.DiscoveredNodeIds.Contains(n.Id);
                bool questHere = gs.ActiveQuestNodeId == n.Id;

                Color nodeCol = GetRegionColor(n.Region);
                if (!discovered && !current) nodeCol = Color.Lerp(nodeCol, new Color(0.22f, 0.22f, 0.26f), 0.55f);
                if (current) nodeCol = new Color(1f, 0.85f, 0.22f);

                string tag = "";
                if (questHere) tag += "? ";
                if (n.IsHub) tag += "H";
                else if (n.IsFinalBoss) tag += "FB";
                else if (n.IsBoss) tag += "B";
                else if (n.HasPortal) tag += "P";
                else tag += n.Coord.x.ToString();

                int colChests = gs.GetCollectedChestsForNode(n.Id);
                string stars = "";
                for (int s = 0; s < n.TotalChests; s++) stars += (s < colChests ? "★" : "☆");

                string display = string.IsNullOrEmpty(stars) ? tag : $"{tag}\n{stars}";

                var img = MakeImage("Hex_" + n.Id, mapNodesRoot, norm, norm, Vector2.zero, new Vector2(44f, 44f), nodeCol);
                img.sprite = hexSp;
                var btn = img.gameObject.AddComponent<Button>();
                MakeText("Lbl", img.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, display, 11, current ? Color.black : Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);

                string nid = n.Id;
                btn.onClick.AddListener(() =>
                {
                    selectedMapNodeId = nid;
                    UpdateSelectedMapInfo(nid);
                });
            }

            UpdateSelectedMapInfo(selectedMapNodeId);
        }

        private void DrawLinkLine(MapNode a, string neighborId, System.Func<Vector2Int, Vector2> toNorm, float rootW, float rootH)
        {
            if (string.IsNullOrEmpty(neighborId)) return;
            var b = WorldGraphDatabase.GetNode(neighborId);
            if (b == null) return;

            Vector2 pA = Vector2.Scale(toNorm(a.Coord), new Vector2(rootW, rootH));
            Vector2 pB = Vector2.Scale(toNorm(b.Coord), new Vector2(rootW, rootH));
            Vector2 mid = (toNorm(a.Coord) + toNorm(b.Coord)) * 0.5f;
            float dist = Vector2.Distance(pA, pB);
            float angle = Mathf.Atan2(pB.y - pA.y, pB.x - pA.x) * Mathf.Rad2Deg;

            var line = MakeImage("Link", mapNodesRoot, mid, mid, Vector2.zero, new Vector2(dist, 4f), new Color(0.9f, 0.85f, 0.7f, 0.55f));
            line.raycastTarget = false;
            line.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        private void UpdateSelectedMapInfo(string nodeId)
        {
            if (mapSelectedText == null) return;
            var apk = ExactApkWorldDatabase.GetRoom(nodeId);
            if (apk != null)
            {
                string ports = apk.neighbors != null && apk.neighbors.Length > 0 ? string.Join(", ", apk.neighbors) : "None";
                mapSelectedText.text = $"{apk.name}  [{apk.id}]  •  Biome: {apk.biome}  •  Chests: {apk.chestCount}\nReal APK Portals ({apk.neighbors?.Length ?? 0}): {ports}";
                return;
            }

            var n = WorldGraphDatabase.GetNode(nodeId);
            if (n == null) return;
            string req = string.IsNullOrEmpty(n.RequiredAbility) ? "None" : n.RequiredAbility;
            string subs = n.SubRoomCount > 1 ? $"  •  {n.SubRoomCount} compressed sub-rooms" : "";
            string portal = n.HasPortal ? "  •  [Portal]" : "";
            string hub = n.IsHub ? "  •  [Hub]" : "";
            int col = GameState.Instance != null ? GameState.Instance.GetCollectedChestsForNode(n.Id) : 0;
            mapSelectedText.text = $"{n.Name}  ({n.Coord.x}, {n.Coord.y})  —  {n.Region}{hub}{portal}{subs}\n" +
                                   $"Chests: {col}/{n.TotalChests}   •   Gate: {req}   •   {n.Landmark}";
        }

        private Color GetApkBiomeColor(BiomeType biome)
        {
            switch (biome)
            {
                case BiomeType.Village: return new Color(0.28f, 0.85f, 0.35f);
                case BiomeType.Grasslands: return new Color(0.32f, 0.72f, 0.24f);
                case BiomeType.Keep: return new Color(0.62f, 0.50f, 0.38f);
                case BiomeType.Evernight: return new Color(0.26f, 0.56f, 0.42f);
                case BiomeType.Graveyard: return new Color(0.55f, 0.45f, 0.65f);
                case BiomeType.City: return new Color(0.82f, 0.72f, 0.42f);
                case BiomeType.Dungeon: return new Color(0.52f, 0.34f, 0.28f);
                case BiomeType.Wastelands: return new Color(0.76f, 0.52f, 0.28f);
                case BiomeType.Caves: return new Color(0.46f, 0.46f, 0.54f);
                case BiomeType.Ice: return new Color(0.38f, 0.78f, 0.96f);
                case BiomeType.Volcanic: return new Color(0.95f, 0.38f, 0.16f);
                case BiomeType.Corrupted: return new Color(0.82f, 0.18f, 0.46f);
                default: return Color.gray;
            }
        }

        private Color GetRegionColor(WorldRegion region)
        {
            switch (region)
            {
                case WorldRegion.Western: return new Color(0.24f, 0.68f, 0.24f);
                case WorldRegion.EvernightAndEndgame: return new Color(0.62f, 0.20f, 0.34f);
                case WorldRegion.Central: return new Color(0.55f, 0.42f, 0.28f);
                case WorldRegion.EasternUpperIce: return new Color(0.32f, 0.64f, 0.86f);
                case WorldRegion.EasternMiddleCave: return new Color(0.46f, 0.42f, 0.52f);
                case WorldRegion.EasternLowerVolcanic: return new Color(0.84f, 0.32f, 0.14f);
                default: return Color.gray;
            }
        }

        public void ToggleGearModal()
        {
            if (gearModal.activeSelf) { CloseAllModals(); return; }
            CloseAllModals();
            PopulateGear();
            gearModal.SetActive(true);
            SetPaused(true);
        }

        private void PopulateGear()
        {
            foreach (Transform c in gearContentRoot) Destroy(c.gameObject);
            var gs = GameState.Instance;
            var sw = SwordigoDatabase.GetSword(gs.SwordTier);
            var ar = SwordigoDatabase.GetArmor(gs.ArmorTier);

            MakeText("Summary", gearContentRoot, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -18), new Vector2(580, 56),
                $"Sword: {sw.Name} (DMG {gs.GetSwordDamage()})   •   Armor: {ar.Name}\nPotions: {gs.HealthPotions} ([H] to drink)   •   Mageblade Shards: {gs.MagebladeShards}", 16, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);

            // 3x3 Trinket Sockets
            MakeText("SocketsTitle", gearContentRoot, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -82), new Vector2(540, 26),
                $"Socketed — Sword: {gs.SwordTrinket} | Armor: {gs.ArmorTrinket} | Magic: {gs.MagicTrinket}", 15, new Color(1f, 0.88f, 0.45f), TextAnchor.MiddleCenter, FontStyle.Normal);

            TrinketSlot[] slots = { TrinketSlot.Sword, TrinketSlot.Armor, TrinketSlot.Magic };
            TrinketType[] types = { TrinketType.Fire, TrinketType.Ice, TrinketType.Shadow };

            for (int r = 0; r < 3; r++)
            {
                for (int c = 0; c < 3; c++)
                {
                    TrinketSlot slot = slots[r];
                    TrinketType ttype = types[c];
                    bool owned = gs.OwnedTrinkets.Contains(ttype);
                    Color btnCol = owned ? SwordigoDatabase.GetTrinket(ttype).Color * 0.72f : new Color(0.22f, 0.22f, 0.26f);
                    string label = owned ? $"{ttype} → {slot}" : $"{ttype} (Locked)";
                    var btn = MakeButton($"Sock_{r}_{c}", gearContentRoot, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                        new Vector2((c - 1) * 186f, -138f - r * 58f), new Vector2(174, 46), btnCol, label, 14, Color.white);
                    btn.onClick.AddListener(() =>
                    {
                        gs.SocketTrinket(slot, ttype);
                        PopulateGear();
                    });
                }
            }
        }

        public void OpenShopModal()
        {
            CloseAllModals();
            PopulateShop();
            shopModal.SetActive(true);
            SetPaused(true);
        }

        private void PopulateShop()
        {
            foreach (Transform c in shopContentRoot) Destroy(c.gameObject);
            var gs = GameState.Instance;
            MakeText("Gold", shopContentRoot, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -14), new Vector2(520, 30), $"Your Soul Shards: {gs.SoulShards}", 18, new Color(0.45f, 0.9f, 1f), TextAnchor.MiddleCenter, FontStyle.Bold);

            AddShopRow(0, "Iron Sword (Tier 2)", 50, gs.SwordTier >= 2, () => { if (gs.SpendShards(50)) gs.EquipSwordIfBetter(2); PopulateShop(); });
            AddShopRow(1, "Broad Sword (Tier 4)", 200, gs.SwordTier >= 4, () => { if (gs.SpendShards(200)) gs.EquipSwordIfBetter(4); PopulateShop(); });
            AddShopRow(2, "Plate Armor (50% DMG)", 300, gs.ArmorTier >= 2, () => { if (gs.SpendShards(300)) gs.EquipArmor(2); PopulateShop(); });
            AddShopRow(3, "Trinket of Fire (+40%)", 150, gs.OwnedTrinkets.Contains(TrinketType.Fire), () => { if (gs.SpendShards(150)) gs.AcquireTrinket(TrinketType.Fire); PopulateShop(); });
            AddShopRow(4, "Health Potion", 25, false, () => { if (gs.SpendShards(25)) { gs.HealthPotions++; gs.Toast("Bought Health Potion!"); } PopulateShop(); });
        }

        private void AddShopRow(int index, string name, int cost, bool owned, UnityEngine.Events.UnityAction onBuy)
        {
            var btn = MakeButton("ShopItem_" + index, shopContentRoot, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -66f - index * 54f), new Vector2(490, 44), owned ? new Color(0.28f, 0.30f, 0.32f) : new Color(0.24f, 0.52f, 0.24f),
                owned ? $"{name} — OWNED" : $"{name}  —  {cost} Shards", 16, Color.white);
            if (!owned) btn.onClick.AddListener(onBuy);
        }

        public void CloseAllModals()
        {
            if (levelUpModal != null) levelUpModal.SetActive(false);
            if (mapModal != null) mapModal.SetActive(false);
            if (gearModal != null) gearModal.SetActive(false);
            if (shopModal != null) shopModal.SetActive(false);
            SetPaused(false);
        }

        private void SetPaused(bool p)
        {
            if (PlayerController.Instance != null) PlayerController.Instance.IsPausedByUI = p;
        }

        // UI Builder Helpers
        private GameObject MakePanel(string name, Vector2 size, Color color)
        {
            var img = MakeImage(name, canvas.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size, color);
            return img.gameObject;
        }

        private Image MakeImage(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 posOrMin, Vector2 sizeOrMax, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            if (aMin == aMax)
            {
                rt.anchoredPosition = posOrMin;
                rt.sizeDelta = sizeOrMax;
            }
            else
            {
                rt.offsetMin = posOrMin;
                rt.offsetMax = sizeOrMax;
            }
            var img = go.AddComponent<Image>();
            img.color = color;
            return img;
        }

        private Text MakeText(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 posOrMin, Vector2 sizeOrMax, string txt, int fontSize, Color color, TextAnchor align, FontStyle style)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            if (aMin == aMax)
            {
                rt.anchoredPosition = posOrMin;
                rt.sizeDelta = sizeOrMax;
            }
            else
            {
                rt.offsetMin = posOrMin;
                rt.offsetMax = sizeOrMax;
            }
            var t = go.AddComponent<Text>();
            t.font = uiFont;
            t.text = txt;
            t.fontSize = fontSize;
            t.color = color;
            t.alignment = align;
            t.fontStyle = style;
            t.raycastTarget = false;
            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            return t;
        }

        private Button MakeButton(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 size, Color bgColor, string label, int fontSize, Color textColor)
        {
            var img = MakeImage(name, parent, aMin, aMax, pos, size, bgColor);
            var btn = img.gameObject.AddComponent<Button>();
            if (!string.IsNullOrEmpty(label))
            {
                MakeText("Label", img.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, label, fontSize, textColor, TextAnchor.MiddleCenter, FontStyle.Bold);
            }
            return btn;
        }

        private void AddHoldTrigger(GameObject go, UnityEngine.Events.UnityAction onDown, UnityEngine.Events.UnityAction onUp)
        {
            var trigger = go.AddComponent<EventTrigger>();
            var downEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            downEntry.callback.AddListener(_ => onDown());
            trigger.triggers.Add(downEntry);

            var upEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
            upEntry.callback.AddListener(_ => onUp());
            trigger.triggers.Add(upEntry);

            var exitEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            exitEntry.callback.AddListener(_ => onUp());
            trigger.triggers.Add(exitEntry);
        }
    }
}
