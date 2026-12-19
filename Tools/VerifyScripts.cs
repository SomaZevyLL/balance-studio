using System;
using System.IO;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Emit;

// Run with the Roslyn DLLs shipped alongside Gateway. The SDK's "latest" can be newer.
internal static class VerifyScripts
{
    const string Usings = """
        global using System;
        global using System.Collections.Generic;
        global using System.IO;
        global using System.Linq;
        global using System.Threading;
        global using System.Threading.Tasks;
        global using GameServer.Modding;
        """;

    static int Main(string[] args)
    {
        var options = new CSharpParseOptions(LanguageVersion.Latest);
        var roslyn = typeof(CSharpCompilation).Assembly.GetName().Version;
        Console.WriteLine($"Gateway Roslyn {roslyn}, LanguageVersion.Latest = C# {options.LanguageVersion.ToDisplayString()}");
        SyntaxTree Parse(string path) => CSharpSyntaxTree.ParseText(File.ReadAllText(path), options, path, Encoding.UTF8);

        var files = ModScripts.Sources(args[0]);
        if (files.Length == 0) throw new InvalidOperationException("No script sources found.");
        var references = File.ReadLines(args[1]).Select(path => MetadataReference.CreateFromFile(path));
        var scripts = CSharpCompilation.Create("balance-studio.scripts",
            files.Select(Parse).Append(CSharpSyntaxTree.ParseText(Usings, options)), references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary,
                nullableContextOptions: NullableContextOptions.Enable, optimizationLevel: OptimizationLevel.Debug));

        // Keep the script-only emit separate so checks cannot hide errors or warnings.
        if (!Compile(scripts, $"{files.Length} C# files")) return 1;
        var checks = scripts.WithAssemblyName("StudioChecks").AddSyntaxTrees(Parse(args[2]))
            .WithOptions(scripts.Options.WithOutputKind(OutputKind.ConsoleApplication)
                .WithMainTypeName("BalanceStudio.StudioChecks"));
        return Compile(checks, "StudioChecks") ? 0 : 1;
    }

    static bool Compile(CSharpCompilation compilation, string label)
    {
        using var dll = File.Create(compilation.AssemblyName + ".dll");
        using var pdb = File.Create(compilation.AssemblyName + ".pdb");
        var result = compilation.Emit(dll, pdb, options: new EmitOptions(debugInformationFormat: DebugInformationFormat.PortablePdb));
        var warnings = 0;
        foreach (var diagnostic in result.Diagnostics)
        {
            if (diagnostic.Severity == DiagnosticSeverity.Warning) warnings++;
            if (diagnostic.Severity is DiagnosticSeverity.Error or DiagnosticSeverity.Warning)
                Console.WriteLine(diagnostic);
        }
        if (result.Success) Console.WriteLine($"[OK] Compiled {label} with 0 errors ({warnings} warnings).");
        return result.Success;
    }
}
