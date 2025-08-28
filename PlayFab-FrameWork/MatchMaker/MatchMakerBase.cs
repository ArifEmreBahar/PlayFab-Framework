using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using PlayFab;
using PlayFab.MultiplayerModels;

namespace AEB.PlayFab.MatchMaking
{
    /// <summary>
    /// Base class for participant attributes.
    /// </summary>
    public abstract class ParticipantAttributes { }

    /// <summary>
    /// Represents generic participant attributes as a dictionary of key-value pairs.
    /// </summary>
    public class GenericParticipantAttributes : ParticipantAttributes
    {
        /// <summary>
        /// Gets the dictionary of participant attributes.
        /// </summary>
        public IDictionary<string, object> Attributes { get; }

        /// <summary>
        /// Initializes a new instance of <see cref="GenericParticipantAttributes"/>.
        /// </summary>
        /// <param name="attributes">The attributes dictionary.</param>
        public GenericParticipantAttributes(IDictionary<string, object> attributes)
        {
            Attributes = attributes ?? new Dictionary<string, object>();
        }
    }

    /// <summary>
    /// Represents data for a single participant in a match.
    /// </summary>
    public class ParticipantData
    {
        /// <summary>
        /// Gets or sets the participant's entity ID.
        /// </summary>
        public string EntityId { get; set; }

        /// <summary>
        /// Gets or sets the participant's attributes.
        /// </summary>
        public ParticipantAttributes Attributes { get; set; }
    }

    /// <summary>
    /// Represents data for a match, including its participants.
    /// </summary>
    public class MatchData
    {
        /// <summary>
        /// Gets or sets the unique identifier for the match.
        /// </summary>
        public string MatchId { get; set; }

        /// <summary>
        /// Gets or sets the list of participants in the match.
        /// </summary>
        public List<ParticipantData> Datas { get; set; } = new();
    }

    /// <summary>
    /// Abstract base class for implementing matchmaking functionality.
    /// </summary>
    public abstract class MatchMakerBase
    {
        #region Fields

        private bool _isSearching;
        private bool _isMatchFound;
        private string _matchmakingTicketId;
        private CancellationTokenSource _pollingTokenSource;

        #endregion

        #region Properties & Events

        /// <summary>
        /// Gets the name of the matchmaking queue. Must be implemented by derived classes.
        /// </summary>
        protected abstract string QueueName { get; }

        /// <summary>
        /// Event triggered when a match is successfully completed.
        /// </summary>
        public event Action<MatchData> MatchCompleted;

        /// <summary>
        /// Event triggered when matchmaking is canceled.
        /// </summary>
        public event Action MatchCanceled;

        /// <summary>
        /// Gets or sets the logging action for debugging purposes.
        /// </summary>
        public Action<string> Logger { get; set; } = Console.WriteLine;

        #endregion

        #region Public

        /// <summary>
        /// Starts the matchmaking process.
        /// </summary>
        /// <param name="giveUpAfterSeconds">The time in seconds after which matchmaking will give up.</param>
        /// <param name="initialPollIntervalMs">The initial polling interval in milliseconds.</param>
        /// <param name="maxPollIntervalMs">The maximum polling interval in milliseconds.</param>
        public async Task StartMatchmaking(
            int giveUpAfterSeconds = 3500,
            int initialPollIntervalMs = 3000,
            int maxPollIntervalMs = 30000)
        {
            if (_isSearching || _isMatchFound)
            {
                LogDebug("Matchmaking is already in progress or a match has been found.");
                return;
            }

            LogDebug("Starting matchmaking...");

            var request = new CreateMatchmakingTicketRequest
            {
                QueueName = QueueName,
                Creator = new MatchmakingPlayer
                {
                    Entity = new EntityKey
                    {
                        Id = PlayFabSettings.staticPlayer.EntityId,
                        Type = "title_player_account"
                    },
                    Attributes = new MatchmakingPlayerAttributes
                    {
                        DataObject = CreatePlayerAttributesObject()
                    }
                },
                GiveUpAfterSeconds = giveUpAfterSeconds
            };

            PlayFabMultiplayerAPI.CreateMatchmakingTicket(
                request,
                async result =>
                {
                    _matchmakingTicketId = result.TicketId;
                    _isSearching = true;
                    LogDebug($"Matchmaking Ticket Created: {_matchmakingTicketId}");

                    _pollingTokenSource = new CancellationTokenSource();
                    try
                    {
                        await PollMatchmakingStatusAsync(
                            initialPollIntervalMs,
                            maxPollIntervalMs,
                            _pollingTokenSource.Token);
                    }
                    catch (TaskCanceledException)
                    {
                        LogDebug("Matchmaking polling was canceled.");
                    }
                },
                error =>
                {
                    LogDebug($"Error Creating Matchmaking Ticket: {error.GenerateErrorReport()}");
                });
        }

