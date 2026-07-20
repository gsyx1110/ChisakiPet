using System.IO.Pipes;
using System.IO;
using System.Text;

namespace ChisakiPet.App.Infrastructure;

public enum SingleInstanceRole { Primary, Secondary }

public sealed class SingleInstanceCoordinator : IDisposable
{
    public const string MutexName = @"Local\ChisakiPet.SingleInstance";
    public const string PipeName = "ChisakiPet.Activate";
    public const string ActivationMessage = "activate";

    private readonly Mutex _mutex;
    private readonly CancellationTokenSource _shutdown = new();
    private Task? _listener;

    public SingleInstanceCoordinator()
    {
        _mutex = new Mutex(true, MutexName, out var createdNew);
        Role = DecideRole(createdNew);
    }

    public SingleInstanceRole Role { get; }
    public static SingleInstanceRole DecideRole(bool createdNew) =>
        createdNew ? SingleInstanceRole.Primary : SingleInstanceRole.Secondary;

    public async Task NotifyPrimaryAsync(CancellationToken cancellationToken = default)
    {
        var deadline = DateTimeOffset.UtcNow.AddSeconds(3);
        while (true)
        {
            using var client = new NamedPipeClientStream(".", PipeName, PipeDirection.Out, PipeOptions.Asynchronous);
            try
            {
                await client.ConnectAsync(250, cancellationToken).ConfigureAwait(false);
                await client.WriteAsync(Encoding.UTF8.GetBytes(ActivationMessage), cancellationToken).ConfigureAwait(false);
                return;
            }
            catch (TimeoutException) when (DateTimeOffset.UtcNow < deadline)
            {
                await Task.Delay(100, cancellationToken).ConfigureAwait(false);
            }
        }
    }

    public void Listen(Action activate)
    {
        ArgumentNullException.ThrowIfNull(activate);
        if (Role != SingleInstanceRole.Primary || _listener is not null)
        {
            return;
        }

        _listener = ListenAsync(activate, _shutdown.Token);
    }

    private static async Task ListenAsync(Action activate, CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                await using var server = new NamedPipeServerStream(
                    PipeName, PipeDirection.In, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
                await server.WaitForConnectionAsync(cancellationToken);
                using var reader = new StreamReader(server, Encoding.UTF8, leaveOpen: true);
                if (string.Equals(await reader.ReadToEndAsync(cancellationToken), ActivationMessage, StringComparison.Ordinal))
                {
                    activate();
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return;
            }
        }
    }

    public void Dispose()
    {
        _shutdown.Cancel();
        _shutdown.Dispose();
        if (Role == SingleInstanceRole.Primary)
        {
            _mutex.ReleaseMutex();
        }
        _mutex.Dispose();
    }
}
