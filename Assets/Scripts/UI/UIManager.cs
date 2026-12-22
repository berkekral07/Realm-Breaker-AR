using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RealmBreaker
{
    /// <summary>
    /// Tüm UI: ana menü, HUD (puan, can, yetenekler, boss barı), hasar sayıları, toast bildirimleri,
    /// sonuç ekranı. Tamamen kodla kurulur (Inspector bağımlılığı yok).
    /// </summary>
    public sealed class UIManager : MonoBehaviour
    {
        static UIManager _instance;
        public static UIManager Instance => _instance;
        public bool IsReady { get; private set; }

        GameManager _game;
        GameEvents _events;
        ScoreManager _score;

        Canvas _canvas;
        TextMeshProUGUI _scoreText;
        TextMeshProUGUI _phaseText;
        Image _playerHealthFill;
        TextMeshProUGUI _playerHealthText;
        Image _bossHealthFill;
        GameObject _bossBarRoot;
        TextMeshProUGUI _bossLabel;
        TextMeshProUGUI _toastText;
        GameObject _toastRoot;
        GameObject _menuRoot;
        GameObject _hudRoot;
        GameObject _resultRoot;
        TextMeshProUGUI _resultTitle;
        TextMeshProUGUI _resultStats;
        TextMeshProUGUI _waveText;

        readonly AbilityButton[] _abilityButtons = new AbilityButton[3];
        AbilityType _selected;

        float _toastUntil;
        Coroutine _toastCo;
        readonly List<GameObject> _floatingTexts = new List<GameObject>();

        void Awake()
        {
            if (_instance != null && _instance != this) { Destroy(gameObject); return; }
            _instance = this;
            _game = GameManager.Instance;
            if (_game == null) _game = FindFirstObjectByType<GameManager>();
            if (_game != null) { _events = _game.Events; _score = _game.Score; }
            FontSetup.Ensure();
            BuildCanvas();
            BuildMenu();
            BuildHUD();
            BuildResults();
            HookEvents();
            IsReady = true;
            ShowMenu();
            if (_events != null) _events.RaiseToast("Hoş geldiniz! Oyuna Başla'ya basın.");
        }

        void OnDestroy()
        {
            UnhookEvents();
            if (_instance == this) _instance = null;
        }

        // ---------- KURULUM ----------

        void BuildCanvas()
        {
            var canvasGo = new GameObject("UI_Canvas");
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 100;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            FontSetup.Ensure();

            var esGo = new GameObject("EventSystem");
            esGo.transform.SetParent(transform, false);
            var es = esGo.AddComponent<EventSystem>();
            esGo.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            var mod = esGo.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            if (mod != null)
            {
                try { mod.AssignDefaultActions(); } catch { }
            }
        }

        void BuildMenu()
        {
            _menuRoot = Panel("MenuRoot", _canvas.transform, fullScreen: true, Palette.UiDark);
            _menuRoot.AddComponent<VerticalLayoutGroup>().padding = new RectOffset(40, 40, 60, 60);
            var vlg = _menuRoot.GetComponent<VerticalLayoutGroup>();
            vlg.childControlWidth = true; vlg.childControlHeight = true;

            var title = Label(_menuRoot.transform, "REALM BREAKER", 96, Palette.UiAccent);
            title.alignment = TextAlignmentOptions.Center;
            var sub = Label(_menuRoot.transform, "Portal kapanmadan dünyayı kurtar!", 34, Palette.UiText);
            sub.alignment = TextAlignmentOptions.Center;

            var start = Button(_menuRoot.transform, "OYUNA BAŞLA", OnStartClicked, Palette.Purple);
            var how = Button(_menuRoot.transform, "NASIL OYNANIR?", OnHowClicked, new Color(0.16f, 0.12f, 0.28f, 1f));
            var settings = Button(_menuRoot.transform, "AYARLAR", OnSettingsClicked, new Color(0.10f, 0.08f, 0.18f, 1f));
            LayoutButton(start); LayoutButton(how); LayoutButton(settings);

            var hint = Label(_menuRoot.transform,
                "Kamera iznini verin, zemini tarayın,\nekrana dokunarak portalı yerleştirin.\n1/2/3 tuşları (veya butonlar) yetenek seçer; tıklama ile ateşleyin.", 26,
                new Color(0.75f, 0.72f, 0.9f, 1f));
            hint.alignment = TextAlignmentOptions.Center;
            _menuRoot.SetActive(true);
        }

        void BuildHUD()
        {
            _hudRoot = new GameObject("HUDRoot");
            _hudRoot.transform.SetParent(_canvas.transform, false);
            var hudRt = _hudRoot.AddComponent<RectTransform>();
            hudRt.anchorMin = Vector2.zero; hudRt.anchorMax = Vector2.one;
            hudRt.offsetMin = Vector2.zero; hudRt.offsetMax = Vector2.zero;

            // Üst bar: puan + aşama
            var topPanel = Panel("TopBar", _hudRoot.transform, false, Palette.UiDark);
            var topRt = topPanel.GetComponent<RectTransform>();
            topRt.anchorMin = new Vector2(0f, 1f); topRt.anchorMax = new Vector2(1f, 1f);
            topRt.pivot = new Vector2(0.5f, 1f);
            topRt.sizeDelta = new Vector2(0f, 170f);
            topRt.offsetMin = new Vector2(0f, -170f); topRt.offsetMax = Vector2.zero;

            var topImg = topPanel.GetComponent<Image>();
            if (topImg != null) topImg.raycastTarget = false;
            _scoreText = Label(topPanel.transform, "PUAN: 0", 52, Palette.UiText);
            Anchor(_scoreText.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(8f, 0f), new Vector2(520f, 90f));
            _scoreText.alignment = TextAlignmentOptions.Left;

            _phaseText = Label(topPanel.transform, "AŞAMA 1", 40, Palette.UiAccent);
            Anchor(_phaseText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 22f), new Vector2(360f, 60f));
            _phaseText.alignment = TextAlignmentOptions.Center;

            _waveText = Label(topPanel.transform, "TARAMA", 30, new Color(0.8f, 0.78f, 1f, 1f));
            Anchor(_waveText.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-180f, 22f), new Vector2(340f, 60f));
            _waveText.alignment = TextAlignmentOptions.Right;

            // Oyuncu canı çubuğu (üstte ikinci satır)
            _playerHealthText = Label(topPanel.transform, "CAN 100", 30, Palette.UiText);
            Anchor(_playerHealthText.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(8f, -48f), new Vector2(200f, 44f));
            _playerHealthText.alignment = TextAlignmentOptions.Left;

            var hpBg = Bar(topPanel.transform, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(210f, -48f), new Vector2(260f, 22f), new Color(0.15f, 0.06f, 0.2f, 0.9f));
            _playerHealthFill = BarFill(hpBg.transform, Palette.Red);

            // Boss can çubuğu (sadece boss aşamasında)
            _bossBarRoot = new GameObject("BossBar");
            _bossBarRoot.transform.SetParent(_hudRoot.transform, false);
            var bossBg = Bar(_bossBarRoot.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -210f), new Vector2(720f, 36f), new Color(0.2f, 0.03f, 0.08f, 0.92f));
            _bossHealthFill = BarFill(bossBg.transform, Palette.Red);
            _bossLabel = Label(_bossBarRoot.transform, "BOSS: BÜYÜK LEECHABORN", 32, Palette.Magenta);
            Anchor(_bossLabel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -182f), new Vector2(720f, 44f));
            _bossLabel.alignment = TextAlignmentOptions.Center;
            _bossBarRoot.SetActive(false);

            // Toast (orta mesaj)
            _toastRoot = Panel("Toast", _hudRoot.transform, false, Palette.UiPanel);
            var toastRt = _toastRoot.GetComponent<RectTransform>();
            toastRt.anchorMin = new Vector2(0.15f, 0.72f); toastRt.anchorMax = new Vector2(0.85f, 0.72f);
            toastRt.pivot = new Vector2(0.5f, 0.5f);
            toastRt.sizeDelta = new Vector2(0f, 110f);
            _toastText = Label(_toastRoot.transform, "", 36, Palette.UiText);
            _toastText.alignment = TextAlignmentOptions.Center;
            _toastText.enableWordWrapping = true;
            AnchStretch(_toastText.rectTransform);
            var toastImg = _toastRoot.GetComponent<Image>();
            if (toastImg != null) toastImg.raycastTarget = false;
            _toastRoot.SetActive(false);

            // Yetenek butonları (sol alt üçgen - baş parmak bölgesi)
            var abilityArea = new GameObject("Abilities");
            abilityArea.transform.SetParent(_hudRoot.transform, false);
            var aRt = abilityArea.AddComponent<RectTransform>();
            aRt.anchorMin = new Vector2(0f, 0f); aRt.anchorMax = new Vector2(0f, 0f);
            aRt.pivot = new Vector2(0f, 0f);
            aRt.sizeDelta = new Vector2(420f, 380f);
            aRt.offsetMin = new Vector2(24f, 24f);
            var hlg = abilityArea.AddComponent<HorizontalLayoutGroup>();
            hlg.childAlignment = TextAnchor.LowerLeft;
            hlg.spacing = 16f;
            hlg.padding = new RectOffset(0, 0, 0, 0);
            // Note: çocukları BottomLeft hizaya almak için VerticalLayout aşağıda kullanılıyor; yatay yerine dikey üçgen simülasyonu:
            // Basit ve güvenilir: üç buton yatay
            _abilityButtons[0] = CreateAbilityButton(abilityArea.transform, AbilityType.PurpleBolt, "MOR", Palette.Purple, "25 hasar");
            _abilityButtons[1] = CreateAbilityButton(abilityArea.transform, AbilityType.Freeze, "DONDUR", Palette.Cyan, "3.5 sn");
            _abilityButtons[2] = CreateAbilityButton(abilityArea.transform, AbilityType.Blast, "PATLA", Palette.Red, "55 hasar");
            // Blok engelleme: ekran tıklamalarının butonlardan geçmemesi için her butonda Image raycast target zaten var.

            // Ateş butonu (sağ alt büyük)
            var fire = Button(_hudRoot.transform, "ATEŞ", OnFireClicked, new Color(0.45f, 0.12f, 0.12f, 0.95f));
            var fireRt = fire.GetComponent<RectTransform>();
            fireRt.anchorMin = new Vector2(1f, 0f); fireRt.anchorMax = new Vector2(1f, 0f);
            fireRt.pivot = new Vector2(1f, 0f);
            fireRt.sizeDelta = new Vector2(240f, 240f);
            fireRt.offsetMin = new Vector2(-264f, 24f); fireRt.offsetMax = new Vector2(-24f, 264f);
            var fireTxt = fire.GetComponentInChildren<TextMeshProUGUI>();
            if (fireTxt != null) fireTxt.fontSize = 44f;

            _hudRoot.SetActive(false);
        }

        void BuildResults()
        {
            _resultRoot = Panel("ResultRoot", _canvas.transform, true, Palette.UiDark);
            var v = _resultRoot.AddComponent<VerticalLayoutGroup>();
            v.childAlignment = TextAnchor.MiddleCenter;
            v.spacing = 24f; v.padding = new RectOffset(40, 40, 40, 40);
            _resultTitle = Label(_resultRoot.transform, "ZAFER!", 84, Palette.UiAccent);
            _resultTitle.alignment = TextAlignmentOptions.Center;
            _resultStats = Label(_resultRoot.transform, "", 36, Palette.UiText);
            _resultStats.alignment = TextAlignmentOptions.Center;
            var again = Button(_resultRoot.transform, "TEKRAR OYNA", OnRestartClicked, Palette.Purple);
            var menu = Button(_resultRoot.transform, "ANA MENÜ", OnMenuClicked, new Color(0.16f, 0.12f, 0.28f, 1f));
            LayoutButton(again); LayoutButton(menu);
            _resultRoot.SetActive(false);
        }

        // ---------- OLAYLAR ----------

        void HookEvents()
        {
            if (_events == null) return;
            _events.PhaseChanged += OnPhaseChanged;
            _events.PlayerHealthChanged += OnPlayerHealth;
            _events.MonsterHealthChanged += OnMonsterHealth;
            _events.BossPhaseChanged += OnBossPhase;
            _events.AbilitySelected += OnAbilitySelected;
            _events.AbilityCooldownChanged += OnAbilityCooldown;
            _events.ToastRequested += ShowToast;
            _events.DamageNumberRequested += OnDamageNumber;
            if (_score != null) _score.ScoreChanged += OnScoreChanged;
        }

        void UnhookEvents()
        {
            if (_events == null) return;
            _events.PhaseChanged -= OnPhaseChanged;
            _events.PlayerHealthChanged -= OnPlayerHealth;
            _events.MonsterHealthChanged -= OnMonsterHealth;
            _events.BossPhaseChanged -= OnBossPhase;
            _events.AbilitySelected -= OnAbilitySelected;
            _events.AbilityCooldownChanged -= OnAbilityCooldown;
            _events.ToastRequested -= ShowToast;
            _events.DamageNumberRequested -= OnDamageNumber;
            if (_score != null) _score.ScoreChanged -= OnScoreChanged;
        }

        // ---------- BUTON İŞLEMLERİ ----------

        void OnStartClicked()
        {
            AudioBank.Play("click");
            if (_game == null) _game = GameManager.Instance;
            _menuRoot.SetActive(false);
            _hudRoot.SetActive(true);
            UpdateBossBarVisibility();
            if (_game != null) _game.StartGame();
        }

        void OnHowClicked()
        {
            AudioBank.Play("click");
            ShowToast("Zemini tarayın, portalı yerleştirin.\nMor: hızlı atış • Mavi: dondurma • Kırmızı: alan patlaması.\nKristalleri kırın (+5), yaratıkları yok edin, boss'u yenin!");
        }

        void OnSettingsClicked()
        {
            AudioBank.Play("click");
            ShowToast("Ayarlar: GameConfig Inspector'dan düzenlenebilir.\nEditörde XR Simulation ile masaüstü testi yapılabilir.");
        }

        void OnRestartClicked()
        {
            AudioBank.Play("click");
            _resultRoot.SetActive(false);
            _hudRoot.SetActive(true);
            if (_game != null) _game.StartGame();
        }

        void OnMenuClicked()
        {
            AudioBank.Play("click");
            _resultRoot.SetActive(false);
            _hudRoot.SetActive(false);
            ShowMenu();
            if (GameManager.Instance != null)
                GameManager.Instance.StartGame(); // fazi menüye döndürmek için; portal yeniden kurulurken tarama moduna döner
        }

        void OnFireClicked()
        {
            AudioBank.Play("click");
            if (_game == null) return;
            // Ekran ortasına ateş (editör/masaüstü kolaylığı)
            _game.SelectAbility(_selected);
            Vector2 center = new Vector2(Screen.width * 0.5f, Screen.height * 0.55f);
            // GameInput akışı var; burada doğrudan gauntlet tetikle (cooldown kontrolü gauntlet'te)
            var gauntlet = GauntletController.Instance;
            if (gauntlet != null && _game.IsPlaying)
            {
                switch (_selected)
                {
                    case AbilityType.PurpleBolt: gauntlet.FirePurple(center); break;
                    case AbilityType.Freeze: gauntlet.FireFreeze(center); break;
                    case AbilityType.Blast: gauntlet.FireBlast(center); break;
                }
            }
        }

        AbilityButton CreateAbilityButton(Transform parent, AbilityType type, string title, Color color, string sub)
        {
            var go = new GameObject("Ability_" + type);
            go.transform.SetParent(parent, false);
            go.SetActive(true);
            var rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(150f, 150f);
            var le = go.AddComponent<LayoutElement>();
            le.preferredWidth = 150f; le.preferredHeight = 150f;
            var img = go.AddComponent<Image>();
            img.color = new Color(color.r, color.g, color.b, 0.88f);
            img.raycastTarget = true;
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;

            var titleTxt = Label(go.transform, title, 30, Palette.UiText);
            titleTxt.alignment = TextAlignmentOptions.Center;
            Anchor(titleTxt.rectTransform, new Vector2(0.5f, 0.62f), new Vector2(0.5f, 0.62f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(140f, 44f));
            var subTxt = Label(go.transform, sub, 20, new Color(1f, 1f, 1f, 0.85f));
            subTxt.alignment = TextAlignmentOptions.Center;
            Anchor(subTxt.rectTransform, new Vector2(0.5f, 0.32f), new Vector2(0.5f, 0.32f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(140f, 36f));
            var cdTxt = Label(go.transform, "", 34, Palette.UiText);
            cdTxt.alignment = TextAlignmentOptions.Center;
            cdTxt.gameObject.SetActive(false);
            cdTxt.rectTransform.anchorMin = Vector2.zero; cdTxt.rectTransform.anchorMax = Vector2.one;
            cdTxt.rectTransform.offsetMin = Vector2.zero; cdTxt.rectTransform.offsetMax = Vector2.zero;

            var ab = new AbilityButton { type = type, root = go, image = img, title = titleTxt, sub = subTxt, cooldownText = cdTxt, baseColor = color };
            btn.onClick.AddListener(() => OnAbilityButtonClicked(type));
            return ab;
        }

        void OnAbilityButtonClicked(AbilityType type)
        {
            AudioBank.Play("click", 0.7f);
            _selected = type;
            if (_game != null) _game.SelectAbility(type);
            RefreshAbilitySelection();
        }

        void RefreshAbilitySelection()
        {
            foreach (var b in _abilityButtons)
            {
                if (b.root == null) continue;
                bool sel = b.type == _selected;
                if (b.image != null)
                {
                    var c = b.baseColor;
                    b.image.color = sel ? new Color(1f, 1f, 1f, 0.98f) : new Color(c.r, c.g, c.b, 0.75f);
                }
                if (b.title != null) b.title.color = sel ? Color.white : new Color(0.85f, 0.85f, 0.9f, 1f);
            }
        }

        // ---------- OLAY YANITLARI ----------

        void OnPhaseChanged(GamePhase phase)
        {
            if (_phaseText == null) return;
            switch (phase)
            {
                case GamePhase.Menu: _phaseText.text = "MENÜ"; break;
                case GamePhase.Scanning: _phaseText.text = "TARAMA"; break;
                case GamePhase.Stage1: _phaseText.text = "AŞAMA 1"; break;
                case GamePhase.Stage2: _phaseText.text = "AŞAMA 2"; break;
                case GamePhase.Boss: _phaseText.text = "SON SAVAŞ"; break;
                case GamePhase.Victory: _phaseText.text = "ZAFER"; break;
                case GamePhase.Defeat: _phaseText.text = "YENİLGİ"; break;
            }
            if (_waveText != null)
            {
                _waveText.text = phase == GamePhase.Scanning ? "ZEMİNİ TARAYIN" :
                                 phase == GamePhase.Boss ? "BOSS" :
                                 phase.ToString().ToUpperInvariant();
            }
            UpdateBossBarVisibility();
            if (phase == GamePhase.Victory || phase == GamePhase.Defeat)
            {
                Invoke(nameof(ShowResults), 0.9f);
            }
            if (phase == GamePhase.Menu) ShowMenu();
        }

        void UpdateBossBarVisibility()
        {
            if (_bossBarRoot == null || _game == null) return;
            bool show = _game.Phase == GamePhase.Boss;
            _bossBarRoot.SetActive(show);
        }

        void OnPlayerHealth(int current, int max)
        {
            if (_playerHealthFill != null)
            {
                float r = max > 0 ? (float)current / max : 0f;
                _playerHealthFill.fillAmount = Mathf.Clamp01(r);
                _playerHealthFill.color = r > 0.5f ? Palette.Red : (r > 0.25f ? new Color(1f, 0.5f, 0.15f, 1f) : new Color(1f, 0.12f, 0.12f, 1f));
            }
            if (_playerHealthText != null) _playerHealthText.text = "CAN " + current;
        }

        void OnMonsterHealth(MonsterType type, float current, float max)
        {
            if (type != MonsterType.Boss) return;
            if (_bossHealthFill != null)
                _bossHealthFill.fillAmount = max > 0f ? Mathf.Clamp01(current / max) : 0f;
            UpdateBossBarVisibility();
        }

        void OnBossPhase(float normalized)
        {
            if (_bossHealthFill != null) _bossHealthFill.fillAmount = Mathf.Clamp01(normalized);
            if (_bossLabel != null && normalized < 0.35f)
                _bossLabel.text = "BOSS ÖFKELİ!";
        }

        void OnAbilitySelected(AbilityType type)
        {
            _selected = type;
            RefreshAbilitySelection();
        }

        void OnAbilityCooldown(AbilityType type, float remaining, float total)
        {
            int idx = (int)type;
            if (idx < 0 || idx >= _abilityButtons.Length) return;
            var b = _abilityButtons[idx];
            if (b == null || b.cooldownText == null) return;
            if (remaining > 0.01f)
            {
                b.cooldownText.gameObject.SetActive(true);
                b.cooldownText.text = remaining.ToString("0.0");
                if (b.image != null)
                {
                    var c = b.baseColor;
                    float ready = total > 0f ? 1f - remaining / total : 1f;
                    b.image.color = Color.Lerp(new Color(0.18f, 0.16f, 0.26f, 0.92f), c, ready);
                }
            }
            else
            {
                b.cooldownText.gameObject.SetActive(false);
                RefreshAbilitySelection();
            }
        }

        void OnScoreChanged(int total, int delta)
        {
            if (_scoreText != null) _scoreText.text = "PUAN: " + total;
            if (delta != 0 && _scoreText != null)
            {
                if (_scorePulseCo != null) StopCoroutine(_scorePulseCo);
                _scorePulseCo = StartCoroutine(ScorePulse(delta));
            }
        }

        IEnumerator ScorePulse(int delta)
        {
            if (_scoreText == null) yield break;
            Color baseCol = Palette.UiText;
            _scoreText.color = Palette.UiAccent;
            _scoreText.transform.localScale = Vector3.one * 1.08f;
            yield return new WaitForSeconds(0.22f);
            if (_scoreText != null)
            {
                _scoreText.color = baseCol;
                _scoreText.transform.localScale = Vector3.one;
            }
        }

        Coroutine _scorePulseCo;

        public void ShowToast(string msg)
        {
            if (_toastRoot == null || _toastText == null) return;
            _toastText.text = msg;
            _toastRoot.SetActive(true);
            if (_toastCo != null) StopCoroutine(_toastCo);
            _toastCo = StartCoroutine(ToastTimer());
        }

        IEnumerator ToastTimer()
        {
            yield return new WaitForSeconds(3.2f);
            if (_toastRoot != null) _toastRoot.SetActive(false);
        }

        void OnDamageNumber(Vector3 worldPos)
        {
            var cam = _game != null ? _game.ArCamera : Camera.main;
            if (cam == null || _canvas == null) return;
            Vector3 sp = cam.WorldToScreenPoint(worldPos);
            if (sp.z < 0f) return;
            var go = new GameObject("DmgNum");
            go.transform.SetParent(_canvas.transform, false);
            var rt = go.AddComponent<RectTransform>();
            rt.position = sp;
            rt.sizeDelta = new Vector2(140f, 60f);
            var txt = go.AddComponent<TextMeshProUGUI>();
            txt.text = "-25";
            txt.fontSize = 40f;
            txt.color = Palette.UiAccent;
            txt.alignment = TextAlignmentOptions.Center;
            txt.raycastTarget = false;
            FontSetup.Apply(txt);
            _floatingTexts.Add(go);
            StartCoroutine(FloatUp(go));
        }

        IEnumerator FloatUp(GameObject go)
        {
            float t = 0f;
            Vector3 start = go.transform.position;
            while (t < 1f && go != null)
            {
                t += Time.deltaTime * 1.8f;
                go.transform.position = start + Vector3.up * (t * 60f);
                var txt = go.GetComponent<TextMeshProUGUI>();
                if (txt != null) txt.alpha = 1f - t;
                yield return null;
            }
            if (go != null)
            {
                _floatingTexts.Remove(go);
                Destroy(go);
            }
        }

        void ShowResults()
        {
            if (_resultRoot == null || _score == null || _game == null) return;
            bool victory = _game.Phase == GamePhase.Victory;
            _resultTitle.text = victory ? "ZAFER!" : "YENİLGİ";
            _resultTitle.color = victory ? Palette.UiAccent : Palette.Red;
            var st = _score.Stats;
            _resultStats.text =
                "Toplam Puan: " + _score.Total + "\n\n" +
                "Küçük yaratık: " + st.smallKilled + "\n" +
                "Büyük yaratık: " + st.largeKilled + "\n" +
                "Kırılan kristal: " + st.crystalsBroken + "\n" +
                "Boss yenildi: " + (st.bossKilled > 0 ? "EVET" : "HAYIR");
            _resultRoot.SetActive(true);
            _hudRoot.SetActive(false);
            AudioBank.Play(victory ? "victory" : "defeat", 0.6f);
        }

        void ShowMenu()
        {
            if (_menuRoot != null) _menuRoot.SetActive(true);
            if (_hudRoot != null) _hudRoot.SetActive(false);
            if (_resultRoot != null) _resultRoot.SetActive(false);
            RefreshAbilitySelection();
        }

        // ---------- YARDIMCILAR ----------

        GameObject Panel(string name, Transform parent, bool fullScreen, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            if (fullScreen)
            {
                rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            }
            var img = go.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = true;
            return go;
        }

        TextMeshProUGUI Label(Transform parent, string text, float size, Color color)
        {
            var go = new GameObject("Label");
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            var txt = go.AddComponent<TextMeshProUGUI>();
            txt.text = text;
            txt.fontSize = size;
            txt.color = color;
            txt.raycastTarget = false;
            FontSetup.Apply(txt);
            go.name = "Label_" + text;
            return txt;
        }

        Button Button(Transform parent, string text, UnityEngine.Events.UnityAction onClick, Color bg)
        {
            var go = new GameObject("Btn_" + text);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(520f, 110f);
            var img = go.AddComponent<Image>();
            img.color = bg;
            img.raycastTarget = true;
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(onClick);
            var txt = Label(go.transform, text, 40, Palette.UiText);
            txt.alignment = TextAlignmentOptions.Center;
            txt.raycastTarget = false;
            AnchStretch(txt.rectTransform);
            txt.fontSize = 40f;
            return btn;
        }

        void LayoutButton(Button b)
        {
            if (b == null) return;
            var le = b.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = 520f; le.preferredHeight = 110f;
            le.minWidth = 320f;
        }

        Image Bar(Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 size, Color bg)
        {
            var go = new GameObject("Bar");
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.color = bg;
            img.raycastTarget = false;
            return img;
        }

        Image BarFill(Transform parent, Color fillColor)
        {
            var go = new GameObject("Fill");
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(3f, 3f); rt.offsetMax = new Vector2(-3f, -3f);
            var img = go.AddComponent<Image>();
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillOrigin = 0;
            img.fillAmount = 1f;
            img.color = fillColor;
            img.raycastTarget = false;
            return img;
        }

        static void Anchor(RectTransform rt, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = pivot;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
        }

        static void AnchStretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(12f, 6f); rt.offsetMax = new Vector2(-12f, -6f);
        }

        sealed class AbilityButton
        {
            public AbilityType type;
            public GameObject root;
            public Image image;
            public TextMeshProUGUI title;
            public TextMeshProUGUI sub;
            public TextMeshProUGUI cooldownText;
            public Color baseColor;
        }
    }

    public static class FontSetup
    {
        static TMP_FontAsset _font;
        public static TMP_FontAsset Font => _font;

        public static void Ensure()
        {
            if (_font != null) return;
            // TMP Essential Resources yoksa sistem fontu fallback
            var sys = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (sys == null) sys = Resources.GetBuiltinResource<Font>("Arial.ttf");
            if (sys != null)
            {
                try { _font = TMP_FontAsset.CreateFontAsset(sys, 90, 9, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic); } catch { }
            }
            // Varsayılan TMP ayarı fontu da denenebilir
            if (_font == null)
            {
                try { _font = TMP_Settings.defaultFontAsset; } catch { }
            }
        }

        public static void Apply(TextMeshProUGUI txt)
        {
            if (txt == null) return;
            if (_font != null) txt.font = _font;
        }
    }
}
