using Reactor.Utilities;
using Reactor.Utilities.Attributes;
using System.Collections;
using Il2CppInterop.Runtime.Attributes;
using TownOfUs.Options;
using TMPro;
using UnityEngine;


namespace TownOfUs.Modules.DraftMode
{

    [RegisterInIl2Cpp]
    public sealed class DraftRecapScreen(IntPtr ip) : MonoBehaviour(ip)
    {
        private const float DisplaySeconds = 5f;
        private const float FadeSeconds    = 0.35f;

        private static DraftRecapScreen _instance;
        private Action _onComplete;

        private GameObject      _bgOverlay;
        private GameObject      _backdropArt;
        private SpriteRenderer  _backdropWashRenderer;
        private SpriteRenderer  _backdropHorizonRenderer;
        private readonly List<SpriteRenderer> _backdropBeamRenderers     = new();
        private readonly List<SpriteRenderer> _backdropParticleRenderers = new();
        private readonly List<Vector3>        _backdropParticleBasePos   = new();
        private float _animTime;

        private GameObject  _textRoot;
        private TextMeshPro _headerText;
        private GameObject _cardsRoot;

        public static void Show(
            List<(int slot, string label, string colorHex, string icon)> entries,
            DraftRecapMode mode,
            Action onComplete = null!)
        {
            if (entries == null || entries.Count == 0)
            {
                onComplete?.Invoke();
                return;
            }
            EnsureExists();
            _instance._onComplete = onComplete;
            _instance.BuildContent(entries, mode);
            Coroutines.Start(_instance.CoDisplay());
        }

        private void Awake()
        {
            _instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null!;
        }

        private void Update()
        {
            if (_backdropArt == null || !_backdropArt.activeSelf) return;

            _animTime += Time.deltaTime;
            float pulse = (Mathf.Sin(_animTime * 1.7f) + 1f) * 0.5f;

            _backdropWashRenderer?.color = new Color(0f, 0.78f, 1f,
                    0.09f + pulse * 0.07f);

            for (int i = 0; i < _backdropBeamRenderers.Count; i++)
            {
                var beam = _backdropBeamRenderers[i];
                if (beam == null) continue;
                float dir = (i == 0) ? -1f : 1f;
                beam.color = new Color(beam.color.r, beam.color.g, beam.color.b,
                    0.08f + pulse * 0.06f);
                beam.transform.localPosition = new Vector3(
                    dir * (2.8f + Mathf.Sin(_animTime * 0.55f + i) * 0.35f),
                    Mathf.Cos(_animTime * 0.42f + i) * 0.18f,
                    beam.transform.localPosition.z);
            }

            _backdropHorizonRenderer?.color = new Color(0f, 0.95f, 1f, 0.18f + pulse * 0.08f);

            for (int i = 0; i < _backdropParticleRenderers.Count; i++)
            {
                var p = _backdropParticleRenderers[i];
                if (p == null) continue;
                var basePos = _backdropParticleBasePos[i];
                float spd = 0.2f + (i % 3) * 0.15f;
                p.transform.localPosition = basePos + new Vector3(
                    Mathf.Sin(_animTime * spd + i) * 0.08f,
                    Mathf.Cos(_animTime * spd * 1.2f + i) * 0.08f,
                    0f);
            }
        }

        private static void EnsureExists()
        {
            if (_instance != null) return;
            var go = new GameObject("DraftRecapScreen");
            DontDestroyOnLoad(go);
            go.AddComponent<DraftRecapScreen>();
        }

