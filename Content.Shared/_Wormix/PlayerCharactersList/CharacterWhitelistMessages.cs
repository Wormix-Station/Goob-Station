using Content.Shared.Eui;
using Robust.Shared.Serialization;

namespace Content.Shared._Wormix.PlayerCharactersList;

[Serializable, NetSerializable]
public sealed class SetCharacterJobWhitelistMessage(string job, bool? isRestricted) : EuiMessageBase
{
    public string Job { get; } = job;

    // null — запись удаляется, true/false — запрет/разрешение
    public bool? IsRestricted { get; } = isRestricted;
}

[Serializable, NetSerializable]
public sealed class OpenCharacterWhitelistMessage(int characterId) : EuiMessageBase
{
    public int CharacterId { get; } = characterId;
}

// ID персонажа может указывать любое окно из списка, поэтому передаётся в сообщении.
[Serializable, NetSerializable]
public sealed class ResetCharacterSpecializationsMessage(int characterId) : EuiMessageBase
{
    public int CharacterId { get; } = characterId;
}
