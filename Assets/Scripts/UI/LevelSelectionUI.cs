using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Displays level selection cards and forwards unlocked level selections to MainMenu.
/// </summary>
public class LevelSelectionUI : MonoBehaviour
{
    [Serializable]
    public class LevelCard
    {
        public int levelNumber;
        public Button selectButton;
        public GameObject lockedOverlay;
        public TMP_Text statusText;
    }

    [SerializeField] private MainMenu mainMenu;
    [SerializeField] private LevelCard[] levelCards;

    private void OnEnable()
    {
        RefreshCards();
    }

    public void RefreshCards()
    {
        if (levelCards == null)
        {
            return;
        }

        for (int i = 0; i < levelCards.Length; i++)
        {
            LevelCard card = levelCards[i];
            if (card == null)
            {
                continue;
            }

            bool isUnlocked = LevelManager.IsLevelUnlocked(card.levelNumber);

            if (card.selectButton != null)
            {
                card.selectButton.interactable = isUnlocked;
            }

            if (card.lockedOverlay != null)
            {
                card.lockedOverlay.SetActive(!isUnlocked);
            }

            if (card.statusText != null)
            {
                card.statusText.text = isUnlocked ? "Unlocked" : "Locked";
            }
        }
    }

    public void OnLevelSelected(int levelNumber)
    {
        if (!LevelManager.IsLevelUnlocked(levelNumber))
        {
            return;
        }

        if (mainMenu != null)
        {
            mainMenu.OpenGameConfiguration(levelNumber);
        }
    }
}
