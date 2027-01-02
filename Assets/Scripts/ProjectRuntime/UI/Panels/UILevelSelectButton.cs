using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectRuntime.UI
{
    public class UILevelSelectButton : MonoBehaviour
    {
        [field: SerializeField, Header("Scene References")]
        private Image FrameImage { get; set; }

        [field: SerializeField]
        public Button Button { get; private set; }

        [field: SerializeField]
        private TextMeshProUGUI LevelTMP { get; set; }

        [field: SerializeField]
        private GameObject LockIconObject { get; set; }

        [field: SerializeField, Header("Sprites")]
        private Sprite LockedFrame { get; set; }

        [field: SerializeField]
        private Sprite UnlockedFrame { get; set; }

        private int _level;

        public void Init(int level)
        {
            this._level = level;
            this.LevelTMP.text = level.ToString();
        }

        // Called on PnlHome to lock to unlock the button
        public void RefreshUI(int currentProgress)
        {
            var isUnlocked = currentProgress >= this._level;
            this.FrameImage.sprite = isUnlocked && currentProgress > this._level
                ? this.UnlockedFrame : this.LockedFrame;
            this.Button.interactable = isUnlocked;
            this.LevelTMP.gameObject.SetActive(isUnlocked);
            this.LockIconObject.SetActive(!isUnlocked);
        }
    }
}