using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Swordigo.Core;
using Swordigo.Player;

namespace Swordigo.UI
{
    /// <summary>
    /// Interactive Witch Hat Atelier–style Grimoire Drawing Canvas:
    /// Left page = Reference Sigil diagram & tabs (Projection, Rupture, Tether, Broken Rift, Master Seal).
    /// Right page = Real freehand enchanted parchment drawing canvas using Elemental Ink Pigments.
    /// Closing the ring activates normal spells; leaving it UNCLOSED opens the forbidden Dimension Rift!
    /// </summary>
    public class GrimoireCanvasUI : MonoBehaviour
    {
        private GameObject panel;
        private RawImage refImage;
        private RawImage drawImage;
        private Texture2D refTex;
        private Texture2D drawTex;
        private const int TexSize = 256;

        private Text titleText;
        private Text descText;
        private Text statusText;
        private Transform tabRoot;
        private Font uiFont;

        private SigilType currentSigil = SigilType.Projection;
        private bool isReforgeRitual = false;

        private bool isDrawing = false;
        private Vector2? lastDrawPx = null;
        private readonly List<Vector2> strokePoints = new List<Vector2>();
        private Vector2 firstPt;
        private Vector2 lastPt;

        public void Build(Transform canvasRoot, Font font)
        {
            uiFont = font;

            panel = new GameObject("GrimoireModal", typeof(RectTransform));
            panel.transform.SetParent(canvasRoot, false);
            var rt = panel.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(920f, 540f);
            // Leather book cover border
            panel.AddComponent<Image>().color = new Color(0.24f, 0.14f, 0.08f, 0.98f);

            // Warm parchment inner spread
            MakeRect("LeftPage", panel.transform, new Vector2(0, 0), new Vector2(0.5f, 1), new Vector2(18, 56), new Vector2(-4, -18), new Color(0.94f, 0.88f, 0.72f));
            MakeRect("RightPage", panel.transform, new Vector2(0.5f, 0), new Vector2(1, 1), new Vector2(4, 56), new Vector2(-18, -18), new Color(0.95f, 0.90f, 0.75f));

            // Title & Description (Left Page)
            titleText = MakeText("SigilTitle", panel.transform, new Vector2(0, 1), new Vector2(0.5f, 1), new Vector2(32, -56), new Vector2(-16, -24), "Projection Sigil", 22, new Color(0.22f, 0.12f, 0.04f), TextAnchor.MiddleCenter, FontStyle.Bold);

            var tabsGo = new GameObject("SigilTabs", typeof(RectTransform));
            tabsGo.transform.SetParent(panel.transform, false);
            var tRt = tabsGo.GetComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0, 1); tRt.anchorMax = new Vector2(0.5f, 1);
            tRt.offsetMin = new Vector2(28, -98); tRt.offsetMax = new Vector2(-14, -62);
            var hlg = tabsGo.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 6f; hlg.childForceExpandWidth = true; hlg.childForceExpandHeight = true;
            tabRoot = tRt;

            // Reference diagram texture (Left Page)
            refTex = new Texture2D(TexSize, TexSize, TextureFormat.RGBA32, false);
            var rGo = new GameObject("RefDiagram", typeof(RectTransform));
            rGo.transform.SetParent(panel.transform, false);
            var rRt = rGo.GetComponent<RectTransform>();
            rRt.anchorMin = rRt.anchorMax = new Vector2(0.25f, 0.5f);
            rRt.anchoredPosition = new Vector2(0f, 8f);
            rRt.sizeDelta = new Vector2(250f, 250f);
            refImage = rGo.AddComponent<RawImage>();
            refImage.texture = refTex;

            descText = MakeText("SigilDesc", panel.transform, new Vector2(0, 0), new Vector2(0.5f, 0), new Vector2(34, 68), new Vector2(-18, 162), "", 15, new Color(0.22f, 0.14f, 0.06f), TextAnchor.MiddleCenter, FontStyle.Italic);