        /// <summary>
        /// Cancels the current matchmaking ticket.
        /// </summary>
        public virtual void CancelMatchmaking()
        {
            if (string.IsNullOrEmpty(_matchmakingTicketId))
            {
                LogDebug("No active matchmaking ticket to cancel.");
                return;
            }

            PlayFabMultiplayerAPI.CancelMatchmakingTicket(
                new CancelMatchmakingTicketRequest
                {
                    TicketId = _matchmakingTicketId,
                    QueueName = QueueName
                },
                result =>
                {
                    LogDebug("Matchmaking Canceled.");
                    OnMatchCanceled();
                },
                error =>
                {
                    LogDebug($"Error Canceling Matchmaking: {error.GenerateErrorReport()}");
                });
        }

        /// <summary>
        /// Cancels all active matchmaking tickets for the player.
        /// </summary>
        public virtual void CancelAllMatchmakingTickets()
        {
            var request = new CancelAllMatchmakingTicketsForPlayerRequest
            {
                QueueName = QueueName
            };

            PlayFabMultiplayerAPI.CancelAllMatchmakingTicketsForPlayer(
                request,
                result =>
                {
                    LogDebug("All matchmaking tickets have been canceled.");
                    OnMatchCanceled();
                },
                error =>
                {
                    LogDebug($"Error Canceling All Tickets: {error.GenerateErrorReport()}");
                });
        }

        #endregion

        #region Protected

        /// <summary>
        /// Creates the data object that is sent to PlayFab.
        /// By default, it returns an empty object. Child classes can override this to send specific attributes.
        /// </summary>
        /// <returns>An object representing the player attributes.</returns>
        protected virtual object CreatePlayerAttributesObject()
        {
            return new { };
        }

        /// <summary>
        /// Polls the matchmaking ticket status periodically.
        /// </summary>
        /// <param name="initialPollIntervalMs">The initial polling interval in milliseconds.</param>
        /// <param name="maxPollIntervalMs">The maximum polling interval in milliseconds.</param>
        /// <param name="ct">The cancellation token for polling.</param>
        protected virtual async Task PollMatchmakingStatusAsync(
            int initialPollIntervalMs,
            int maxPollIntervalMs,
            CancellationToken ct)
        {
            int currentPollIntervalMs = initialPollIntervalMs;

            while (_isSearching && !ct.IsCancellationRequested)
            {
                var getTicketReq = new GetMatchmakingTicketRequest
                {
                    TicketId = _matchmakingTicketId,
                    QueueName = QueueName
                };

                PlayFabMultiplayerAPI.GetMatchmakingTicket(
                    getTicketReq,
                    result =>
                    {
                        LogDebug($"Matchmaking Status: {result.Status}");
                        switch (result.Status)
                        {
                            case "Matched":
                                _isSearching = false;
                                _isMatchFound = true;
                                LogDebug("Match Found! Retrieving match details...");
                                RetrieveMatchDetails(result.MatchId);
                                break;
                            case "Canceled":
                                _isSearching = false;
                                LogDebug("Matchmaking Canceled by server.");
                                OnMatchCanceled();
                                break;
                            default:
                                break;
                        }
                    },
                    error =>
                    {
                        LogDebug($"Error Checking Ticket: {error.GenerateErrorReport()}");
                        OnPlayFabError(error, ref currentPollIntervalMs, maxPollIntervalMs);
                    });

                try
                {
                    await Task.Delay(currentPollIntervalMs, ct);
                }
                catch (TaskCanceledException)
                {
                    break;
                }
            }
        }

