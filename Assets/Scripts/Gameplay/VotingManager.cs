using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Collects, validates, and tallies votes during a meeting.
/// </summary>
public class VotingManager : MonoBehaviour
{
    private readonly Dictionary<int, int> votesByVoterId = new Dictionary<int, int>();
    private readonly HashSet<int> eligibleVoterIds = new HashSet<int>();

    public int EligibleVoterCount => eligibleVoterIds.Count;
    public int VotesCastCount => votesByVoterId.Count;

    public void StartVoting(List<Character> characters)
    {
        votesByVoterId.Clear();
        eligibleVoterIds.Clear();

        if (characters == null)
        {
            return;
        }

        for (int i = 0; i < characters.Count; i++)
        {
            Character character = characters[i];
            if (character != null && character.IsAlive)
            {
                eligibleVoterIds.Add(character.Id);
            }
        }
    }

    public bool TryVote(int voterId, int targetId, List<Character> characters)
    {
        if (!eligibleVoterIds.Contains(voterId) || votesByVoterId.ContainsKey(voterId))
        {
            return false;
        }

        if (targetId == voterId)
        {
            return false;
        }

        if (targetId != GameConstants.SkipVoteId && !IsLivingCharacter(characters, targetId))
        {
            return false;
        }

        votesByVoterId[voterId] = targetId;
        return true;
    }

    public bool HasVoted(int voterId)
    {
        return votesByVoterId.ContainsKey(voterId);
    }

    public bool HaveAllLivingVoted()
    {
        return votesByVoterId.Count >= eligibleVoterIds.Count;
    }

    public void TallyVotes(out int ejectedCharacterId, out bool wasTie, out bool wasSkipped)
    {
        ejectedCharacterId = GameConstants.SkipVoteId;
        wasTie = false;
        wasSkipped = false;

        if (votesByVoterId.Count == 0)
        {
            return;
        }

        Dictionary<int, int> voteCounts = new Dictionary<int, int>();
        foreach (int targetId in votesByVoterId.Values)
        {
            if (voteCounts.TryGetValue(targetId, out int currentCount))
            {
                voteCounts[targetId] = currentCount + 1;
            }
            else
            {
                voteCounts[targetId] = 1;
            }
        }

        int highestCount = 0;
        int winningId = GameConstants.SkipVoteId;
        bool isTie = false;

        foreach (KeyValuePair<int, int> entry in voteCounts)
        {
            if (entry.Value > highestCount)
            {
                highestCount = entry.Value;
                winningId = entry.Key;
                isTie = false;
            }
            else if (entry.Value == highestCount)
            {
                isTie = true;
            }
        }

        if (isTie)
        {
            wasTie = true;
            return;
        }

        if (winningId == GameConstants.SkipVoteId)
        {
            wasSkipped = true;
            return;
        }

        ejectedCharacterId = winningId;
    }

    private static bool IsLivingCharacter(List<Character> characters, int characterId)
    {
        if (characters == null)
        {
            return false;
        }

        for (int i = 0; i < characters.Count; i++)
        {
            Character character = characters[i];
            if (character != null && character.Id == characterId && character.IsAlive)
            {
                return true;
            }
        }

        return false;
    }
}
