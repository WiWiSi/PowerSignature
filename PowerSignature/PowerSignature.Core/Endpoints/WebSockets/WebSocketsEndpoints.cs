using System.Net.WebSockets;
using PowerSignature.Application.Interfaces;
using PowerSignature.Core.Abstractions;

namespace PowerSignature.Core.Endpoints.WebSockets;

public class WebSocketsEndpoints : IEndpointModule
{
    public void MapEndpoints(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/ws").RequireAuthorization();
        group.Map("/monitoring-signature", async (HttpContext context) =>
            {
                if (!context.WebSockets.IsWebSocketRequest)
                {
                    context.Response.StatusCode = StatusCodes.Status400BadRequest;
                    await context.Response.WriteAsync("WebSocket request expected.");
                    return;
                }

                var equipmentId = context.Request.Query["equipmentId"].ToString();
                if (string.IsNullOrWhiteSpace(equipmentId))
                {
                    equipmentId = IMonitoringSignatureStream.AllEquipmentKey;
                }

                using var socket = await context.WebSockets.AcceptWebSocketAsync();
                var stream = context.RequestServices.GetRequiredService<IMonitoringSignatureStream>();
                var clientId = await stream.AddClientAsync(equipmentId, socket, context.RequestAborted);
                var receiveBuffer = new byte[256];

                try
                {
                    while (socket.State == WebSocketState.Open && !context.RequestAborted.IsCancellationRequested)
                    {
                        var result = await socket.ReceiveAsync(receiveBuffer, context.RequestAborted);
                        if (result.MessageType == WebSocketMessageType.Close)
                        {
                            break;
                        }
                    }
                }
                catch (OperationCanceledException)
                {
                }
                finally
                {
                    await stream.RemoveClientAsync(equipmentId, clientId);
                    if (socket.State == WebSocketState.Open)
                    {
                        await socket.CloseAsync(
                            WebSocketCloseStatus.NormalClosure,
                            "Disconnected",
                            CancellationToken.None);
                    }
                }
            })
            .ExcludeFromDescription();
    }
}