        /// <summary>
        /// Handles PlayFab errors and adjusts the polling interval if rate-limited.
        /// </summary>
        /// <param name="error">The PlayFab error.</param>
        /// <param name="currentIntervalMs">The current polling interval in milliseconds.</param>
        /// <param name="maxIntervalMs">The maximum polling interval in milliseconds.</param>
        protected virtual void OnPlayFabError(PlayFabError error, ref int currentIntervalMs, int maxIntervalMs)
        {
            if (error.HttpCode == 429)
            {
                currentIntervalMs = Math.Min(currentIntervalMs * 2, maxIntervalMs);
                LogDebug($"Rate-limited. Increasing poll interval to {currentIntervalMs} ms.");
            }
        }

        /// <summary>
        /// Retrieves match details for a given match ID.
        /// </summary>
        /// <param name="matchId">The ID of the match.</param>
        protected virtual void RetrieveMatchDetails(string matchId)
        {
            var request = new GetMatchRequest
            {
                MatchId = matchId,
                QueueName = QueueName,
                ReturnMemberAttributes = true
            };

            PlayFabMultiplayerAPI.GetMatch(
                request,
                result =>
                {
                    LogDebug($"Match Details Retrieved for Match ID: {result.MatchId}");

                    var matchData = new MatchData { MatchId = result.MatchId };
                    foreach (var player in result.Members)
                    {
                        matchData.Datas.Add(new ParticipantData
                        {
                            EntityId = player.Entity.Id,
                            Attributes = ParseParticipantAttributesBase(player.Attributes?.DataObject)
                        });
                    }

                    OnMatchCompleted(matchData);
                },
                error =>
                {
                    LogDebug($"Error Retrieving Match Details: {error.GenerateErrorReport()}");
                });
        }

        /// <summary>
        /// Parses participant attributes in a generic way. Can be overridden by derived classes for specialized logic.
        /// </summary>
        /// <param name="dataObject">The data object representing participant attributes.</param>
        /// <returns>A <see cref="ParticipantAttributes"/> instance.</returns>
        protected virtual ParticipantAttributes ParseParticipantAttributesBase(object dataObject)
        {
            if (dataObject is IDictionary<string, object> dict)
            {
                return new GenericParticipantAttributes(dict);
            }
            return new GenericParticipantAttributes(null);
        }

        #endregion

        #region Private

        /// <summary>
        /// Invoked when a match is successfully completed.
        /// </summary>
        /// <param name="matchData">The data for the completed match.</param>
        private void OnMatchCompleted(MatchData matchData)
        {
            _matchmakingTicketId = string.Empty;
            _isSearching = false;
            _isMatchFound = true;
            _pollingTokenSource?.Cancel();
            _pollingTokenSource = null;
            MatchCompleted?.Invoke(matchData);
        }

        /// <summary>
        /// Invoked when matchmaking is canceled.
        /// </summary>
        private void OnMatchCanceled()
        {
            _matchmakingTicketId = string.Empty;
            _isSearching = false;
            _isMatchFound = false;
            _pollingTokenSource?.Cancel();
            _pollingTokenSource = null;
            MatchCanceled?.Invoke();
        }

        /// <summary>
        /// Logs a debug message.
        /// </summary>
        /// <param name="message">The message to log.</param>
        protected virtual void LogDebug(string message)
        {
            Logger?.Invoke(message);
        }

        #endregion
    }
}
