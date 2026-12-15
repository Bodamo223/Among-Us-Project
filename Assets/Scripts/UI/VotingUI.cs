using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Displays the meeting voting screen, participant cards, timer, and 3-second voting result summary.
/// </summary>
public class VotingUI : MonoBehaviour
{
    [System.Serializable]
    public class VotingCardSlot
    {
        public GameObject root;
        public Button selectButton;
        public TMP_Text nameText;
        public TMP_Text statusText;
        public Image colorSwatch;
        public GameObject selectedHighlight;
    }

    private sealed class BoundCard
    {
        public int characterId;
        public VotingCardSlot slot;
        public bool isSpawned;
    }

    [Header("System References")]
    [SerializeField] private GameManager gameManager;
    [SerializeField] private MeetingManager meetingManager;
    [SerializeField] private VotingManager votingManager;
    [SerializeField] private AudioManager audioManager;

    [Header("Panels")]
    [SerializeField] private GameObject votingPanel;
    [SerializeField] private GameObject resultPanel;

    [Header("Voting Controls")]
    [SerializeField] private GameObject votingCardPrefab;
    [SerializeField] private Transform cardsContainer;
    [SerializeField] private List<VotingCardSlot> preWiredCards = new List<VotingCardSlot>();
    [SerializeField] private Button confirmVoteButton;
    [SerializeField] private Button skipVoteButton;
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private TMP_Text voteHintText;

    [Header("Result Display")]
    [SerializeField] private TMP_Text resultSummaryText;
    [SerializeField] private TMP_Text remainingImpostorsText;

    private readonly List<BoundCard> boundCards = new List<BoundCard>();
    private int selectedTargetId = GameConstants.SkipVoteId;
    private GameState lastHandledState = GameState.Intro;

    private void Start()
    {
        if (confirmVoteButton != null)
        {
            confirmVoteButton.onClick.AddListener(OnConfirmVoteClicked);
        }

        if (skipVoteButton != null)
        {
            skipVoteButton.onClick.AddListener(OnSkipVoteClicked);
        }

        HideAllPanels();
    }

    private void Update()
    {
        if (gameManager == null)
        {
            return;
        }

        GameState currentState = gameManager.State;
        if (currentState != lastHandledState)
        {
            OnGameStateChanged(currentState);
            lastHandledState = currentState;
        }

        if (currentState == GameState.Voting)
        {
            UpdateVotingUI();
        }
    }

    public void OnConfirmVoteClicked()
    {
        if (gameManager == null || gameManager.State != GameState.Voting || gameManager.IsPaused
            || votingManager == null || selectedTargetId == GameConstants.SkipVoteId)
        {
            return;
        }

        Character human = gameManager.HumanPlayer;
        if (human == null || !human.IsAlive)
        {
            return;
        }

        if (votingManager.TryVote(human.Id, selectedTargetId, gameManager.Characters))
        {
            if (audioManager != null)
            {
                audioManager.PlayVoteSFX();
            }

            UpdateVotingUI();
        }
    }

    public void OnSkipVoteClicked()
    {
        if (gameManager == null || gameManager.State != GameState.Voting || gameManager.IsPaused || votingManager == null)
        {
            return;
        }

        Character human = gameManager.HumanPlayer;
        if (human == null || !human.IsAlive)
        {
            return;
        }

        if (votingManager.TryVote(human.Id, GameConstants.SkipVoteId, gameManager.Characters))
        {
            selectedTargetId = GameConstants.SkipVoteId;

            if (audioManager != null)
            {
                audioManager.PlayVoteSFX();
            }

            UpdateVotingUI();
        }
    }

    private void OnGameStateChanged(GameState newState)
    {
        if (newState == GameState.Voting)
        {
            selectedTargetId = GameConstants.SkipVoteId;
            SetPanelActive(votingPanel, true);
            SetPanelActive(resultPanel, false);
            BuildParticipantCards();
            UpdateVotingUI();

            if (audioManager != null)
            {
                audioManager.PlayMeetingMusic();
            }
        }
        else if (newState == GameState.MeetingResult)
        {
            SetPanelActive(votingPanel, false);
            SetPanelActive(resultPanel, true);
            ShowMeetingResultSummary();
        }
        else
        {
            HideAllPanels();
            ClearBoundCards();

            if (newState == GameState.Playing && audioManager != null)
            {
                audioManager.PlayGameplayMusic();
            }
        }
    }

