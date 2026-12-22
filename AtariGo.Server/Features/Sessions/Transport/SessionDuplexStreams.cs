using Grpc.Core;

using AtariGo.Contracts;

namespace AtariGo.Server.Features.Sessions.Transport;

internal sealed record SessionDuplexStreams(
    IAsyncStreamReader<SessionClientEvent> RequestStream,
    IServerStreamWriter<SessionServerEvent> ResponseStream);
