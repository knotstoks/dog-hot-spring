using BroccoliBunnyStudios.Extensions;
using BroccoliBunnyStudios.Managers;
using BroccoliBunnyStudios.Panel;
using BroccoliBunnyStudios.Sound;
using Cysharp.Threading.Tasks;
using ProjectRuntime.Managers;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectRuntime.UI.Panels
{
    public class PnlHome : MonoBehaviour
    {
        public static PnlHome Instance { get; private set; }

        // This is 0-indexed
        public static int AreaToTransition { get; set; } = -1;

        [field: SerializeField, Header("Scene References")]
        private GameObject LevelsParent { get; set; }

        [field: SerializeField]
        private GameObject CinematicsParent { get; set; }

        [field: SerializeField]
        private RectTransform LevelSelectButtonsParentRT { get; set; }

        [field: SerializeField]
        private Button LevelsButton { get; set; }

        [field: SerializeField]
        private Button CinematicsButton { get; set; }

        [field: SerializeField]
        private Button SettingsButton { get; set; }

        [field: SerializeField, Header("Prefabs")]
        private UILevelSelectButton UILevelSelectButtonPrefab { get; set; }

        [field: SerializeField, Header("Sfxes")]
        private AudioPlaybackInfo ButtonClickSfx { get; set; }

        // Internal Variables
        public List<UILevelSelectButton> LevelSelectButtons { get; private set; }
        private int _numberOfWorlds;
        private bool _isTransitioningScene;

        private void Awake()
        {
            PanelManager.Instance.FadeToBlackAsync(0f).Forget();

            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Debug.LogError("There are 2 or more PnlHomes in the scene");
            }

            this.LevelsParent.SetActive(true);
            this.CinematicsParent.SetActive(false);

            this._numberOfWorlds = DWorld.GetAllData().Data.Count;
            this.LevelsButton.OnClick(this.OnLevelsButtonClick);
            this.CinematicsButton.OnClick(this.OnCinematicsButtonClick);
            this.SettingsButton.OnClick(() => this.OnSettingsButtonClick().Forget());
        }

        private void Start()
        {
            this.Init().Forget();
        }

        private void OnDestroy()
        {
            Instance = null;
        }

        private async UniTaskVoid Init()
        {
            this.LevelSelectButtons = new();
            for (var i = 0; i < this._numberOfWorlds; i++)
            {
                var levelSelectButton = Instantiate(this.UILevelSelectButtonPrefab, this.LevelSelectButtonsParentRT);
                var temp = i + 1; // Neccessary to create temp variable for the closure function
                levelSelectButton.Init(temp);
                levelSelectButton.Button.OnClick(() => this.OnLevelSelectButtonClick(temp).Forget());
                this.LevelSelectButtons.Add(levelSelectButton);
            }

            this.OnUserProgressModified();

            PanelManager.Instance.FadeFromBlack().Forget();
        }

        private void OnUserProgressModified()
        {
            var currentProgress = UserSaveDataManager.Instance.GetCurrentWorldProgress();
            currentProgress = Mathf.Min(currentProgress, 100); // Hardcoded to max level 100
            Debug.Log($"Loading current save world level: {currentProgress}");

            foreach (var levelSelectButton in this.LevelSelectButtons)
            {
                levelSelectButton.RefreshUI(currentProgress);
            }
        }

        #region Button Click
        private async UniTaskVoid OnSettingsButtonClick()
        {
            if (this._isTransitioningScene)
            {
                return;
            }
            this._isTransitioningScene = true;
            SoundManager.Instance.PlayAudioPlaybackInfoAsync(this.ButtonClickSfx, false, Vector3.zero).Forget();

            PanelManager.Instance.SwitchCanvasToOverlay();
            var pnlSettings = await PanelManager.Instance.ShowAsync<PnlSettings>();
            await pnlSettings.WaitWhilePanelIsAlive();
            if (!this) return;
            PanelManager.Instance.SwitchCanvasToCamera();

            this._isTransitioningScene = false;
        }

        public async UniTaskVoid OnLevelSelectButtonClick(int level)
        {
            if (this._isTransitioningScene)
            {
                return;
            }
            this._isTransitioningScene = true;
            SoundManager.Instance.PlayAudioPlaybackInfoAsync(this.ButtonClickSfx, false, Vector3.zero).Forget();

            BattleManager.LevelIdToLoad = level;

            await PanelManager.Instance.FadeToBlackAsync();
            if (!this) return;

            SceneManager.Instance.LoadSceneAsync("ScGame").Forget();
        }

        private void OnLevelsButtonClick()
        {
            if (this._isTransitioningScene)
            {
                return;
            }
            SoundManager.Instance.PlayAudioPlaybackInfoAsync(this.ButtonClickSfx, false, Vector3.zero).Forget();

            this.CinematicsParent.SetActive(false);
            this.LevelsParent.SetActive(true);
        }

        private void OnCinematicsButtonClick()
        {
            if (this._isTransitioningScene)
            {
                return;
            }
            SoundManager.Instance.PlayAudioPlaybackInfoAsync(this.ButtonClickSfx, false, Vector3.zero).Forget();

            this.LevelsParent.SetActive(false);
            this.CinematicsParent.SetActive(true);
        }
        #endregion
    }
}