        private void BuildUI()
        {
            if (HudManager.Instance == null) return;

            var cam   = Camera.main;
            float camH = cam != null ? cam.orthographicSize * 2f : 6f;
            float camW = camH * ((float)Screen.width / Screen.height);

            _bgOverlay = new GameObject("DraftRecapBg");
            _bgOverlay.transform.SetParent(HudManager.Instance.transform, false);
            _bgOverlay.transform.localPosition = new Vector3(0f, 0f, 1f);

            var bgSr              = _bgOverlay.AddComponent<SpriteRenderer>();
            bgSr.sprite = MakeWhiteSprite();
            bgSr.color = new Color(0f, 0f, 0f, 1f);
            bgSr.sortingLayerName = "UI";
            bgSr.sortingOrder = 500;
            _bgOverlay.transform.localScale = new Vector3(camW, camH, 1f);
            _bgOverlay.SetActive(false);

            BuildBackdropArt(camW, camH);

            _textRoot = new GameObject("DraftRecapTextRoot");
            _textRoot.transform.SetParent(HudManager.Instance.transform, false);
            _textRoot.transform.localPosition = new Vector3(0f, 0f, -20f);

            var headerGo = new GameObject("RecapHeader");
            headerGo.transform.SetParent(_textRoot.transform, false);
            headerGo.transform.localPosition = new Vector3(0f, 2.65f, 0f);

            _headerText = headerGo.AddComponent<TextMeshPro>();
            CopyFont(_headerText);
            _headerText.fontSize = 4f;
            _headerText.alignment = TextAlignmentOptions.Center;
            _headerText.enableWordWrapping = false;
            _headerText.color = new Color(0.2f, 0.85f, 1f);
            _headerText.text = $"<b>{MiraLocaleManager.Get("TouDraftRecapHeader", "DRAFT RECAP")}</b>";
            ApplySortingOrder(_headerText, 520);

            _textRoot.SetActive(false);
        }

        private void BuildBackdropArt(float camW, float camH)
        {
            _backdropArt = new GameObject("DraftRecapBackdropArt");
            _backdropArt.transform.SetParent(HudManager.Instance.transform, false);
            _backdropArt.transform.localPosition = new Vector3(0f, 0f, 0.85f);

            _backdropWashRenderer = MakeArtSprite(
                "RecapWash",
                new Vector3(0f, 0.02f, 0.03f),
                new Vector3(camW * 0.98f, camH * 0.42f, 1f),
                MakeSoftGlowSprite(),
                new Color(0f, 0.78f, 1f, 0.12f), 501);

            var leftBeam = MakeArtSprite(
                "RecapBeamLeft",
                new Vector3(-camW * 0.34f, -0.02f, 0.01f),
                new Vector3(camW * 0.13f, camH * 0.82f, 1f),
                MakeSoftGlowSprite(),
                new Color(1f, 0.82f, 0.12f, 0.12f), 502);
            leftBeam.transform.localRotation = Quaternion.Euler(0f, 0f, -13f);
            _backdropBeamRenderers.Add(leftBeam);

            var rightBeam = MakeArtSprite(
                "RecapBeamRight",
                new Vector3(camW * 0.34f, -0.02f, 0.01f),
                new Vector3(camW * 0.13f, camH * 0.82f, 1f),
                MakeSoftGlowSprite(),
                new Color(0.72f, 0.42f, 1f, 0.10f), 502);
            rightBeam.transform.localRotation = Quaternion.Euler(0f, 0f, 13f);
            _backdropBeamRenderers.Add(rightBeam);

            _backdropHorizonRenderer = MakeArtSprite(
                "RecapHorizon",
                new Vector3(0f, -camH * 0.18f, 0f),
                new Vector3(camW * 0.82f, 0.055f, 1f),
                MakeSoftGlowSprite(),
                new Color(0f, 0.95f, 1f, 0.22f), 503);

            for (int i = 0; i < 6; i++)
            {
                float x = Mathf.Sin(i * 1.77f) * camW * 0.42f;
                float y = Mathf.Cos(i * 1.31f) * camH * 0.28f;
                var p = MakeArtSprite(
                    "RecapParticle",
                    new Vector3(x, y, -0.02f),
                    Vector3.one * (0.035f + (i % 3) * 0.012f),
                    MakeSoftGlowSprite(),
                    new Color(0.5f, 0.95f, 1f, 0.20f), 504);
                _backdropParticleRenderers.Add(p);
                _backdropParticleBasePos.Add(p.transform.localPosition);
            }

            _backdropArt.SetActive(false);
        }

        private SpriteRenderer MakeArtSprite(string name, Vector3 pos, Vector3 scale,
            Sprite sprite, Color color, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_backdropArt.transform, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            var sr              = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingLayerName = "UI";
            sr.sortingOrder = order;
            return sr;
        }