            // Right Page: Drawing Canvas Header + Status
            MakeText("DrawHeader", panel.transform, new Vector2(0.5f, 1), new Vector2(1, 1), new Vector2(20, -56), new Vector2(-26, -24), "DRAW WITH YOUR RUNIC PEN", 19, new Color(0.22f, 0.12f, 0.04f), TextAnchor.MiddleCenter, FontStyle.Bold);

            drawTex = new Texture2D(TexSize, TexSize, TextureFormat.RGBA32, false);
            var dGo = new GameObject("DrawCanvas", typeof(RectTransform));
            dGo.transform.SetParent(panel.transform, false);
            var dRt = dGo.GetComponent<RectTransform>();
            dRt.anchorMin = dRt.anchorMax = new Vector2(0.75f, 0.5f);
            dRt.anchoredPosition = new Vector2(0f, 12f);
            dRt.sizeDelta = new Vector2(330f, 330f);
            drawImage = dGo.AddComponent<RawImage>();
            drawImage.texture = drawTex;
            AttachPointerHandlers(dGo, dRt);

            statusText = MakeText("Status", panel.transform, new Vector2(0.5f, 0), new Vector2(1, 0), new Vector2(22, 68), new Vector2(-22, 114), "Draw the sigil and enclose it in a ring...", 15, new Color(0.45f, 0.22f, 0.08f), TextAnchor.MiddleCenter, FontStyle.Bold);

