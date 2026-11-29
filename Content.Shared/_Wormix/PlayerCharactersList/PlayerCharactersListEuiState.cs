using Content.Shared.Eui;
using Robust.Shared.Serialization;

namespace Content.Shared._Wormix.PlayerCharactersList;

[Serializable, NetSerializable]
public sealed record CharacterModerationCounts(int CharacterId, int Allowed, int Denied);

[Serializable, NetSerializable]
public sealed class PlayerCharactersListEuiState: EuiStateBase
{
    public PlayerCharactersListEuiState(string playerNameCharacterList, List<SharedCharacter> playerCharacters, List<CharacterModerationCounts> moderationCounts)
    {
        PlayerNameCharacterList = playerNameCharacterList;
        PlayerCharacters = playerCharacters;
        ModerationCounts = moderationCounts;
    }

    public string PlayerNameCharacterList { get; }

    public List<SharedCharacter> PlayerCharacters { get; }

    public List<CharacterModerationCounts> ModerationCounts { get; }
}