        [HideFromIl2Cpp]
        private void BuildContent(
            List<(int slot, string label, string colorHex, string icon)> entries,
            DraftRecapMode mode)
        {

            if (_textRoot == null) BuildUI();
            if (_textRoot == null) return;

            if (_cardsRoot != null) MiraAPI.Utilities.Extensions.DeepDestroy(_cardsRoot, false);

            _headerText.text = $"<b>{MiraLocaleManager.Get("TouDraftRecapHeader", "DRAFT RECAP")}</b>  <size=60%><color=#88FFFF>({MiraLocaleManager.Get($"TouOptionDraftDisplayEnum{mode}", mode.ToString())})</color></size>";

            _cardsRoot = Instantiate(TouAssets.RoleSelectionGame.LoadAsset(), _textRoot.transform);
            _cardsRoot.transform.localPosition = Vector3.zero;
            _cardsRoot.transform.Find("Status")?.gameObject.SetActive(false);

            var rolePrefab = _cardsRoot.transform.Find("RoleCardHolder").gameObject;
            var rolesHolder = _cardsRoot.transform.Find("Roles");
            var layout = rolesHolder.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            layout?.enabled = false;

            var sorted = entries.OrderBy(e => e.slot).ToList();
            int columns = sorted.Count <= 4 ? Math.Max(1, sorted.Count) : Math.Min(5, (sorted.Count + 1) / 2);
            int rows = Mathf.CeilToInt(sorted.Count / (float)columns);
            float fit = Mathf.Min(1.5f, 3f / rows, 6f / columns);
            float cardScale = 0.47f * Mathf.Sqrt(fit);

            for (int i = 0; i < sorted.Count; i++)
            {
                var (slot, label, colorHex, icon) = sorted[i];

                var playerLabel = MiraLocaleManager.Get("TouDraftPlayerNumberLabel", "Player #<num>").Replace("<num>", slot.ToString("D2", System.Globalization.CultureInfo.InvariantCulture));

                if (!ColorUtility.TryParseHtmlString($"#{colorHex}", out var color))
                {
                    MiscUtils.LogInfo(Events.TownOfUsEventHandlers.LogLevel.Warning,
                        $"[DraftRecapScreen] Invalid recap color for slot {slot}: {colorHex}");
                    color = Color.white;
                }

                var button = DraftScreenController.CreateCard(
                    rolePrefab, rolesHolder,
                    label, playerLabel,
                    TouRoleIcons.RandomAny,
                    i, sorted.Count, color, Color.white,
                    cardScale, true);
                button.enabled = false;

                var card = button.transform;
                var holder = card.parent;

                int row = i / columns;
                int cardsInRow = Math.Min(columns, sorted.Count - row * columns);
                holder.localPosition = new Vector3(
                    (i % columns - (cardsInRow - 1) * 0.5f) * 1.3f * fit,
                    ((rows - 1) * 0.5f - row) * 1.6f * fit - 0.1f,
                    0f);

                var roleImage = card.GetChild(1);
                roleImage.gameObject.SetActive(false);

                var iconText = Instantiate(card.GetChild(2).GetComponent<TextMeshPro>(), card);
                iconText.rectTransform.sizeDelta = new Vector2(2.8f, 2.8f);
                iconText.margin = Vector4.zero;
                iconText.alignment = TextAlignmentOptions.Center;
                iconText.color = Color.white;
                iconText.fontSizeMax = 40f;
                iconText.text = icon;
                iconText.transform.localPosition = roleImage.localPosition + new Vector3(0.25f, 0f, 0f);

                foreach (var sr in holder.GetComponentsInChildren<SpriteRenderer>(true))
                    sr.sortingOrder = 510;
                foreach (var tmp in holder.GetComponentsInChildren<TMP_Text>(true))
                    ApplySortingOrder(tmp.Cast<TextMeshPro>(), 515);

                Coroutines.Start(DraftScreenController.CoAnimateCardRevealSequence(
                    card, holder, i % columns, sorted.Count, cardScale,
                    Mathf.Min(i, 7) * DraftScreenController.DraftCardRevealStaggerSeconds));
            }
        }

