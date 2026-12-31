using System.Collections.Generic;
using BroccoliBunnyStudios.Extensions;
using BroccoliBunnyStudios.Managers;
using BroccoliBunnyStudios.Panel;
using BroccoliBunnyStudios.Sound;
using Cinemachine;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using ProjectRuntime.Managers;
using TMPro;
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
        private GameObject PanelParent { get; set; }

        [field: SerializeField]
        private Button SettingsButton { get; set; }

        [field: SerializeField]
        private List<Button> LevelSelectButtons { get; set; }

        [field: SerializeField, Header("Button Sprites")]
        private Sprite ActiveButtonSprite { get; set; }

        [field: SerializeField]
        private Sprite InactiveButtonSprite { get; set; }

        [field: SerializeField, Header("Sfxes")]
        private AudioPlaybackInfo ButtonClickSfx { get; set; }

        // Internal Variables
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

            //this._numberOfWorlds = DWorld.GetAllData().Data.Count;
            //this.SettingsButton.OnClick(() => this.OnSettingsButtonClick().Forget());
            //for (var i = 0; i < this.LevelSelectButtons.Count; i++)
            //{
            //    var temp = i + 1; // Neccessary to create temp variable for the closure function
            //    this.LevelSelectButtons[i].OnClick(() => this.OnLevelSelectButtonClick(temp).Forget());
            //}
            //this.PreviousAreaButton.OnClick(() => this.OnPreviousAreaButtonClick().Forget());
            //this.NextAreaButton.OnClick(() => this.OnNextAreaButtonClick().Forget());
            //this.CinematicButton.OnClick(() => this.OnCinematicButtonClick().Forget());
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
            var currentLevelProgress = UserSaveDataManager.Instance.GetCurrentWorldProgress();
            Debug.Log($"Loading current save world level: {currentLevelProgress}");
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

        #endregion
    }
}
