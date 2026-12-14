using Blazor_RightBar.Session;
using Microsoft.AspNetCore.Components.Server.Circuits;

public class ChatCircuitHandler : CircuitHandler
{
    private static readonly TimeSpan Grace = TimeSpan.FromSeconds(15);

    private readonly UserSession _session;
    private CancellationTokenSource? _cts;

    public ChatCircuitHandler(UserSession session) => _session = session;

    public override Task OnConnectionDownAsync(Circuit circuit, CancellationToken cancellationToken)
    {
        _cts?.Cancel();
        var cts = _cts = new CancellationTokenSource();

        _ = Task.Run(async () =>
        {
            try
            {
                await Task.Delay(Grace, cts.Token);
                await _session.DisconnectAsync();
            }
            catch (OperationCanceledException) { }
            catch (Exception ex) { Console.WriteLine(ex); }
        });

        return Task.CompletedTask;
    }

    public override Task OnConnectionUpAsync(Circuit circuit, CancellationToken cancellationToken)
    {
        _cts?.Cancel();
        return Task.CompletedTask;
    }

    public override async Task OnCircuitClosedAsync(Circuit circuit, CancellationToken cancellationToken)
    {
        _cts?.Cancel();
        await _session.DisconnectAsync();
    }
}
