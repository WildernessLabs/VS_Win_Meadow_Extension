using Newtonsoft.Json;
using System;
using System.Collections.Concurrent;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace Meadow.Tests
{
    public class DapDeploymentHelperTests
    {
        private static readonly TimeSpan Long = TimeSpan.FromSeconds(30);
        private static readonly TimeSpan Short = TimeSpan.FromMilliseconds(500);

        private readonly ConcurrentQueue<string> log = new ConcurrentQueue<string>();

        private DapDeploymentHelper CreateHelper() => new DapDeploymentHelper(log.Enqueue, "adapter.exe");

        private bool Logged(string text) => log.Any(line => line.Contains(text));

        // The adapter writes a header line, a blank line, then the JSON with no line break after it
        private static string Message(object body)
        {
            var json = JsonConvert.SerializeObject(body);
            return $"Content-Length: {Encoding.UTF8.GetByteCount(json)}\r\n\r\n{json}";
        }

        private static string Event(string name, object body = null) => Message(new { type = "event", @event = name, body });

        private Task<bool> Monitor(string stdout, TimeSpan? timeout = null) =>
            CreateHelper().MonitorDeploymentAsync(new StringReader(stdout), new StringReader(""), timeout ?? Long, CancellationToken.None);

        [Fact]
        public async Task TerminatedEventMeansTheDeploySucceeded()
        {
            var output = Event("output", new { output = "Deploying app" }) + Event("terminated");

            Assert.True(await Monitor(output));
            Assert.True(Logged("Deploying app"));
        }

        [Fact]
        public async Task ZeroExitCodeMeansTheDeploySucceeded()
        {
            Assert.True(await Monitor(Event("exited", new { exitCode = 0 })));
        }

        [Fact]
        public async Task NonZeroExitCodeFails()
        {
            Assert.False(await Monitor(Event("exited", new { exitCode = 1 })));
            Assert.True(Logged("exited with code 1"));
        }

        [Fact]
        public async Task FailedLaunchReportsTheAdaptersMessage()
        {
            var response = Message(new { type = "response", command = "launch", success = false, message = "Wrong target framework" });

            Assert.False(await Monitor(response));
            Assert.True(Logged("Wrong target framework"));
        }

        [Fact]
        public async Task OutputEndingWithoutAResultFails()
        {
            Assert.False(await Monitor(Event("output", new { output = "Deploying app" })));
        }

        [Fact]
        public async Task SilentAdapterTimesOutEvenWhileAReadIsPending()
        {
            using (var stdout = new FeedReader())
            using (var stderr = new FeedReader())
            {
                var result = CreateHelper().MonitorDeploymentAsync(stdout, stderr, Short, CancellationToken.None);

                Assert.Same(result, await Task.WhenAny(result, Task.Delay(Long)));
                Assert.False(await result);
                Assert.True(Logged("timed out"));
            }
        }

        [Fact]
        public async Task OutputRestartsTheTimeout()
        {
            using (var stdout = new FeedReader())
            using (var stderr = new FeedReader())
            {
                var timeout = TimeSpan.FromSeconds(2);
                var result = CreateHelper().MonitorDeploymentAsync(stdout, stderr, timeout, CancellationToken.None);

                // Twice as long as the timeout in all, with no gap near it
                for (var i = 0; i < 8; i++)
                {
                    await Task.Delay(TimeSpan.FromMilliseconds(500));
                    stderr.Add("still publishing");
                }
                Assert.False(result.IsCompleted);

                var terminated = JsonConvert.SerializeObject(new { type = "event", @event = "terminated" });
                stdout.Add($"Content-Length: {terminated.Length}");
                stdout.Add("");
                stdout.AddText(terminated);

                Assert.True(await result);
                Assert.False(Logged("timed out"));
            }
        }

        [Fact]
        public async Task CancellingStopsTheWait()
        {
            using (var stdout = new FeedReader())
            using (var stderr = new FeedReader())
            using (var cancel = new CancellationTokenSource())
            {
                var result = CreateHelper().MonitorDeploymentAsync(stdout, stderr, Long, cancel.Token);
                cancel.Cancel();

                Assert.False(await result);
                Assert.True(Logged("cancelled"));
            }
        }

        /// <summary>A reader whose reads stay pending until a test supplies the text, as a process pipe does.</summary>
        private sealed class FeedReader : TextReader
        {
            private readonly BlockingCollection<string> items = new BlockingCollection<string>();

            public void Add(string line) => items.Add(line);

            public void AddText(string text) => items.Add(text);

            public override Task<string> ReadLineAsync() => Task.Run(() => Take());

            public override Task<int> ReadAsync(char[] buffer, int index, int count) => Task.Run(() =>
            {
                var text = Take() ?? "";
                var length = Math.Min(count, text.Length);
                text.CopyTo(0, buffer, index, length);
                return length;
            });

            private string Take()
            {
                try { return items.Take(); }
                catch (InvalidOperationException) { return null; }
            }

            protected override void Dispose(bool disposing) => items.CompleteAdding();
        }
    }
}
