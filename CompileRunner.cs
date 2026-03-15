using System.Diagnostics;
using System.Text;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace CobaltOs.Engine.Runs
{
    public enum SourceType
    {
        CSharp,
        External
    }

    public sealed record CompileRequest(
        SourceType Type,
        IReadOnlyList<string> SourceFiles,
        IReadOnlyList<string> LibraryPaths,
        string OutputPath,
        bool BuildExe = true,
        string? AssemblyName = null,
        string? ExeEntryTypeFullName = null,     // optional: "MyNamespace.Program"
        IReadOnlyList<string>? ExternalCommand = null // for SourceType.External: ["clang", "...args..."]
    );

    public sealed record CompileResult(
        bool Success,
        int ExitCode,
        string Output,
        IReadOnlyList<string> Errors
    );

    public static class CompilerRunner
    {
        public static CompileResult Compile(CompileRequest req)
        {
            ValidateRequest(req);

            return req.Type switch
            {
                SourceType.CSharp => CompileCSharp(req),
                SourceType.External => RunExternal(req),
                _ => new CompileResult(false, 1, "", ["Unknown source type."])
            };
        }

        private static void ValidateRequest(CompileRequest req)
        {
            if (req.SourceFiles.Count == 0)
                throw new ArgumentException("No source files provided.");

            foreach (var f in req.SourceFiles)
                if (!File.Exists(f)) throw new FileNotFoundException($"Source file not found: {f}");

            var outDir = Path.GetDirectoryName(req.OutputPath);
            if (!string.IsNullOrWhiteSpace(outDir))
                Directory.CreateDirectory(outDir);

            foreach (var lib in req.LibraryPaths)
            {
                if (!File.Exists(lib))
                    throw new FileNotFoundException($"Library/reference not found: {lib}");
            }
        }

        // -------- C# via Roslyn (works well with only: type + libs + paths) --------
        private static CompileResult CompileCSharp(CompileRequest req)
        {
            var trees = new List<SyntaxTree>(req.SourceFiles.Count);
            var parseOptions = new CSharpParseOptions(LanguageVersion.Latest);

            foreach (var file in req.SourceFiles)
            {
                var code = File.ReadAllText(file);
                trees.Add(CSharpSyntaxTree.ParseText(code, parseOptions, path: file, encoding: Encoding.UTF8));
            }

            var references = new List<MetadataReference>();

            // Reference currently loaded .NET runtime assemblies automatically.
            foreach (var r in GetTrustedPlatformAssemblyReferences())
                references.Add(r);

            // Add user-provided library DLLs.
            foreach (var libPath in req.LibraryPaths.Distinct(StringComparer.OrdinalIgnoreCase))
                references.Add(MetadataReference.CreateFromFile(Path.GetFullPath(libPath)));

            var asmName = string.IsNullOrWhiteSpace(req.AssemblyName)
                ? Path.GetFileNameWithoutExtension(req.OutputPath)
                : req.AssemblyName!;

            var outputKind = req.BuildExe ? OutputKind.ConsoleApplication : OutputKind.DynamicallyLinkedLibrary;

            var compilationOptions = new CSharpCompilationOptions(outputKind)
                .WithOptimizationLevel(OptimizationLevel.Release)
                .WithNullableContextOptions(NullableContextOptions.Enable);

            if (req.BuildExe && !string.IsNullOrWhiteSpace(req.ExeEntryTypeFullName))
            {
                compilationOptions = compilationOptions.WithMainTypeName(req.ExeEntryTypeFullName);
            }

            var compilation = CSharpCompilation.Create(
                asmName,
                syntaxTrees: trees,
                references: references,
                options: compilationOptions
            );

            using var peStream = File.Create(req.OutputPath);

            var emitResult = compilation.Emit(peStream);

            var errors = emitResult.Diagnostics
                .Where(d => d.Severity == DiagnosticSeverity.Error)
                .Select(d => d.ToString())
                .ToList();

            var output = string.Join(Environment.NewLine, emitResult.Diagnostics.Select(d => d.ToString()));

            return new CompileResult(
                Success: emitResult.Success,
                ExitCode: emitResult.Success ? 0 : 1,
                Output: output,
                Errors: errors
            );
        }

        private static IEnumerable<MetadataReference> GetTrustedPlatformAssemblyReferences()
        {
            var tpa = AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") as string;
            if (string.IsNullOrWhiteSpace(tpa))
            {
                // Fallback: reference core libs from current runtime
                var core = typeof(object).Assembly.Location;
                yield return MetadataReference.CreateFromFile(core);
                yield break;
            }

            var paths = tpa.Split(Path.PathSeparator)
                .Where(p => p.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
                .Distinct(StringComparer.OrdinalIgnoreCase);

            foreach (var p in paths)
            {
                if (File.Exists(p))
                    yield return MetadataReference.CreateFromFile(p);
            }
        }

        // -------- External toolchain runner (for C/C++/Java/etc) --------
        public static CompileResult RunExternal(CompileRequest req)
        {
            if (req.ExternalCommand is null || req.ExternalCommand.Count == 0)
                return new CompileResult(false, 1, "", ["ExternalCommand is required for SourceType.External."]);

            var exe = req.ExternalCommand[0];
            var args = req.ExternalCommand.Skip(1).ToList();

            // If you want, you can auto-append sources/libs/output here,
            // but for most toolchains you need precise flags, so we keep it explicit.
            return RunProcess(exe, args);
        }

        public static CompileResult RunProcess(string fileName, IReadOnlyList<string> args)
        {
            var psi = new ProcessStartInfo
            {
                FileName = fileName,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            foreach (var a in args)
                psi.ArgumentList.Add(a);

            using var p = Process.Start(psi);
            if (p is null)
                return new CompileResult(false, 1, "", [$"Failed to start process: {fileName}"]);

            var stdout = p.StandardOutput.ReadToEnd();
            var stderr = p.StandardError.ReadToEnd();
            p.WaitForExit();

            var outText = stdout + (string.IsNullOrWhiteSpace(stderr) ? "" : Environment.NewLine + stderr);
            var errs = string.IsNullOrWhiteSpace(stderr) ? Array.Empty<string>() : [stderr.Trim()];

            return new CompileResult(p.ExitCode == 0, p.ExitCode, outText, errs);
        }
    }
}