    private void BuildParticipantCards()
    {
        ClearBoundCards();

        if (gameManager == null || gameManager.Characters == null)
        {
            return;
        }

        List<Character> characters = gameManager.Characters;
        bool usePrefab = votingCardPrefab != null && cardsContainer != null;

        if (usePrefab)
        {
            for (int i = 0; i < characters.Count; i++)
            {
                Character character = characters[i];
                if (character == null)
                {
                    continue;
                }

                GameObject cardObj = Instantiate(votingCardPrefab, cardsContainer);
                VotingCardSlot slot = ExtractSlotFromPrefab(cardObj);
                BindCard(character, slot, true);
            }
        }
        else
        {
            for (int i = 0; i < preWiredCards.Count; i++)
            {
                VotingCardSlot slot = preWiredCards[i];
                if (slot == null)
                {
                    continue;
                }

                if (i < characters.Count && characters[i] != null)
                {
                    BindCard(characters[i], slot, false);
                    SetPanelActive(slot.root, true);
                }
                else
                {
                    SetPanelActive(slot.root, false);
                }
            }
        }
    }

    private void BindCard(Character character, VotingCardSlot slot, bool isSpawned)
    {
        int targetId = character.Id;

        if (slot.nameText != null)
        {
            slot.nameText.text = character.DisplayName;
            bool humanIsImpostor = gameManager != null && gameManager.HumanPlayer != null && gameManager.HumanPlayer.Role == Role.Impostor;
            slot.nameText.color = (humanIsImpostor && character.Role == Role.Impostor) ? Color.red : Color.white;
        }

        if (slot.colorSwatch != null)
        {
            slot.colorSwatch.color = character.BodyColor;
        }

        if (slot.selectButton != null)
        {
            slot.selectButton.onClick.RemoveAllListeners();
            slot.selectButton.onClick.AddListener(() => SelectTarget(targetId));
        }

        boundCards.Add(new BoundCard
        {
            characterId = targetId,
            slot = slot,
            isSpawned = isSpawned
        });
    }

    private void SelectTarget(int targetId)
    {
        if (gameManager == null || gameManager.State != GameState.Voting || gameManager.IsPaused)
        {
            return;
        }

        Character human = gameManager.HumanPlayer;
        if (human == null || !human.IsAlive)
        {
            return;
        }

        if (votingManager != null && votingManager.HasVoted(human.Id))
        {
            return;
        }

        Character target = gameManager.GetCharacterById(targetId);
        if (target == null || !target.IsAlive || target.Id == human.Id)
        {
            return;
        }

        selectedTargetId = targetId;

        if (audioManager != null)
        {
            audioManager.PlayButtonClickSFX();
        }

        UpdateVotingUI();
    }

    private void UpdateVotingUI()
    {
        if (timerText != null && meetingManager != null)
        {
            int secondsLeft = Mathf.CeilToInt(meetingManager.VotingTimeRemaining);
            timerText.text = $"Voting Time: {secondsLeft}s";
        }

        Character human = gameManager != null ? gameManager.HumanPlayer : null;
        bool humanAlive = human != null && human.IsAlive;
        bool humanHasVoted = human != null && votingManager != null && votingManager.HasVoted(human.Id);
        bool canHumanInteract = humanAlive && !humanHasVoted;

        for (int i = 0; i < boundCards.Count; i++)
        {
            BoundCard card = boundCards[i];
            Character character = gameManager.GetCharacterById(card.characterId);
            if (character == null || card.slot == null)
            {
                continue;
            }

            if (card.slot.statusText != null)
            {
                card.slot.statusText.text = character.IsAlive ? "Alive" : "Dead";
            }

            if (card.slot.selectedHighlight != null)
            {
                card.slot.selectedHighlight.SetActive(canHumanInteract && selectedTargetId == character.Id);
            }

            if (card.slot.selectButton != null)
            {
                bool isSelf = human != null && character.Id == human.Id;
                card.slot.selectButton.interactable = canHumanInteract && character.IsAlive && !isSelf;
            }
        }

        if (confirmVoteButton != null)
        {
            confirmVoteButton.interactable = canHumanInteract && selectedTargetId != GameConstants.SkipVoteId;
        }

        if (skipVoteButton != null)
        {
            skipVoteButton.interactable = canHumanInteract;
        }

        if (voteHintText != null)
        {
            if (!humanAlive)
            {
                voteHintText.text = "You are dead and cannot vote.";
            }
            else if (humanHasVoted)
            {
                voteHintText.text = "Vote submitted. Waiting for others...";
            }
            else if (selectedTargetId != GameConstants.SkipVoteId)
            {
                Character selected = gameManager.GetCharacterById(selectedTargetId);
                string targetName = selected != null ? selected.DisplayName : "Player";
                voteHintText.text = $"Selected: {targetName}";
            }
            else
            {
                voteHintText.text = "Select a living player or Skip Vote.";
            }
        }
    }

