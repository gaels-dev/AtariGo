using Microsoft.EntityFrameworkCore;

using AtariGo.Server.Tests.Features.Social.Support;

namespace AtariGo.Server.Tests.Features.Social.Transport;

internal static class SocialTestFailures
{
    public static Exception Create(string kind)
    {
        return kind switch
        {
            "read" => new FriendTestDatabaseException(false),
            "transientRead" => new FriendTestDatabaseException(true),
            "save" => new DbUpdateException("Private persistence detail."),
            "transientSave" => new DbUpdateException("Private persistence detail.",
                new FriendTestDatabaseException(true)),
            "conflict" => new DbUpdateConcurrencyException("Private concurrency detail."),
            "argument" => new ArgumentException("Private dependency detail.", "configuration"),
            "range" => new ArgumentOutOfRangeException(
                "configuration", "Private dependency detail."),
            "query" => new ArgumentException("Private argument detail.", "query"),
            "targetArgument" => new ArgumentException("Private argument detail.", "friendUserId"),
            "targetRange" => new ArgumentOutOfRangeException(
                "friendUserId", "Private argument detail."),
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };
    }
}
