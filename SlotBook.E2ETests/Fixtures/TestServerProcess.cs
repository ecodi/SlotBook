using System.Diagnostics;
using System.Net;
using System.Net.Sockets;

namespace SlotBook.E2ETests.Fixtures;

/// <summary>
/// Manages the SlotBook application as a separate process for E2E testing.
/// This provides a real HTTP server that Playwright can connect to.
/// </summary>
public class TestServerProcess : IAsyncDisposable
{
    private Process? _serverProcess;
    private readonly string _baseUrl;
    private readonly int _port;

    public string BaseUrl => _baseUrl;

    public TestServerProcess()
    {
        _port = FindAvailablePort();
        _baseUrl = $"http://localhost:{_port}";
    }

    /// <summary>
    /// Starts the SlotBook application as a background process.
    /// </summary>
    public async Task StartAsync()
    {
        // Find the SlotBook project directory
        var solutionDir = FindSolutionDirectory();
        var projectDir = Path.Combine(solutionDir, "SlotBook");
        var projectFile = Path.Combine(projectDir, "SlotBook.csproj");

        if (!File.Exists(projectFile))
        {
            throw new InvalidOperationException($"SlotBook project not found at: {projectFile}");
        }

        // Configure process start info
        var startInfo = new ProcessStartInfo
        {
            FileName = "dotnet",
            Arguments = $"run --project \"{projectFile}\" --urls {_baseUrl} --no-launch-profile",
            WorkingDirectory = projectDir,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };

        // Set environment variable for Testing mode
        startInfo.Environment["ASPNETCORE_ENVIRONMENT"] = "Testing";

        // Start the process
        _serverProcess = new Process { StartInfo = startInfo };

        // Capture output for debugging
        _serverProcess.OutputDataReceived += (sender, e) =>
        {
            if (!string.IsNullOrWhiteSpace(e.Data))
            {
                Console.WriteLine($"[Server] {e.Data}");
            }
        };

        _serverProcess.ErrorDataReceived += (sender, e) =>
        {
            if (!string.IsNullOrWhiteSpace(e.Data))
            {
                Console.WriteLine($"[Server Error] {e.Data}");
            }
        };

        _serverProcess.Start();
        _serverProcess.BeginOutputReadLine();
        _serverProcess.BeginErrorReadLine();

        // Wait for server to be ready
        await WaitForServerToStart();
    }

    /// <summary>
    /// Waits for the server to respond to HTTP requests.
    /// </summary>
    private async Task WaitForServerToStart()
    {
        var maxAttempts = 30; // 30 seconds max wait
        var delayBetweenAttempts = TimeSpan.FromSeconds(1);

        using var httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(2) };

        for (int i = 0; i < maxAttempts; i++)
        {
            try
            {
                var response = await httpClient.GetAsync(_baseUrl);
                // Server is ready if it responds with ANY HTTP status code
                // (even 500, 401, 302, etc. - it means the app is running)
                Console.WriteLine($"[TestServerProcess] Server is ready at {_baseUrl}");
                return;
            }
            catch (HttpRequestException)
            {
                // Server not ready yet (connection refused, etc.)
            }
            catch (TaskCanceledException)
            {
                // Timeout - server not ready yet
            }

            await Task.Delay(delayBetweenAttempts);
        }

        throw new TimeoutException($"Server did not start within {maxAttempts} seconds at {_baseUrl}");
    }

    /// <summary>
    /// Finds an available port for the test server.
    /// </summary>
    private static int FindAvailablePort()
    {
        using var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        socket.Bind(new IPEndPoint(IPAddress.Loopback, 0));
        return ((IPEndPoint)socket.LocalEndPoint!).Port;
    }

    /// <summary>
    /// Finds the solution directory by walking up from the current directory.
    /// </summary>
    private static string FindSolutionDirectory()
    {
        var currentDir = Directory.GetCurrentDirectory();

        while (currentDir != null)
        {
            // Look for .sln file or SlotBook.csproj
            if (Directory.GetFiles(currentDir, "*.sln").Any() ||
                Directory.Exists(Path.Combine(currentDir, "SlotBook")))
            {
                return currentDir;
            }

            currentDir = Directory.GetParent(currentDir)?.FullName;
        }

        throw new InvalidOperationException("Could not find solution directory");
    }

    /// <summary>
    /// Stops the server process and ensures all resources are cleaned up.
    /// </summary>
    public async ValueTask DisposeAsync()
    {
        if (_serverProcess == null)
        {
            return;
        }

        try
        {
            if (!_serverProcess.HasExited)
            {
                Console.WriteLine($"[TestServerProcess] Stopping server at {_baseUrl}...");

                // Cancel async reads before killing
                _serverProcess.CancelOutputRead();
                _serverProcess.CancelErrorRead();

                // Kill entire process tree to ensure cleanup
                _serverProcess.Kill(entireProcessTree: true);

                // Wait with timeout to prevent hanging
                var exitTask = _serverProcess.WaitForExitAsync();
                var completedTask = await Task.WhenAny(exitTask, Task.Delay(5000));

                if (completedTask != exitTask)
                {
                    Console.WriteLine($"[TestServerProcess] Warning: Server process did not exit within timeout");
                }
                else
                {
                    Console.WriteLine($"[TestServerProcess] Server stopped successfully");
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[TestServerProcess] Error stopping server: {ex.Message}");
        }
        finally
        {
            _serverProcess.Dispose();
            _serverProcess = null;
        }
    }
}
