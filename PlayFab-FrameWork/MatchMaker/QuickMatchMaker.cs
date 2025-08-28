using System.Collections.Generic;

namespace AEB.PlayFab.MatchMaking
{
    /// <summary>
    /// Represents participant attributes specifically for player level.
    /// Inherits from the base <see cref="ParticipantAttributes"/>.
    /// </summary>
    public class LevelParticipantAttributes : ParticipantAttributes
    {
        /// <summary>
        /// The level of the participant.
        /// </summary>
        public int Level { get; set; }
    }

    /// <summary>
    /// Handles quick matchmaking for players using the PlayFab matchmaking system.
    /// This class overrides specific behavior to include and parse "Level" attributes.
    /// </summary>
    public class QuickMatchMaker : MatchMakerBase
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="QuickMatchMaker"/> class with the player's level.
        /// </summary>
        /// <param name="level">The level of the player.</param>
        public QuickMatchMaker(int level)
        {
            _level = level;
        }

        #region Fields

        /// <summary>
        /// The name of the queue used for quick matchmaking.
        /// </summary>
        protected override string QueueName => "QuickMatchQueue";

        /// <summary>
        /// The key used to store the player's level in the matchmaking attributes.
        /// </summary>
        protected const string ATTRIBUTE_KEY = "Level";

        /// <summary>
        /// The level of the current player.
        /// </summary>
        readonly int _level;

        #endregion

        #region Matchmaking Attributes

        /// <summary>
        /// Creates the player's matchmaking attributes.
        /// </summary>
        /// <returns>An object containing the player's level as an attribute.</returns>
        protected override object CreatePlayerAttributesObject()
        {
            return new { Level = _level };
        }

        /// <summary>
        /// Parses participant attributes from the provided data object.
        /// Overrides base parsing to check for the "Level" attribute.
        /// </summary>
        /// <param name="dataObject">The data object containing participant attributes.</param>
        /// <returns>A <see cref="LevelParticipantAttributes"/> instance if the "Level" attribute is found; otherwise, a generic attributes instance.</returns>
        protected override ParticipantAttributes ParseParticipantAttributesBase(object dataObject)
        {
            if (dataObject is IDictionary<string, object> dict && dict.ContainsKey(ATTRIBUTE_KEY))
            {
                if (int.TryParse(dict[ATTRIBUTE_KEY]?.ToString(), out int lvl))
                {
                    return new LevelParticipantAttributes { Level = lvl };
                }
            }

            // Fallback to the base class for generic attributes
            return base.ParseParticipantAttributesBase(dataObject);
        }

        #endregion
    }
}