            // Bottom buttons
            MakeButton("ClearBtn", panel.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-120, 28), new Vector2(150, 38), new Color(0.52f, 0.34f, 0.18f), "CLEAR INK", 14, Color.white, ClearCanvas);
            MakeButton("InscribeBtn", panel.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(56, 28), new Vector2(180, 38), new Color(0.18f, 0.54f, 0.26f), "INSCRIBE & CAST", 14, Color.white, TryInscribeAndCast);
            MakeButton("CloseBtn", panel.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-78, 28), new Vector2(118, 38), new Color(0.55f, 0.18f, 0.16f), "CLOSE", 14, Color.white, CloseCanvas);

            panel.SetActive(false);

            if (GrimoireSystem.Instance != null)
            {
                GrimoireSystem.Instance.OnCanvasRequested += OpenCanvas;
            }
        }

        private void OnDestroy()
        {
            if (GrimoireSystem.Instance != null)
            {
                GrimoireSystem.Instance.OnCanvasRequested -= OpenCanvas;
            }
        }

        public void OpenCanvas(SigilType focus, bool reforge)
        {
            isReforgeRitual = reforge;
            currentSigil = focus;
            panel.SetActive(true);
            if (PlayerController.Instance != null) PlayerController.Instance.IsPausedByUI = true;

            RebuildTabs();
            SelectSigil(focus);
        }

        public void CloseCanvas()
        {
            panel.SetActive(false);
            if (PlayerController.Instance != null) PlayerController.Instance.IsPausedByUI = false;
        }

        private void RebuildTabs()
        {
            foreach (Transform c in tabRoot) Destroy(c.gameObject);
            if (GrimoireSystem.Instance == null) return;

            SigilType[] order = { SigilType.Projection, SigilType.Rupture, SigilType.Tether, SigilType.Rift };
            foreach (var st in order)
            {
                bool unlocked = GrimoireSystem.Instance.UnlockedSigils.Contains(st);
                string shortName = st == SigilType.Projection ? "Force" : (st == SigilType.Rift ? "Rift*" : st.ToString());
                var go = new GameObject("Tab_" + st, typeof(RectTransform));
                go.transform.SetParent(tabRoot, false);
                go.AddComponent<Image>().color = unlocked ? new Color(0.32f, 0.22f, 0.12f) : new Color(0.55f, 0.50f, 0.42f);
                var btn = go.AddComponent<Button>();
                btn.interactable = unlocked;
                SigilType cap = st;
                btn.onClick.AddListener(() => SelectSigil(cap));
                MakeText("L", go.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, unlocked ? shortName : "Locked", 12, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            }
        }

        private void SelectSigil(SigilType sigil)
        {
            currentSigil = sigil;
            var def = GrimoireSystem.GetSigil(sigil);
            titleText.text = def.Name;
            descText.text = def.Description + "\n" + def.Hint;
            DrawReferenceDiagram(sigil);
            ClearCanvas();
        }

        private void ClearCanvas()
        {
            Color bg = new Color(0.98f, 0.94f, 0.82f, 1f);
            Color[] cols = new Color[TexSize * TexSize];
            for (int i = 0; i < cols.Length; i++) cols[i] = bg;
            drawTex.SetPixels(cols);

            // Subtle guiding circle outline on parchment
            Color guide = new Color(0.84f, 0.76f, 0.58f, 1f);
            var def = GrimoireSystem.GetSigil(currentSigil);
            int maxDeg = def.RequiresClosedRing ? 360 : 265;
            for (int a = 25; a < 25 + maxDeg; a += 2)
            {
                float rad = a * Mathf.Deg2Rad;
                int x = TexSize / 2 + Mathf.RoundToInt(Mathf.Cos(rad) * 92f);
                int y = TexSize / 2 + Mathf.RoundToInt(Mathf.Sin(rad) * 92f);
                StampDot(drawTex, x, y, 1, guide);
            }
            drawTex.Apply();

            strokePoints.Clear();
            lastDrawPx = null;
            statusText.text = def.RequiresClosedRing ? "Trace the sigil & CLOSE the ring to cast!" : "Leave a GAP in the ring to open the Rift!";
            statusText.color = new Color(0.45f, 0.22f, 0.08f);
        }

        private void DrawReferenceDiagram(SigilType sigil)
        {
            Color bg = new Color(0.90f, 0.83f, 0.66f, 1f);
            Color[] cols = new Color[TexSize * TexSize];
            for (int i = 0; i < cols.Length; i++) cols[i] = bg;
            refTex.SetPixels(cols);

            Color ink = sigil == SigilType.Rift ? new Color(0.75f, 0.12f, 0.16f) : new Color(0.18f, 0.28f, 0.62f);
            var def = GrimoireSystem.GetSigil(sigil);

            // Outer ring (closed or intentionally broken for Rift!)
            int startDeg = def.RequiresClosedRing ? 0 : 35;
            int endDeg = def.RequiresClosedRing ? 360 : 315;
            for (int a = startDeg; a < endDeg; a++)
            {
                float rad = a * Mathf.Deg2Rad;
                StampDot(refTex, TexSize / 2 + Mathf.RoundToInt(Mathf.Cos(rad) * 92f), TexSize / 2 + Mathf.RoundToInt(Mathf.Sin(rad) * 92f), 3, ink);
            }

            // Inner geometry
            int c = TexSize / 2;
            if (sigil == SigilType.Projection)
            {
                DrawLine(refTex, c - 48, c, c + 48, c, ink, 3);
                DrawLine(refTex, c + 12, c + 36, c + 48, c, ink, 3);
                DrawLine(refTex, c + 12, c - 36, c + 48, c, ink, 3);
            }
            else if (sigil == SigilType.Rupture)
            {
                DrawLine(refTex, c - 50, c, c + 50, c, ink, 3);
                DrawLine(refTex, c, c - 50, c, c + 50, ink, 3);
                DrawLine(refTex, c - 36, c - 36, c + 36, c + 36, ink, 2);
                DrawLine(refTex, c - 36, c + 36, c + 36, c - 36, ink, 2);
            }
            else if (sigil == SigilType.Tether)
            {
                for (int i = -1; i <= 1; i++)
                {
                    int cx = c + i * 32;
                    for (int a = 0; a < 360; a += 4)
                    {
                        float r = a * Mathf.Deg2Rad;
                        StampDot(refTex, cx + Mathf.RoundToInt(Mathf.Cos(r) * 20f), c + Mathf.RoundToInt(Mathf.Sin(r) * 14f), 2, ink);
                    }
                }
            }
            else if (sigil == SigilType.Rift)
            {
                DrawLine(refTex, c - 42, c + 42, c + 42, c - 42, ink, 3);
                DrawLine(refTex, c - 30, c - 35, c + 35, c + 25, ink, 2);
            }
            else // Master Seal
            {
                DrawLine(refTex, c, c + 78, c - 68, c - 40, ink, 3);
                DrawLine(refTex, c - 68, c - 40, c + 68, c - 40, ink, 3);
                DrawLine(refTex, c + 68, c - 40, c, c + 78, ink, 3);
                DrawLine(refTex, c, c - 78, c - 68, c + 40, ink, 2);
                DrawLine(refTex, c - 68, c + 40, c + 68, c + 40, ink, 2);
                DrawLine(refTex, c + 68, c + 40, c, c - 78, ink, 2);
            }
            refTex.Apply();
        }

        private void AttachPointerHandlers(GameObject go, RectTransform rt)
        {
            var trigger = go.AddComponent<EventTrigger>();

            void Add(EventTriggerType type, System.Action<BaseEventData> fn)
            {
                var e = new EventTrigger.Entry { eventID = type };
                e.callback.AddListener(d => fn(d));
                trigger.triggers.Add(e);
            }

            Add(EventTriggerType.PointerDown, d =>
            {
                isDrawing = true;
                lastDrawPx = null;
                HandleDraw((PointerEventData)d, rt);
            });
            Add(EventTriggerType.Drag, d =>
            {
                if (isDrawing) HandleDraw((PointerEventData)d, rt);
            });
            Add(EventTriggerType.PointerUp, d =>
            {
                isDrawing = false;
                lastDrawPx = null;
                EvaluateDrawing();
            });
        }

        private void HandleDraw(PointerEventData ped, RectTransform rt)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, ped.position, ped.pressEventCamera, out Vector2 local)) return;
            Vector2 norm = new Vector2((local.x / rt.rect.width) + 0.5f, (local.y / rt.rect.height) + 0.5f);
            if (norm.x < 0f || norm.x > 1f || norm.y < 0f || norm.y > 1f) return;

            Vector2 px = norm * (TexSize - 1);
            Color ink = GrimoireSystem.Instance != null ? GrimoireSystem.Instance.GetCurrentInkColor() : Color.cyan;
            if (currentSigil == SigilType.Rift) ink = new Color(0.92f, 0.14f, 0.18f);

            if (lastDrawPx.HasValue)
                DrawLine(drawTex, Mathf.RoundToInt(lastDrawPx.Value.x), Mathf.RoundToInt(lastDrawPx.Value.y), Mathf.RoundToInt(px.x), Mathf.RoundToInt(px.y), ink, 4);
            else
                StampDot(drawTex, Mathf.RoundToInt(px.x), Mathf.RoundToInt(px.y), 4, ink);

            drawTex.Apply();
            lastDrawPx = px;

            if (strokePoints.Count == 0) firstPt = px;
            lastPt = px;
            strokePoints.Add(px);
        }

        private bool EvaluateDrawing()
        {
            if (strokePoints.Count < 14)
            {
                statusText.text = "Keep drawing — sketch the circle around your glyph!";
                return false;
            }

            Vector2 center = Vector2.zero;
            foreach (var p in strokePoints) center += p;
            center /= strokePoints.Count;

            // Compute angular sector coverage (12 buckets of 30 degrees each)
            bool[] sectors = new bool[12];
            foreach (var p in strokePoints)
            {
                float ang = Mathf.Atan2(p.y - center.y, p.x - center.x) * Mathf.Rad2Deg;
                if (ang < 0f) ang += 360f;
                int b = Mathf.Clamp(Mathf.FloorToInt(ang / 30f), 0, 11);
                sectors[b] = true;
            }
            int covered = 0;
            foreach (var s in sectors) if (s) covered++;

            var def = GrimoireSystem.GetSigil(currentSigil);
            if (def.RequiresClosedRing)
            {
                bool ok = covered >= 8;
                statusText.text = ok ? "✓ RING CLOSED — Ready to Inscribe & Cast!" : $"Ring incomplete ({covered * 30}°/240°). Close the circle!";
                statusText.color = ok ? new Color(0.10f, 0.50f, 0.14f) : new Color(0.65f, 0.28f, 0.08f);
                return ok;
            }
            else
            {
                // Broken / Rift Circle: arc must cover >=120° AND stay intentionally unclosed (<=10 sectors)!
                bool ok = covered >= 4 && covered <= 10;
                statusText.text = ok ? "✓ BROKEN CIRCLE DETECTED — Rift ready!" : "Leave a visible GAP so the Rift circle stays OPEN!";
                statusText.color = ok ? new Color(0.75f, 0.10f, 0.14f) : new Color(0.65f, 0.28f, 0.08f);
                return ok;
            }
        }

        private void TryInscribeAndCast()
        {
            if (!EvaluateDrawing()) return;

            var gr = GrimoireSystem.Instance;
            if (gr == null) return;

            if (isReforgeRitual)
            {
                isReforgeRitual = false;
                CloseCanvas();
                GameState.Instance?.EquipSwordIfBetter(7); // Reforge The Mageblade!
                gr.SetQuest(QuestId.Q10_WorldsEnd);
                gr.ShowDialogue("Master (Spirit)",
                    "You are no longer my apprentice—you are an Arch-Scribe in your own right. My spirit can linger no more. Go south beneath Wellcliff Campsite, breach World's End Keep, and erase the Master of Chaos from this world. Farewell.",
                    new Color(1f, 0.85f, 0.25f));
                return;
            }

            var def = GrimoireSystem.GetSigil(currentSigil);
            gr.LastInscribedSigil = currentSigil;
            if (GameState.Instance != null)
            {
                GameState.Instance.UnlockedSpells.Add(def.LinkedSpell);
                GameState.Instance.EquippedSpell = def.LinkedSpell;
            }
            CloseCanvas();
            PlayerController.Instance?.TriggerSpell();
        }

        private void StampDot(Texture2D tex, int cx, int cy, int r, Color col)
        {
            for (int y = cy - r; y <= cy + r; y++)
            {
                if (y < 0 || y >= TexSize) continue;
                for (int x = cx - r; x <= cx + r; x++)
                {
                    if (x < 0 || x >= TexSize) continue;
                    if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r)
                        tex.SetPixel(x, y, col);
                }
            }
        }

        private void DrawLine(Texture2D tex, int x0, int y0, int x1, int y1, Color col, int r)
        {
            int steps = Mathf.Max(1, Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0)));
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                StampDot(tex, Mathf.RoundToInt(Mathf.Lerp(x0, x1, t)), Mathf.RoundToInt(Mathf.Lerp(y0, y1, t)), r, col);
            }
        }

        private GameObject MakeRect(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, Color col)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin; rt.anchorMax = aMax;
            rt.offsetMin = oMin; rt.offsetMax = oMax;
            go.AddComponent<Image>().color = col;
            return go;
        }

        private Text MakeText(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, string txt, int fontSize, Color col, TextAnchor align, FontStyle style)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin; rt.anchorMax = aMax;
            rt.offsetMin = oMin; rt.offsetMax = oMax;
            var t = go.AddComponent<Text>();
            t.font = uiFont; t.text = txt; t.fontSize = fontSize;
            t.color = col; t.alignment = align; t.fontStyle = style;
            t.raycastTarget = false;
            return t;
        }

        private void MakeButton(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 size, Color bg, string lbl, int fs, Color tc, UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = aMin;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            go.AddComponent<Image>().color = bg;
            go.AddComponent<Button>().onClick.AddListener(onClick);
            MakeText("L", go.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, lbl, fs, tc, TextAnchor.MiddleCenter, FontStyle.Bold);
        }
    }
}
