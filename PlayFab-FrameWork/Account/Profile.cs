using System;
using UnityEngine;

namespace AEB.PlayFab.Base
{
    /// <summary>
    /// Represents the user profile containing details like profile picture, username, and level.
    /// </summary>
    public class Profile
    {
        /// <summary>
        /// Constructor to initialization.
        /// </summary>
        public Profile() { }

        /// <summary>
        /// Initializes a new instance of the <see cref="Profile"/> class with the specified profile picture, username, and level.
        /// </summary>
        /// <param name="avatar">The profile picture of the user.</param>
        /// <param name="userName">The username of the user.</param>
        /// <param name="level">The level of the user.</param>
        public Profile(Avatar avatar, string userName, string level, Status? status, DateTime? time)
        {
            Avatar = avatar;
            UserName = userName;
            Level = level;
            LastLogInTime = time;
            Status = status;
        }

        /// <summary>
        /// Gets the profile picture of the user.
        /// </summary>
        public Avatar Avatar { get; set; }

        /// <summary>
        /// Gets the username of the user.
        /// </summary>
        public string UserName { get; set; }

        /// <summary>
        /// Gets the level of the user.
        /// </summary>
        public string Level { get; set; }

        /// <summary>
        /// Gets or sets the online status of the user.
        /// </summary>
        public Status? Status { get; set; }

        /// <summary>
        /// Gets or sets the last time the user was online.
        /// </summary>
        public DateTime? LastLogInTime { get; set; }
    }

    /// <summary>
    /// Represents an avatar with a URL link to its image and a Unity Sprite.
    /// </summary>
    public class Avatar
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="Avatar"/> class with the specified link and sprite.
        /// </summary>
        /// <param name="link">The URL link to the avatar image.</param>
        /// <param name="sprite">The Unity Sprite representation of the avatar image.</param>
        public Avatar(string link, Sprite sprite)
        {
            Link = link;
            Sprite = sprite;
        }

        /// <summary>
        /// The URL link to the avatar image.
        /// </summary>
        public string Link { get; set; }

        /// <summary>
        /// The Unity Sprite representation of the avatar image.
        /// </summary>
        public Sprite Sprite { get; set; }
    }
}