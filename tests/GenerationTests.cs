using System.Diagnostics;
using System.Reflection;
using System.Text;
using Xunit;

namespace Cs2Ts.Tests;

public sealed class GenerationTests
{
    [Fact]
    public Task TypesWithoutClosedMatchVersion124ByteForByte() => AssertFixture("Version124");

    [Fact]
    public Task ClosedClassesAndRecordsEmitFlattenedUnions() => AssertFixture("Closed");

    private static async Task AssertFixture(string fixtureName)
    {
        var fixtureRoot = typeof(GenerationTests).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(attribute => attribute.Key == "FixtureRoot").Value!;
        var fixture = Path.Combine(fixtureRoot, fixtureName);
        var expected = Path.Combine(fixture, "Expected");
        var output = Directory.CreateTempSubdirectory("cs2ts-tests-").FullName;

        try
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet",
                WorkingDirectory = Path.Combine(fixture, "Source"),
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false
            };
            startInfo.ArgumentList.Add(Path.Combine(AppContext.BaseDirectory, "Cs2Ts.dll"));
            startInfo.ArgumentList.Add(output);

            using var generator = Process.Start(startInfo)!;
            var stdout = generator.StandardOutput.ReadToEndAsync();
            var stderr = generator.StandardError.ReadToEndAsync();
            await generator.WaitForExitAsync();
            Assert.True(generator.ExitCode == 0, (await stdout) + (await stderr));

            var files = GetTypeScriptFiles(expected);
            Assert.NotEmpty(files);
            Assert.Equal(files, GetTypeScriptFiles(output));

            foreach (var file in files)
            {
                var expectedBytes = await ReadSnapshot(Path.Combine(expected, file));
                var actualBytes = await File.ReadAllBytesAsync(Path.Combine(output, file));
                Assert.True(expectedBytes.AsSpan().SequenceEqual(actualBytes),
                    $"Generated {file} differs from its snapshot.{Environment.NewLine}{Encoding.UTF8.GetString(actualBytes)}");
            }
        }
        finally
        {
            Directory.Delete(output, recursive: true);
        }
    }

    private static async Task<byte[]> ReadSnapshot(string path)
    {
        var bytes = await File.ReadAllBytesAsync(path);
        if (Environment.NewLine == "\n")
            return bytes;

        // The CLI always writes two LF-terminated header lines and uses native newlines for declarations.
        var lines = Encoding.UTF8.GetString(bytes).ReplaceLineEndings("\n").Split('\n', 3);
        return Encoding.UTF8.GetBytes($"{lines[0]}\n{lines[1]}\n{lines[2].ReplaceLineEndings()}");
    }

    private static string[] GetTypeScriptFiles(string root) =>
        Directory.GetFiles(root, "*.ts", SearchOption.AllDirectories)
            .Select(path => Path.GetRelativePath(root, path))
            .Order(StringComparer.Ordinal)
            .ToArray();
}
