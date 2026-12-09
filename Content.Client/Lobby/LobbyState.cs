// SPDX-License-Identifier: AGPL-3.0-or-later

/* CorvaxGoob-Coins-start
using Content.Client._durkcode.ServerCurrency; CorvaxGoob-Coins
using Content.Client._RMC14.LinkAccount;
CorvaxGoob-Coins-end */
using Content.Client.Audio;
using Content.Client._Wormix.Economy; // Wormix
using Content.Client.GameTicking.Managers;
using Content.Client.LateJoin;
using Content.Client.Lobby.UI;
using Content.Client.Message;
using Content.Client.Playtime;
using Content.Client.UserInterface.Systems.Chat;
using Content.Client.Voting;
using Content.Goobstation.Common.CCVar; // Goob
using Content.Client._Wormix.Lobby.UI; // Wormix
using Content.Client._Wormix.OocColor; // Wormix
using System.Linq; // Wormix
using Content.Goobstation.Common.ServerCurrency;
using Content.Shared.CCVar;
using Robust.Client;
using Robust.Client.Console;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Maths; // Wormix
using Robust.Shared.Configuration;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Client.Lobby
{
    public sealed partial class LobbyState : Robust.Client.State.State // CorvaxGoob-SwitchLobby made partial
    {
        [Dependency] private readonly IBaseClient _baseClient = default!;
        [Dependency] private readonly IConfigurationManager _cfg = default!;
        [Dependency] private readonly IClientConsoleHost _consoleHost = default!;
        [Dependency] private readonly IEntityManager _entityManager = default!;
        [Dependency] private readonly IResourceCache _resourceCache = default!;
        [Dependency] private readonly IUserInterfaceManager _userInterfaceManager = default!;
        [Dependency] private readonly IGameTiming _gameTiming = default!;
        [Dependency] private readonly IVoteManager _voteManager = default!;
        /* CorvaxGoob-Coins-start
        [Dependency] private readonly ServerCurrencySystem _serverCur = default!; // Goobstation - server currency
        [Dependency] private readonly LinkAccountManager _linkAccount = default!; // RMC - Patreon
        CorvaxGoob-Coins-end */
        [Dependency] private readonly IPrototypeManager _protoMan = default!; // Goobstation - credits
        [Dependency] private readonly ClientsidePlaytimeTrackingManager _playtimeTracking = default!;

        private ISawmill _sawmill = default!; // Goobstation
        private ClientGameTicker _gameTicker = default!;
        private ContentAudioSystem _contentAudioSystem = default!;
        private OocColorClientSystem _oocColor = default!; // Wormix
        private OocColorWindow? _oocColorWindow; // Wormix
        private EdisClientSystem? _edis; // Wormix

        protected override Type? LinkedScreenType => LobbyScreenType; // CorvaxGoob-SwitchLobby-edit
        public LobbyGui? Lobby;
        public LateJoinGui? lateJoin;//Wormix


        protected override void Startup()
        {
            if (TryStartupOld()) // CorvaxGoob-SwitchLobby
                return;

            if (_userInterfaceManager.ActiveScreen == null)
            {
                return;
            }

            Lobby = (LobbyGui) _userInterfaceManager.ActiveScreen;

            var chatController = _userInterfaceManager.GetUIController<ChatUIController>();
            _gameTicker = _entityManager.System<ClientGameTicker>();
            _oocColor = _entityManager.System<OocColorClientSystem>(); // Wormix
            _contentAudioSystem = _entityManager.System<ContentAudioSystem>();
            _contentAudioSystem.LobbySoundtrackChanged += UpdateLobbySoundtrackInfo;
            _sawmill = Logger.GetSawmill("lobby");

            chatController.SetMainChat(true);

            _voteManager.SetPopupContainer(Lobby.VoteContainer);
            LayoutContainer.SetAnchorPreset(Lobby, LayoutContainer.LayoutPreset.Wide);

            var lobbyNameCvar = _cfg.GetCVar(CCVars.ServerLobbyName);
            var windowTitle = _cfg.GetCVar(GoobCVars.WindowTitle); // Goob
            var serverName = string.IsNullOrWhiteSpace(windowTitle) ? _baseClient.GameInfo?.ServerName ?? string.Empty : windowTitle; // Goob

            Lobby.ServerName.Text = string.IsNullOrEmpty(lobbyNameCvar)
                ? Loc.GetString("ui-lobby-title", ("serverName", serverName))
                : lobbyNameCvar;

            var width = _cfg.GetCVar(CCVars.ServerLobbyRightPanelWidth);
            Lobby.RightSide.SetWidth = width;

            UpdateLobbyUi();

            Lobby.CharacterPreview.CharacterSetupButton.OnPressed += OnSetupPressed;
            //Lobby.CharacterPreview.PatronPerks.OnPressed += OnPatronPerksPressed; CorvaxGoob-Coins
            Lobby.ReadyButton.OnPressed += OnReadyPressed;
            Lobby.ReadyButton.OnToggled += OnReadyToggled;
            Lobby.OocColorButton.OnPressed += OnOocColorPressed; // Wormix
            Lobby.EdisHelpButton.OnPressed += OnEdisHelpPressed; // Wormix
            _oocColor.Updated += UpdateOocColorUi; // Wormix
            _oocColor.Request(); // Wormix

            _gameTicker.InfoBlobUpdated += UpdateLobbyUi;
            _gameTicker.LobbyStatusUpdated += LobbyStatusUpdated;
            _gameTicker.LobbyLateJoinStatusUpdated += LobbyLateJoinStatusUpdated;

            // _serverCur.BalanceChange += UpdatePlayerBalance; // Goobstation - Goob Coin
            _edis = _entityManager.System<EdisClientSystem>(); // Wormix
            _edis.BalanceChanged += UpdatePlayerBalance; // Wormix
            if (_edis.LastBalance is { } balance) // Wormix
                UpdatePlayerBalance(balance); // Wormix
        }

        protected override void Shutdown()
        {
            if (TryShutdownOld()) // CorvaxGoob-SwitchLobby
                return;

            var chatController = _userInterfaceManager.GetUIController<ChatUIController>();
            chatController.SetMainChat(false);
            _gameTicker.InfoBlobUpdated -= UpdateLobbyUi;
            _gameTicker.LobbyStatusUpdated -= LobbyStatusUpdated;
            _gameTicker.LobbyLateJoinStatusUpdated -= LobbyLateJoinStatusUpdated;
            _contentAudioSystem.LobbySoundtrackChanged -= UpdateLobbySoundtrackInfo;
            // _serverCur.BalanceChange -= UpdatePlayerBalance; // Goobstation - Goob Coin
            if (_edis != null) // Wormix
                _edis.BalanceChanged -= UpdatePlayerBalance; // Wormix

            _voteManager.ClearPopupContainer();

            Lobby!.CharacterPreview.CharacterSetupButton.OnPressed -= OnSetupPressed;
            //Lobby.CharacterPreview.PatronPerks.OnPressed -= OnPatronPerksPressed; CorvaxGoob-Coins
            Lobby!.ReadyButton.OnPressed -= OnReadyPressed;
            Lobby!.ReadyButton.OnToggled -= OnReadyToggled;
            Lobby!.OocColorButton.OnPressed -= OnOocColorPressed; // Wormix
            Lobby!.EdisHelpButton.OnPressed -= OnEdisHelpPressed; // Wormix
            _oocColor.Updated -= UpdateOocColorUi; // Wormix

            _oocColorWindow?.Close(); // Wormix
            _oocColorWindow = null; // Wormix

            Lobby = null;
        }

        public void SwitchState(LobbyGui.LobbyGuiState state)
        {
            // Yeah I hate this but LobbyState contains all the badness for now.
            Lobby?.SwitchState(state);
        }

        private void OnSetupPressed(BaseButton.ButtonEventArgs args)
        {
            SetReady(false);
            Lobby?.SwitchState(LobbyGui.LobbyGuiState.CharacterSetup);
            lateJoin?.Close(); // Wormix
        }

        // Wormix start
        private void OnOocColorPressed(BaseButton.ButtonEventArgs args)
        {
            if (_oocColorWindow == null)
            {
                _oocColorWindow = new OocColorWindow(_oocColor);
                _oocColorWindow.OnClose += () => _oocColorWindow = null;
            }

            _oocColor.Request();
            _oocColorWindow.OpenCentered();
        }

        private void OnEdisHelpPressed(BaseButton.ButtonEventArgs args) // Wormix
        {
            _entityManager.System<Content.Client.Guidebook.GuidebookSystem>().OpenHelp(new() { "Edis" }); // Wormix
        }
        // Wormix end

        // Wormix start
        private void UpdateOocColorUi()
        {
            if (Lobby == null)
                return;

            string? name = null;
            Color? color = null;

            if (_oocColor.SelectedColor is { } hex)
            {
                color = Color.FromHex(hex);
                name = _oocColor.Rewards?.FirstOrDefault(r =>
                    string.Equals(r.Color, hex, StringComparison.OrdinalIgnoreCase)) is { } reward
                    ? Loc.GetString(reward.Name)
                    : null;
            }

            Lobby.OocColorLabel.Text = name ?? Loc.GetString("ui-lobby-ooc-color-none");
            Lobby.OocColorGhost.ModulateSelfOverride = color;
        }
        // Wormix end

        /* CorvaxGoob-Coins-start
        private void OnPatronPerksPressed(BaseButton.ButtonEventArgs obj)
        {
            _userInterfaceManager.GetUIController<LinkAccountUIController>().TogglePatronPerksWindow();
        }
        CorvaxGoob-Coins-end */

        private void OnReadyPressed(BaseButton.ButtonEventArgs args)
        {
            if (!_gameTicker.IsGameStarted)
            {
                return;
            }

            //Wormix start
            lateJoin = new LateJoinGui();
            lateJoin.OpenCentered();
            //Wormix End
        }

        private void OnReadyToggled(BaseButton.ButtonToggledEventArgs args)
        {
            SetReady(args.Pressed);
        }

        public override void FrameUpdate(FrameEventArgs e)
        {
            if (TryFrameUpdateOld(e)) // CorvaxGoob-SwitchLobby
                return;

            // Goob start
            if (_gameTicker.IsGameStarted)
            {
                var roundTime = _gameTiming.CurTime.Subtract(_gameTicker.RoundStartTimeSpan);
                Lobby!.SetRoundTimer(Loc.GetString("ui-lobby-lcd-round-time"), $"{(int) roundTime.TotalHours}:{roundTime.Minutes:D2}");
                return;
            }

            string text;

            if (_gameTicker.Paused)
            {
                text = Loc.GetString("ui-lobby-lcd-paused");
            }
            else if (_gameTicker.StartTime < _gameTiming.CurTime)
            {
                text = Loc.GetString("ui-lobby-lcd-soon");
            }
            else
            {
                var difference = _gameTicker.StartTime - _gameTiming.CurTime;
                var seconds = difference.TotalSeconds;
                if (seconds < 0)
                {
                    text = Loc.GetString(seconds < -5 ? "lobby-state-right-now-question" : "lobby-state-right-now-confirmation");
                }
                else if (difference.TotalHours >= 1)
                {
                    text = $"{Math.Floor(difference.TotalHours)}:{difference.Minutes:D2}:{difference.Seconds:D2}";
                }
                else
                {
                    text = $"{difference.Minutes}:{difference.Seconds:D2}";
                }
            }

            Lobby!.SetRoundTimer(Loc.GetString("ui-lobby-lcd-starts-in"), text);
            // Goob end
        }

        private void LobbyStatusUpdated()
        {
            UpdateLobbyBackground();
            UpdateLobbyUi();
        }

        private void LobbyLateJoinStatusUpdated()
        {
            Lobby!.ReadyButton.Disabled = _gameTicker.DisallowedLateJoin;
        }

        private void UpdateLobbyUi()
        {
            //Lobby!.CharacterPreview.PatronPerks.Visible = _linkAccount.CanViewPatronPerks(); CorvaxGoob-Coins

            if (_gameTicker.IsGameStarted)
            {
                Lobby!.ReadyButton.Text = Loc.GetString("lobby-state-ready-button-join-state");
                Lobby!.ReadyButton.ToggleMode = false;
                Lobby!.ReadyButton.Pressed = false;
                Lobby!.ObserveButton.Disabled = false;
            }
            else
            {
                Lobby!.ReadyButton.Pressed = _gameTicker.AreWeReady;
                Lobby!.ReadyButton.Text = Loc.GetString(Lobby!.ReadyButton.Pressed ? "lobby-state-player-status-ready": "lobby-state-player-status-not-ready");
                Lobby!.ReadyButton.ToggleMode = true;
                Lobby!.ReadyButton.Disabled = false;
                Lobby!.ObserveButton.Disabled = true;
            }

            Lobby!.UpdateReadyArt(); // Goob
            // Goob
            // UpdatePlayerBalance(); // Goobstation - Goob Coin
            if (_edis?.LastBalance is { } balance) // Wormix
                UpdatePlayerBalance(balance); // Wormix

            var minutesToday = _playtimeTracking.PlaytimeMinutesToday;
            if (minutesToday > 60)
            {
                Lobby!.PlaytimeComment.Visible = true;

                var hoursToday = Math.Round(minutesToday / 60f, 1);

                var chosenString = minutesToday switch
                {
                    < 180 => "lobby-state-playtime-comment-normal",
                    < 360 => "lobby-state-playtime-comment-concerning",
                    < 720 => "lobby-state-playtime-comment-grasstouchless",
                    _ => "lobby-state-playtime-comment-selfdestructive"
                };

                Lobby.PlaytimeComment.SetMarkup(Loc.GetString(chosenString, ("hours", hoursToday)));
            }
            else
                Lobby!.PlaytimeComment.Visible = false;
        }

        private void UpdateLobbySoundtrackInfo(LobbySoundtrackChangedEvent ev)
        {
            if (ev.SoundtrackFilename == null)
            {
                Lobby!.LobbySong.SetMarkup(Loc.GetString("lobby-state-song-no-song-text"));
            }
            else if (
                ev.SoundtrackFilename != null
                && _resourceCache.TryGetResource<AudioResource>(ev.SoundtrackFilename, out var lobbySongResource)
                )
            {
                var lobbyStream = lobbySongResource.AudioStream;

                var title = string.IsNullOrEmpty(lobbyStream.Title)
                    ? Loc.GetString("lobby-state-song-unknown-title")
                    : lobbyStream.Title;

                var artist = string.IsNullOrEmpty(lobbyStream.Artist)
                    ? Loc.GetString("lobby-state-song-unknown-artist")
                    : lobbyStream.Artist;

                var markup = Loc.GetString("lobby-state-song-text",
                    ("songTitle", title),
                    ("songArtist", artist));

                Lobby!.LobbySong.SetMarkup(markup);
            }
        }

        // Goobstation - heavily modified to add credits for lobby backgrounds
        private void UpdateLobbyBackground()
        {
            if (_gameTicker.LobbyBackground != null)
            {
                var lobbyBackground = _protoMan.Index(_gameTicker.LobbyBackground.Value);
                Lobby!.Background.Texture = _resourceCache.GetResource<TextureResource>(lobbyBackground.Background);

                var name = string.IsNullOrEmpty(lobbyBackground.Name)
                    ? Loc.GetString("lobby-state-background-unknown-title")
                    : lobbyBackground.Name;

                var artist = string.IsNullOrEmpty(lobbyBackground.Artist)
                    ? Loc.GetString("lobby-state-background-unknown-artist")
                    : lobbyBackground.Artist;

                var markup = Loc.GetString("lobby-state-background-text",
                    ("backgroundName", name),
                    ("backgroundArtist", artist));

                Lobby!.LobbyBackground.SetMarkup(markup);

                return;
            }

            _sawmill.Warning("_gameTicker.LobbyBackground was null! No lobby background selected.");
            Lobby!.Background.Texture = null;
            Lobby!.LobbyBackground.SetMarkup(Loc.GetString("lobby-state-background-no-background-text"));
        }

        private void SetReady(bool newReady)
        {
            if (_gameTicker.IsGameStarted)
            {
                return;
            }

            _consoleHost.ExecuteCommand($"toggleready {newReady}");
        }

        //private void UpdatePlayerBalance() // Goobstation - Goob Coin
        //{
        //    Lobby!.Balance.Text = _serverCur.Stringify(_serverCur.GetBalance());
        //}

        private void UpdatePlayerBalance(int balance) // Wormix
        {
            if (Lobby == null)
                return;

            Lobby!.Balance.Text = Loc.GetString("edis-hud-balance", ("balance", balance));
        }
    }
}
