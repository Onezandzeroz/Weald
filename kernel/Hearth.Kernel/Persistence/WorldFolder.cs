using Hearth.Kernel.Embers;
using Hearth.Kernel.Errors;
using Hearth.Kernel.Model;
using Hearth.Kernel.Schemas;

namespace Hearth.Kernel.Persistence;

/// <summary>A world folder as loaded: the world, and the Embers its Kindling compiled to, attached to nothing yet.</summary>
public sealed record LoadedWorld(World World, IReadOnlyList<CompiledEmber> Embers, string Folder);

/// <summary>
/// A world folder. <c>world.body.json</c> is the world in the canonical format; <c>kindling/</c> holds
/// the Embers it runs, whose schemas register before the body is read, so a component written as
/// <c>hearth.doors.Door</c> resolves; <c>schemas/</c> holds the native schemas it needs; and
/// <c>world.sha256</c> holds its frozen content hash. A file that is not a folder is a record or a bare
/// body, as before.
/// </summary>
public static class WorldFolder
{
    public const string BodyFile = "world.body.json";

    public const string HashFile = "world.sha256";

    /// <summary>What each mesh in the body costs to draw, as the importer records it; read by the frame budget rule, and not part of the hash.</summary>
    public const string MeshesFile = "meshes.json";

    /// <summary>Loads a world folder, or a record or bare body file. The Embers come back compiled and unattached.</summary>
    public static Result<LoadedWorld> Load(string path)
    {
        if (File.Exists(path))
        {
            var text = File.ReadAllText(path);
            var record = Record.Parse(text);
            if (record.IsOk)
            {
                var fromRecord = record.Value.LoadWorld();
                return fromRecord.IsError ? Result<LoadedWorld>.Fail(fromRecord.Error!) : new LoadedWorld(fromRecord.Value, [], Path.GetDirectoryName(path)!);
            }

            // Not a record: a bare world body is accepted too, as the corpus fixtures are.
            var bare = WorldJson.Parse(text);
            return bare.IsError ? Result<LoadedWorld>.Fail(bare.Error!) : new LoadedWorld(bare.Value, [], string.Empty);
        }

        if (!Directory.Exists(path))
        {
            return Result<LoadedWorld>.Fail(new HearthError(ErrorCode.NotFound, $"No world folder or file at \"{path}\".", path));
        }

        var registry = SchemaRegistry.CreateDefault();
        if (registry.IsError)
        {
            return Result<LoadedWorld>.Fail(registry.Error!);
        }

        var embers = new List<CompiledEmber>();
        var kindling = Path.Combine(path, "kindling");
        if (Directory.Exists(kindling))
        {
            foreach (var file in Directory.GetFiles(kindling, "*.kindling").Order(StringComparer.Ordinal))
            {
                var compiled = EmberCompiler.Compile(File.ReadAllText(file));
                if (compiled.IsError)
                {
                    return Result<LoadedWorld>.Fail(compiled.Error!.At(Path.GetRelativePath(path, file)));
                }

                var registered = registry.Value.Register(compiled.Value.Schema);
                if (registered.IsError)
                {
                    return Result<LoadedWorld>.Fail(registered.Error!);
                }

                embers.Add(compiled.Value);
            }
        }

        var schemas = Path.Combine(path, "schemas");
        if (Directory.Exists(schemas))
        {
            foreach (var file in Directory.GetFiles(schemas, "*.json").Order(StringComparer.Ordinal))
            {
                var registered = registry.Value.RegisterJson(File.ReadAllText(file));
                if (registered.IsError)
                {
                    return Result<LoadedWorld>.Fail(registered.Error!.At(Path.GetRelativePath(path, file)));
                }
            }
        }

        var body = Path.Combine(path, BodyFile);
        if (!File.Exists(body))
        {
            return Result<LoadedWorld>.Fail(new HearthError(ErrorCode.NotFound, $"\"{path}\" holds no {BodyFile}.", path));
        }

        var loaded = WorldJson.Parse(File.ReadAllText(body), registry.Value);
        return loaded.IsError ? Result<LoadedWorld>.Fail(loaded.Error!) : new LoadedWorld(loaded.Value, embers, path);
    }

    /// <summary>The frozen content hash a folder records, or empty where it records none.</summary>
    public static string FrozenHash(string folder)
    {
        var file = Path.Combine(folder, HashFile);
        return File.Exists(file) ? File.ReadAllText(file).Trim() : string.Empty;
    }
}
