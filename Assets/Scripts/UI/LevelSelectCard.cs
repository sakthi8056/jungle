using UnityEngine;
using UnityEngine.UI;

namespace JungleQuest
{
    public class LevelSelectCard : MonoBehaviour
    {
        [SerializeField] private int zoneIndex;
        [SerializeField] private Button selectButton;
        [SerializeField] private Text titleText;
        [SerializeField] private Text subtitleText;
        [SerializeField] private Text statsText;
        [SerializeField] private GameObject lockOverlay;
        [SerializeField] private Image[] starImages;
        [SerializeField] private Sprite starFilledSprite;
        [SerializeField] private Sprite starEmptySprite;

        private void OnEnable()
        {
            Refresh();
        }

        public void Refresh()
        {
            ZoneDefinition def = ZoneCatalog.GetByIndex(zoneIndex);
            SaveData data = SaveSystem.Current;
            bool unlocked = zoneIndex <= data.unlockedZoneIndex;
            ZoneRecordData rec = data.zoneRecords[zoneIndex];

            if (titleText != null) titleText.text = def.displayName;
            if (subtitleText != null) subtitleText.text = def.subtitle;
            if (lockOverlay != null) lockOverlay.SetActive(!unlocked);
            if (selectButton != null) selectButton.interactable = unlocked;

            if (statsText != null)
            {
                if (!unlocked)
                {
                    statsText.text = "LOCKED";
                }
                else if (rec.completed)
                {
                    statsText.text = "Coins " + rec.bestCoins + "/" + def.totalCoins
                                     + " | Relics " + rec.bestRelics + "/" + def.totalRelics;
                }
                else
                {
                    statsText.text = "Ready to Explore";
                }
            }

            if (starImages != null)
            {
                for (int i = 0; i < starImages.Length; i++)
                {
                    if (starImages[i] == null) continue;
                    bool earned = unlocked && i < rec.starsEarned;
                    if (starFilledSprite != null && starEmptySprite != null)
                    {
                        starImages[i].sprite = earned ? starFilledSprite : starEmptySprite;
                    }
                    else
                    {
                        starImages[i].color = earned ? new Color(1f, 0.84f, 0.2f, 1f) : new Color(0.3f, 0.3f, 0.3f, 0.6f);
                    }
                }
            }
        }

        public void OnClickSelect()
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySfx("UIClick", 0.8f, 0.02f);
            }
            if (LevelManager.Instance != null)
            {
                LevelManager.Instance.LoadZone(zoneIndex);
            }
        }

        public void Configure(int index, Button btn, Text title, Text sub, Text stats, GameObject lockObj, Image[] stars, Sprite filled, Sprite empty)
        {
            zoneIndex = index;
            selectButton = btn;
            titleText = title;
            subtitleText = sub;
            statsText = stats;
            lockOverlay = lockObj;
            starImages = stars;
            starFilledSprite = filled;
            starEmptySprite = empty;
        }
    }
}
