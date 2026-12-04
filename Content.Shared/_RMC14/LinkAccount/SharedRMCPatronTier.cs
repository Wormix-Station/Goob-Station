// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Goobstation.Common.Patrons;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._RMC14.LinkAccount;

[Serializable, NetSerializable]
public sealed record SharedRMCPatronTier(
    ProtoId<PatronTierPrototype> Id, // Goob - patron tier prototypes
    bool ShowOnCredits,
    bool GhostColor,
    bool LobbyMessage,
    bool RoundEndShoutout,
    string Tier,
    string? Icon
);
