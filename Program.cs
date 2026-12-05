using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Cs2Ts;

class Program
{
    static async Task<int> Main(string[] args)
    {
        if (args.Length == 1 && args[0] is "--version" or "-v")
        {
            Console.WriteLine(GetVersion());
            return 0;
        }

        if (args.Length == 0 || args.Any(a => a is "--help" or "-h" or "-?"))
        {
            PrintHelp();
            return 0;
        }

        string? outputArg = null;
        var regenHintLines = new List<string>();

        for (int i = 0; i < args.Length; i++)
        {
            var a = args[i];
            if (a == "--regen-hint")
            {
                if (i + 1 >= args.Length)
                {
                    Console.Error.WriteLine("Error: --regen-hint requires a value.");
                    return 0;
                }
                regenHintLines.AddRange(SplitHintLines(args[++i]));
            }
            else if (a.StartsWith("--regen-hint=", StringComparison.Ordinal))
            {
                regenHintLines.AddRange(SplitHintLines(a["--regen-hint=".Length..]));
            }
            else if (outputArg is null)
            {
                outputArg = a;
            }
            else
            {
                Console.Error.WriteLine($"Error: unexpected argument '{a}'.");
                PrintHelp();
                return 0;
            }
        }

        if (outputArg is null)
        {
            PrintHelp();
            return 0;
        }

        var projectRoot = Directory.GetCurrentDirectory();
        var sourceFiles = Directory.EnumerateFiles(projectRoot, "*.cs", SearchOption.AllDirectories)
                                   .Where(p => !p.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase) &&
                                               !p.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase) &&
                                               !p.EndsWith(".g.cs", StringComparison.OrdinalIgnoreCase));

        var parseOptions = new CSharpParseOptions(LanguageVersion.CSharp15);
        var parsedFiles = new List<(string RelativePath, SyntaxTree Tree, BaseTypeDeclarationSyntax[] Types)>();
        foreach (var file in sourceFiles)
        {
            var relativePath = Path.GetRelativePath(projectRoot, file);
            var fileText = await File.ReadAllTextAsync(file);
            var tree = CSharpSyntaxTree.ParseText(fileText, parseOptions, path: file);
            var root = await tree.GetRootAsync();
            var types = root.DescendantNodes().OfType<BaseTypeDeclarationSyntax>()
                .Where(node => HasConvertToTsAttribute(node.AttributeLists))
                .ToArray();
            parsedFiles.Add((relativePath, tree, types));
        }

        // Resolve inheritance across the whole source directory before generating any files.
        var compilation = CSharpCompilation.Create("Cs2TsProjectCompilation")
            .AddReferences(MetadataReference.CreateFromFile(typeof(object).Assembly.Location))
            .AddSyntaxTrees(parsedFiles.Select(file => file.Tree));
        var outputFiles = parsedFiles.Where(file => file.Types.Length > 0)
            .Select(file => (file.RelativePath, file.Types, Model: compilation.GetSemanticModel(file.Tree)))
            .ToArray();

        foreach (var (relativePath, types, model) in outputFiles)
        {
            foreach (var type in types)
            {
                TypeScriptGenerator.RegisterType(type, model, relativePath);
            }
        }

        if (!TypeScriptGenerator.PrepareClosedHierarchies(compilation))
            return 1;

        var outputRoot = Path.GetFullPath(outputArg);

        // Clear the target directory if it exists
        if (Directory.Exists(outputRoot))
        {
            Console.WriteLine($"Clearing target directory: {outputRoot}");
            // First delete all TypeScript files
            foreach (var file in Directory.GetFiles(outputRoot, "*.ts", SearchOption.AllDirectories))
            {
                File.Delete(file);
                Console.WriteLine($"Deleted file: {file}");
            }

            // Then clean up empty directories (bottom-up approach)
            CleanEmptyDirectories(outputRoot);
        }

        Directory.CreateDirectory(outputRoot);

        foreach (var (relativePath, types, model) in outputFiles)
        {
            var combinedContent = TypeScriptGenerator.GenerateFile(types, model, relativePath);
            if (string.IsNullOrWhiteSpace(combinedContent))
                continue;

            var targetPath = Path.Combine(outputRoot, Path.ChangeExtension(relativePath, ".ts"));
            Directory.CreateDirectory(Path.GetDirectoryName(targetPath)!);
            var fileHeader = BuildFileHeader(regenHintLines);
            await File.WriteAllTextAsync(targetPath, fileHeader + combinedContent);
            Console.WriteLine($"Generated {relativePath} -> {Path.GetRelativePath(projectRoot, targetPath)}");
        }

        Console.WriteLine("TypeScript generation completed successfully.");
        CleanEmptyDirectories(outputRoot);
        return 0;
    }

    static string GetVersion()
    {
        var version = typeof(Program).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()
            ?.InformationalVersion ?? "unknown";
        var plusIndex = version.IndexOf('+');
        if (plusIndex >= 0)
            version = version[..plusIndex];
        return version;
    }

    static void PrintHelp()
    {
        Console.WriteLine($"Cs2Ts v{GetVersion()} - C# to TypeScript converter");
        Console.WriteLine();
        Console.WriteLine("Converts C# classes, records, structs, interfaces, and enums marked with");
        Console.WriteLine("[ConvertToTs] into TypeScript type definitions.");
        Console.WriteLine();
        Console.WriteLine("Usage:");
        Console.WriteLine("  cs2ts <outputFolder> [--regen-hint \"<text>\"]");
        Console.WriteLine("                          Generate TypeScript files into the specified folder");
        Console.WriteLine("  cs2ts --help            Show this help message");
        Console.WriteLine("  cs2ts --version         Show the version number");
        Console.WriteLine();
        Console.WriteLine("Arguments:");
        Console.WriteLine("  <outputFolder>          Path where .ts files will be written.");
        Console.WriteLine("                          Existing .ts files in this directory will be deleted.");
        Console.WriteLine();
        Console.WriteLine("Flags:");
        Console.WriteLine("  -h, --help              Show this help message");
        Console.WriteLine("  -v, --version           Show the version number");
        Console.WriteLine("      --regen-hint <text> Add a comment line to every generated file's header.");
        Console.WriteLine("                          Repeat the flag or embed \\n for multiple lines.");
        Console.WriteLine("                          Example: --regen-hint \"Run: pwsh ./tools/regen-types.ps1\"");
        Console.WriteLine();
        Console.WriteLine("The tool scans all .cs files in the current directory (excluding bin/obj)");
        Console.WriteLine("and generates TypeScript for types decorated with [ConvertToTs].");
    }

    static IEnumerable<string> SplitHintLines(string value) =>
        value.Replace("\\r\\n", "\n")
             .Replace("\\n", "\n")
             .Replace("\r\n", "\n")
             .Split('\n');

    static string BuildFileHeader(List<string> regenHintLines)
    {
        var headerLines = new List<string>
        {
            "// This file has been generated by Cs2Ts",
            "// Do not edit as it will be overwritten",
        };
        foreach (var line in regenHintLines)
        {
            headerLines.Add(line.Length == 0 ? "//" : "// " + line);
        }
        return string.Join("\n", headerLines) + "\n";
    }

    static bool HasConvertToTsAttribute(SyntaxList<AttributeListSyntax> lists)
    {
        foreach (var list in lists)
        {
            foreach (var attr in list.Attributes)
            {
                var name = attr.Name.ToString();
                if (name is "ConvertToTs" or "ConvertToTsAttribute") return true;
            }
        }
        return false;
    }

    // Recursively removes empty directories
    static void CleanEmptyDirectories(string directory)
    {
        // Process all subdirectories first (bottom-up)
        foreach (var dir in Directory.GetDirectories(directory))
        {
            CleanEmptyDirectories(dir);
        }
        
        // Check if this directory is now empty
        if (Directory.GetFiles(directory).Length == 0 && 
            Directory.GetDirectories(directory).Length == 0 &&
            !directory.Equals(Path.GetFullPath(directory), StringComparison.OrdinalIgnoreCase))
        {
            Directory.Delete(directory);
            Console.WriteLine($"Deleted empty directory: {directory}");
        }
    }
}
