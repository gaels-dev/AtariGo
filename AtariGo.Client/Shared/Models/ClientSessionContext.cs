namespace AtariGo.Client.Shared.Models
{
    public sealed class ClientSessionContext
    {
        public bool IsGuest
        {
            get; init;
        }

        public string PlayerName { get; init; } = "Player";

        public int? PlayerAvatarId { get; init; }

        public string? SessionToken
        {
            get; init;
        }

        public string? GuestCredential
        {
            get; init;
        }
    }
}
