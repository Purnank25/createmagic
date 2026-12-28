using System;
using UnityEngine;
using UnityEngine.UI;
using Swordigo.Core;
using Swordigo.Player;

namespace Swordigo.UI
{
    /// <summary>
    /// Atmospheric story dialogue box + Ending Epilogue Scroll for Chapters 1–9.
    /// </summary>
    public class StoryDialogueUI : MonoBehaviour
    {
        private GameObject panel;
        private Text speakerText;
        private Text bodyText;
        private Image accentBar;
        private Action onCloseCallback;

        private GameObject epiloguePanel;
        private Font uiFont;

        public void Build(Transform canvasRoot, Font font)
        {
            uiFont = font;

            // Dialogue Box (lower-center so the world stays visible behind it)
            panel = new GameObject("StoryDialoguePanel", typeof(RectTransform));
            panel.transform.SetParent(canvasRoot, false);
            var rt = panel.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, -155f);
            rt.sizeDelta = new Vector2(880f, 200f);
            panel.AddComponent<Image>().color = new Color(0.08f, 0.06f, 0.05f, 0.95f);

            var aGo = new GameObject("AccentBar", typeof(RectTransform));
            aGo.transform.SetParent(panel.transform, false);
            var aRt = aGo.GetComponent<RectTransform>();
            aRt.anchorMin = new Vector2(0, 1); aRt.anchorMax = new Vector2(1, 1);
            aRt.offsetMin = new Vector2(0, -6); aRt.offsetMax = Vector2.zero;
            accentBar = aGo.AddComponent<Image>();
            accentBar.color = new Color(0.95f, 0.78f, 0.30f);

            speakerText = MakeText("Speaker", panel.transform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(28, -46), new Vector2(-28, -12), "Speaker", 22, new Color(1f, 0.86f, 0.38f), TextAnchor.MiddleLeft, FontStyle.Bold);
            bodyText = MakeText("Body", panel.transform, new Vector2(0, 0), new Vector2(1, 1), new Vector2(28, 52), new Vector2(-28, -50), "", 18, new Color(0.96f, 0.93f, 0.86f), TextAnchor.UpperLeft, FontStyle.Normal);

            var btnGo = new GameObject("ContinueBtn", typeof(RectTransform));
            btnGo.transform.SetParent(panel.transform, false);
            var bRt = btnGo.GetComponent<RectTransform>();
            bRt.anchorMin = bRt.anchorMax = new Vector2(1, 0);
            bRt.anchoredPosition = new Vector2(-104, 30);
            bRt.sizeDelta = new Vector2(168, 40);
            btnGo.AddComponent<Image>().color = new Color(0.62f, 0.44f, 0.14f);
            var btn = btnGo.AddComponent<Button>();
            btn.onClick.AddListener(CloseDialogue);
            MakeText("Lbl", btnGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, "CONTINUE", 15, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);

            panel.SetActive(false);

            // Epilogue Scroll
            epiloguePanel = new GameObject("EpilogueScroll", typeof(RectTransform));
            epiloguePanel.transform.SetParent(canvasRoot, false);
            var eRt = epiloguePanel.GetComponent<RectTransform>();
            eRt.anchorMin = eRt.anchorMax = new Vector2(0.5f, 0.5f);
            eRt.anchoredPosition = Vector2.zero;
            eRt.sizeDelta = new Vector2(820f, 440f);
            epiloguePanel.AddComponent<Image>().color = new Color(0.92f, 0.85f, 0.68f, 0.98f);

            MakeText("EpiTitle", epiloguePanel.transform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(24, -70), new Vector2(-24, -20), "EPILOGUE — THE ARCH-SCRIBE", 28, new Color(0.24f, 0.12f, 0.04f), TextAnchor.MiddleCenter, FontStyle.Bold);
            MakeText("EpiBody", epiloguePanel.transform, new Vector2(0, 0), new Vector2(1, 1), new Vector2(46, 90), new Vector2(-46, -84),
                "When the Master of Chaos dissolved, the dark ink staining the kingdom faded from stone and sky alike. " +
                "Peace returned to the realm, and the Overseer's monopoly over magic collapsed alongside him.\n\n" +
                "The King summoned the young Scribe to Florennum and offered him the title of Protector of the Kingdom — and Grand Arch-Scribe of the realm. " +
                "Yet he declined the throne's honors, tucked his Grimoire beneath his arm, and returned to live out his days in the quiet woods of Cairnwood Village.",
                20, new Color(0.18f, 0.10f, 0.04f), TextAnchor.MiddleCenter, FontStyle.Italic);

            var eBtnGo = new GameObject("CloseEpi", typeof(RectTransform));
            eBtnGo.transform.SetParent(epiloguePanel.transform, false);
            var ebRt = eBtnGo.GetComponent<RectTransform>();
            ebRt.anchorMin = ebRt.anchorMax = new Vector2(0.5f, 0);
            ebRt.anchoredPosition = new Vector2(0, 44);
            ebRt.sizeDelta = new Vector2(220, 44);
            eBtnGo.AddComponent<Image>().color = new Color(0.32f, 0.18f, 0.08f);
            var eBtn = eBtnGo.AddComponent<Button>();
            eBtn.onClick.AddListener(() => { epiloguePanel.SetActive(false); if (PlayerController.Instance != null) PlayerController.Instance.IsPausedByUI = false; });
            MakeText("Lbl", eBtnGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, "RETURN TO KINGDOM", 15, new Color(1f, 0.92f, 0.65f), TextAnchor.MiddleCenter, FontStyle.Bold);

            epiloguePanel.SetActive(false);

            if (GrimoireSystem.Instance != null)
            {
                GrimoireSystem.Instance.OnDialogueRequested += OpenDialogue;
                GrimoireSystem.Instance.OnEpilogueRequested += OpenEpilogue;
            }
        }

        private void OnDestroy()
        {
            if (GrimoireSystem.Instance != null)
            {
                GrimoireSystem.Instance.OnDialogueRequested -= OpenDialogue;
                GrimoireSystem.Instance.OnEpilogueRequested -= OpenEpilogue;
            }
        }

        private void OpenDialogue(string speaker, string body, Color accent, Action onClose)
        {
            speakerText.text = speaker;
            bodyText.text = body;
            accentBar.color = accent;
            onCloseCallback = onClose;
            panel.SetActive(true);
            if (PlayerController.Instance != null) PlayerController.Instance.IsPausedByUI = true;
        }

        private void CloseDialogue()
        {
            panel.SetActive(false);
            if (PlayerController.Instance != null) PlayerController.Instance.IsPausedByUI = false;
            var cb = onCloseCallback;
            onCloseCallback = null;
            cb?.Invoke();
        }

        private void OpenEpilogue()
        {
            panel.SetActive(false);
            epiloguePanel.SetActive(true);
            if (PlayerController.Instance != null) PlayerController.Instance.IsPausedByUI = true;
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
    }
}