        [HideFromIl2Cpp]
        private IEnumerator CoDisplay()
        {
            _bgOverlay?.SetActive(true);
            _backdropArt?.SetActive(true);
            _textRoot?.SetActive(true);

            yield return CoFadeText(0f, 1f, FadeSeconds);
            yield return new WaitForSeconds(DisplaySeconds);
            yield return CoFadeText(1f, 0f, FadeSeconds);

            _bgOverlay?.SetActive(false);
            _backdropArt?.SetActive(false);
            _textRoot?.SetActive(false);

            CleanupUI();

            var callback = _onComplete;
            _onComplete = null!;

            MiraAPI.Utilities.Extensions.DeepDestroy(gameObject, true);
            callback?.Invoke();
        }

        [HideFromIl2Cpp]
        private IEnumerator CoFadeText(float from, float to, float duration)
        {

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;

                SetAlpha(Mathf.Lerp(from, to, t));

                yield return null;
            }
            SetAlpha(to);
        }

        private void SetAlpha(float alpha)
        {
            if (_textRoot == null) return;

            foreach (var sr in _textRoot.GetComponentsInChildren<SpriteRenderer>(true))
                sr.color = new Color(sr.color.r, sr.color.g, sr.color.b, alpha);
            foreach (var tmp in _textRoot.GetComponentsInChildren<TMP_Text>(true))
                tmp.alpha = alpha;
        }

        private void CleanupUI()
        {
            if (_backdropArt != null) { MiraAPI.Utilities.Extensions.DeepDestroy(_backdropArt, false); _backdropArt = null!; }
            if (_bgOverlay != null) { MiraAPI.Utilities.Extensions.DeepDestroy(_bgOverlay, false); _bgOverlay = null!; }
            if (_textRoot != null) { MiraAPI.Utilities.Extensions.DeepDestroy(_textRoot, false); _textRoot = null!; }
            _cardsRoot = null!;

            _backdropBeamRenderers.Clear();
            _backdropParticleRenderers.Clear();
            _backdropParticleBasePos.Clear();
            _backdropWashRenderer = null!;
            _backdropHorizonRenderer = null!;
            _headerText = null!;

            MiraAPI.Utilities.Extensions.ClearGarbageCollector();
        }

        private static void CopyFont(TextMeshPro tmp)
        {
            if (tmp == null) return;

            var sourceText = HudManager.Instance?.TaskPanel?.taskText;
            if (sourceText == null) return;

            try
            {
                var font = sourceText.font;
                if (font != null)
                    tmp.font = font;

                var material = sourceText.fontMaterial;
                if (material != null)
                    tmp.fontMaterial = material;
            }
            catch (Exception e)
            {
                MiscUtils.LogInfo(Events.TownOfUsEventHandlers.LogLevel.Warning,
                    $"[DraftRecapScreen] CopyFont failed, falling back to default font: {e.Message}");
            }
        }

        private static void ApplySortingOrder(TextMeshPro tmp, int order)
        {
            var r = tmp.GetComponent<Renderer>();
            if (r != null) { r.sortingLayerName = "UI"; r.sortingOrder = order; }
        }

        private static Sprite _softGlowSprite;
        private static Sprite MakeSoftGlowSprite()
        {
            if (_softGlowSprite != null) return _softGlowSprite;
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.hideFlags = HideFlags.HideAndDontSave;
            var px = new Color[size * size];
            var center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            float radius = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), center) / radius;
                    float a = Mathf.Clamp01(1f - d);
                    a = a * a * (3f - 2f * a);
                    px[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            _softGlowSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            _softGlowSprite.hideFlags = HideFlags.HideAndDontSave;
            return _softGlowSprite;
        }

        private static Sprite _whiteSprite;
        private static Sprite MakeWhiteSprite()
        {
            if (_whiteSprite != null) return _whiteSprite;
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            tex.hideFlags = HideFlags.HideAndDontSave;
            var px = new Color[16];
            for (int i = 0; i < 16; i++) px[i] = Color.white;
            tex.SetPixels(px);
            tex.Apply();
            _whiteSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
            _whiteSprite.hideFlags = HideFlags.HideAndDontSave;
            return _whiteSprite;
        }
    }
}

