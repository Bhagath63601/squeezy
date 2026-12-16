// "Lossless" (Squeezy): a file made smaller with nothing in it changed. jpegtran rewrites a JPEG's coded data as it
// is (optimized Huffman tables, progressive), oxipng finds the smallest PNG for the same pixels, and qpdf packs a PDF's
// objects and streams tighter. Each is an optional engine (Settings → Engines); a PNG falls back to ImageMagick at
// zlib's best and a PDF to PDFsharp, while a JPEG has no lossless rewrite without jpegtran. The programs work on plain
// names in the step's work folder: jpegtran on Windows opens paths in the ANSI code page, so a name in any other
// script would not reach it. A result that isn't smaller is left to the preset's "only if smaller" rule.

using Squeezy.Core.Conversion;
using Squeezy.Engines.Infrastructure;
using ImageMagick;

namespace Squeezy.Engines.Compression;

public static class LosslessTools
{
    /// <summary>The package ids of the three engines (Settings → Engines), each also its program's name.</summary>
    public const string Jpegtran = "jpegtran";
    public const string Oxipng = "oxipng";
    public const string Qpdf = "qpdf";

    private static readonly TimeSpan Limit = TimeSpan.FromMinutes(10);

    /// <summary>The program of engine <paramref name="id"/>: the user's own copy, Squeezy's download, or one on the PATH.</summary>
    public static string? Locate(string id)
    {
        var program = id + ".exe";
        return EngineEnvironment.OwnProgram(id, program) ?? EngineEnvironment.BundledProgram(id, program)
            ?? EngineEnvironment.SystemProgram(id, program);
    }

    /// <summary>Whether a step is one these tools take: JPEG or PNG kept as it is, with <c>Image.Lossless</c>.</summary>
    public static bool TakesImage(ConversionStep step) =>
        step.Preset.Image.Lossless && step.From == step.To && step.From is "jpg" or "png";

    public static async Task<IReadOnlyList<string>> ImageAsync(ConversionStep step, IProgress<double>? progress, CancellationToken ct)
    {
        var jpeg = step.From == "jpg";
        var extension = jpeg ? "jpg" : "png";
        var (input, result) = Stage(step, extension);
        try
        {
            if (jpeg)
            {
                var jpegtran = Locate(Jpegtran)
                    ?? throw new ConversionRefusedException("error.needs_jpegtran");
                await RunAsync(jpegtran, ["-copy", "all", "-optimize", "-progressive", "-outfile", result, input], step.WorkDirectory, ct);
            }
            else if (Locate(Oxipng) is { } oxipng)
                await RunAsync(oxipng, ["--opt", "2", "--out", result, input], step.WorkDirectory, ct);
            else
                MagickPng(input, result);
            progress?.Report(0.9);
            return Deliver(step, extension, result);
        }
        finally
        {
            Clean(input, result);
        }
    }

    public static async Task<IReadOnlyList<string>> PdfAsync(ConversionStep step, IProgress<double>? progress, CancellationToken ct,
        Action<string, string> fallback)
    {
        var (input, result) = Stage(step, "pdf");
        try
        {
            if (Locate(Qpdf) is { } qpdf)
                await RunAsync(qpdf, ["--object-streams=generate", "--compress-streams=y", "--recompress-flate", "--compression-level=9",
                    "--", input, result], step.WorkDirectory, ct, warningsAreFine: true);
            else
                fallback(input, result);
            progress?.Report(0.9);
            return Deliver(step, "pdf", result);
        }
        finally
        {
            Clean(input, result);
        }
    }

    /// <summary>The same pixels at zlib's best (all filters tried), metadata and colour profile kept.</summary>
    internal static void MagickPng(string input, string output)
    {
        using var image = new MagickImage(input);
        image.Settings.SetDefine(MagickFormat.Png, "compression-level", "9");
        image.Settings.SetDefine(MagickFormat.Png, "compression-filter", "5");
        image.Settings.SetDefine(MagickFormat.Png, "exclude-chunks", "date");
        image.Write(output, MagickFormat.Png);
    }

    private static (string Input, string Result) Stage(ConversionStep step, string extension)
    {
        Directory.CreateDirectory(step.WorkDirectory);
        var stem = Path.Combine(step.WorkDirectory, "lossless-" + Guid.NewGuid().ToString("N")[..8]);
        var input = stem + "-in." + extension;
        File.Copy(step.InputPath, input);
        return (input, stem + "-out." + extension);
    }

    private static IReadOnlyList<string> Deliver(ConversionStep step, string extension, string result)
    {
        if (!File.Exists(result) || new FileInfo(result).Length == 0)
            throw new InvalidOperationException("The lossless engine wrote no file.");
        var path = step.Output.Allocate(extension);
        if (path is null)
            return [];
        File.Move(result, path, overwrite: true);
        return [path];
    }

    private static async Task RunAsync(string program, string[] arguments, string workDirectory, CancellationToken ct, bool warningsAreFine = false)
    {
        var run = await ProcessRunner.RunAsync(program, arguments, Limit, ct, workingDirectory: workDirectory);
        // qpdf: 3 means it wrote the file and warned about something it repaired on the way.
        if (run.ExitCode != 0 && !(warningsAreFine && run.ExitCode == 3))
        {
            var message = (run.StandardError.Length > 0 ? run.StandardError : run.StandardOutput).Trim();
            throw new InvalidOperationException($"{Path.GetFileNameWithoutExtension(program)} failed ({run.ExitCode}): {message}");
        }
    }

    private static void Clean(params string[] paths)
    {
        foreach (var path in paths)
        {
            try
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
    }
}