    private void ShowMeetingResultSummary()
    {
        if (resultSummaryText != null)
        {
            if (meetingManager == null)
            {
                resultSummaryText.text = "No one was ejected.";
            }
            else if (meetingManager.LastVoteWasTie)
            {
                resultSummaryText.text = "No one was ejected. (Tie)";
            }
            else if (meetingManager.LastVoteWasSkipped)
            {
                resultSummaryText.text = "No one was ejected. (Skipped)";
            }
            else if (meetingManager.LastEjectedCharacterId != GameConstants.SkipVoteId)
            {
                Character ejected = gameManager.GetCharacterById(meetingManager.LastEjectedCharacterId);
                if (ejected != null)
                {
                    resultSummaryText.text = $"{ejected.DisplayName} was ejected.\nRole: {ejected.Role}";

                    if (audioManager != null)
                    {
                        audioManager.PlayEjectionSFX();
                    }
                }
                else
                {
                    resultSummaryText.text = "A player was ejected.";
                }
            }
            else
            {
                resultSummaryText.text = "No one was ejected. (No votes cast)";
            }
        }

        if (remainingImpostorsText != null)
        {
            int remainingImpostors = CountLivingImpostors();
            string label = remainingImpostors == 1 ? "Impostor" : "Impostors";
            remainingImpostorsText.text = $"{remainingImpostors} {label} remaining.";
        }
    }

    private int CountLivingImpostors()
    {
        if (gameManager == null || gameManager.Characters == null)
        {
            return 0;
        }

        int count = 0;
        List<Character> characters = gameManager.Characters;
        for (int i = 0; i < characters.Count; i++)
        {
            Character character = characters[i];
            if (character != null && character.IsAlive && character.Role == Role.Impostor)
            {
                count++;
            }
        }

        return count;
    }

    private void ClearBoundCards()
    {
        for (int i = 0; i < boundCards.Count; i++)
        {
            BoundCard card = boundCards[i];
            if (card.isSpawned && card.slot != null && card.slot.root != null)
            {
                Destroy(card.slot.root);
            }
        }

        boundCards.Clear();
    }

    private static VotingCardSlot ExtractSlotFromPrefab(GameObject cardObj)
    {
        VotingCardSlot slot = new VotingCardSlot
        {
            root = cardObj,
            selectButton = cardObj.GetComponentInChildren<Button>(true)
        };

        TMP_Text[] texts = cardObj.GetComponentsInChildren<TMP_Text>(true);
        if (texts.Length > 0)
        {
            slot.nameText = texts[0];
        }

        if (texts.Length > 1)
        {
            slot.statusText = texts[1];
        }

        Image[] images = cardObj.GetComponentsInChildren<Image>(true);
        for (int i = 0; i < images.Length; i++)
        {
            Image img = images[i];
            if (slot.selectButton != null && img.gameObject == slot.selectButton.gameObject)
            {
                continue;
            }

            slot.colorSwatch = img;
            break;
        }

        Transform highlight = cardObj.transform.Find("SelectedHighlight");
        if (highlight != null)
        {
            slot.selectedHighlight = highlight.gameObject;
        }

        return slot;
    }

    private void HideAllPanels()
    {
        SetPanelActive(votingPanel, false);
        SetPanelActive(resultPanel, false);
    }

    private static void SetPanelActive(GameObject panel, bool active)
    {
        if (panel != null && panel.activeSelf != active)
        {
            panel.SetActive(active);
        }
    }
}
