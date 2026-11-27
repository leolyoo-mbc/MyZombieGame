using FleshToFuel.Core;
using FleshToFuel.Entities;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FleshToFuel.UI
{
    /// <summary>
    /// Event-driven HUD displaying phase, wave, wall HP, battery/blackout, escape progress,
    /// speed toggles (1x/2x/3x), and Victory/Defeat overlays.
    /// </summary>
    public class GameHUD : MonoBehaviour
    {
        [Header("Top Status")]
        [SerializeField] private TMP_Text phaseWaveText;
        [SerializeField] private TMP_Text resourcesText;
        [SerializeField] private Image wallBarFill;
        [SerializeField] private TMP_Text wallText;
        [SerializeField] private Image batteryBarFill;
        [SerializeField] private TMP_Text batteryText;
        [SerializeField] private Image escapeBarFill;
        [SerializeField] private TMP_Text escapeText;
        [SerializeField] private GameObject blackoutBanner;

        [Header("Speed Controls")]
        [SerializeField] private GameObject speedPanel;
        [SerializeField] private Button speed1xButton;
        [SerializeField] private Button speed2xButton;
        [SerializeField] private Button speed3xButton;

        [Header("End Screen")]
        [SerializeField] private GameObject endPanel;
        [SerializeField] private TMP_Text endTitleText;
        [SerializeField] private Button restartButton;

        [Header("Scene Lighting")]
        [SerializeField] private Light mainDirectionalLight;

        private Color _normalLightColor = new Color(1f, 0.96f, 0.88f, 1f);
        private Color _blackoutLightColor = new Color(0.95f, 0.2f, 0.2f, 1f);

        public void WireUI(
            TMP_Text phaseWave, TMP_Text resources,
            Image wallFill, TMP_Text wallTxt,
            Image batFill, TMP_Text batTxt,
            Image escFill, TMP_Text escTxt,
            GameObject blackout,
            GameObject spdPanel, Button b1x, Button b2x, Button b3x,
            GameObject endPnl, TMP_Text endTitle, Button restartBtn,
            Light dirLight)
        {
            phaseWaveText = phaseWave;
            resourcesText = resources;
            wallBarFill = wallFill;
            wallText = wallTxt;
            batteryBarFill = batFill;
            batteryText = batTxt;
            escapeBarFill = escFill;
            escapeText = escTxt;
            blackoutBanner = blackout;
            speedPanel = spdPanel;
            speed1xButton = b1x;
            speed2xButton = b2x;
            speed3xButton = b3x;
            endPanel = endPnl;
            endTitleText = endTitle;
            restartButton = restartBtn;
            mainDirectionalLight = dirLight;
        }

        private void Start()
        {
            if (speed1xButton != null) speed1xButton.onClick.AddListener(() => GameManager.Instance?.SetWaveSpeed(1f));
            if (speed2xButton != null) speed2xButton.onClick.AddListener(() => GameManager.Instance?.SetWaveSpeed(2f));
            if (speed3xButton != null) speed3xButton.onClick.AddListener(() => GameManager.Instance?.SetWaveSpeed(3f));
            if (restartButton != null) restartButton.onClick.AddListener(() => GameManager.Instance?.RestartGame());

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnStateChanged += HandleStateChanged;
                GameManager.Instance.OnWaveChanged += _ => RefreshAll();
                GameManager.Instance.OnSpeedChanged += _ => RefreshSpeedHighlight();

                if (GameManager.Instance.Resources != null)
                {
                    GameManager.Instance.Resources.OnResourcesChanged += RefreshResources;
                    GameManager.Instance.Resources.OnBlackoutChanged += HandleBlackoutChanged;
                }

                if (GameManager.Instance.BaseHealth != null)
                {
                    GameManager.Instance.BaseHealth.OnHealthChanged += HandleHealthChanged;
                }
            }

            RefreshAll();
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.PrepPhase)
            {
                RefreshResources();
            }
        }

        private void RefreshAll()
        {
            if (GameManager.Instance == null) return;
            HandleStateChanged(GameManager.Instance.CurrentState);
            RefreshResources();
            if (GameManager.Instance.BaseHealth != null)
            {
                HandleHealthChanged(GameManager.Instance.BaseHealth.CurrentHP, GameManager.Instance.BaseHealth.MaxHP);
            }
            if (GameManager.Instance.Resources != null)
            {
                HandleBlackoutChanged(GameManager.Instance.Resources.IsBlackout);
            }
            RefreshSpeedHighlight();
        }

        private void HandleStateChanged(GameState state)
        {
            if (phaseWaveText != null && GameManager.Instance != null)
            {
                string phaseLabel = state == GameState.PrepPhase ? "PREP PHASE (WASD)" :
                                    state == GameState.WavePhase ? "WAVE IN PROGRESS" :
                                    state == GameState.Victory ? "VICTORY" : "DEFEAT";
                phaseWaveText.text = $"WAVE {GameManager.Instance.CurrentWave}  |  {phaseLabel}";
            }

            if (speedPanel != null)
                speedPanel.SetActive(state == GameState.WavePhase);

            if (endPanel != null)
            {
                bool isEnd = state == GameState.Victory || state == GameState.Defeat;
                endPanel.SetActive(isEnd);
                if (isEnd && endTitleText != null)
                {
                    endTitleText.text = state == GameState.Victory
                        ? "ESCAPE ROCKET CHARGED!\nYOU SURVIVED!"
                        : "BASE WALL DESTROYED!\nGAME OVER";
                }
            }
        }

        private void HandleHealthChanged(float current, float max)
        {
            if (wallBarFill != null) wallBarFill.fillAmount = max > 0f ? current / max : 0f;
            if (wallText != null) wallText.text = $"WALL {current:F0}/{max:F0}";
        }

        private void RefreshResources()
        {
            var res = GameManager.Instance != null ? GameManager.Instance.Resources : null;
            if (res == null) return;

            if (batteryBarFill != null) batteryBarFill.fillAmount = res.MaxBattery > 0f ? res.BaseBattery / res.MaxBattery : 0f;
            if (batteryText != null) batteryText.text = $"BATTERY {res.BaseBattery:F0}/{res.MaxBattery:F0}";

            if (escapeBarFill != null) escapeBarFill.fillAmount = res.EscapeTarget > 0f ? res.EscapeEnergy / res.EscapeTarget : 0f;
            if (escapeText != null) escapeText.text = $"ESCAPE {res.EscapeEnergy:F0}%";

            if (resourcesText != null)
            {
                int maxCrew = GameManager.Instance.Config != null ? GameManager.Instance.Config.maxSurvivors : 4;
                resourcesText.text = $"SCRAP: {res.Scrap}   |   CARRIED BIO: {res.CarriedBiomass:F0}   |   CREW: {SurvivorAgent.AllSurvivors.Count}/{maxCrew}";
            }
        }

        private void HandleBlackoutChanged(bool isBlackout)
        {
            if (blackoutBanner != null) blackoutBanner.SetActive(isBlackout);
            if (mainDirectionalLight != null)
            {
                mainDirectionalLight.color = isBlackout ? _blackoutLightColor : _normalLightColor;
            }
        }

        private void RefreshSpeedHighlight()
        {
            if (GameManager.Instance == null) return;
            float spd = GameManager.Instance.WaveSpeedMultiplier;
            SetBtnHighlight(speed1xButton, Mathf.Approximately(spd, 1f));
            SetBtnHighlight(speed2xButton, Mathf.Approximately(spd, 2f));
            SetBtnHighlight(speed3xButton, Mathf.Approximately(spd, 3f));
        }

        private void SetBtnHighlight(Button btn, bool active)
        {
            if (btn == null) return;
            var img = btn.GetComponent<Image>();
            if (img != null)
            {
                img.color = active ? new Color(0.25f, 0.78f, 0.45f, 1f) : new Color(0.22f, 0.25f, 0.30f, 1f);
            }
        }
    }
}
