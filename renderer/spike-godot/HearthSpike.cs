using System;
using System.IO;
using System.Text.Json;
using Godot;
using Hearth.Presentation;

/// <summary>
/// The renderer spike's entry point. It proves the boundary first: a render packet written by the
/// kernel's contract codec is read back here, inside Godot, by the same codec, and its draws
/// become Godot nodes at the contract's transforms. Everything else in the spike builds on this.
/// </summary>
public partial class HearthSpike : Node3D
{
    public override void _Ready()
    {
        var vector = Path.Combine(RepoRoot(), "specs", "presentation", "vectors", "render-lamp-room.json");
        using var document = JsonDocument.Parse(File.ReadAllText(vector));
        var bytes = Convert.FromHexString(document.RootElement.GetProperty("hex").GetString()!);
        if (!RenderPacket.TryRead(bytes, out var packet, out var error))
        {
            GD.PushError($"Contract decode failed: {error}");
            GetTree().Quit(1);
            return;
        }

        GD.Print($"HEARTH_SPIKE decoded: {packet}");
        foreach (var draw in packet.Draws)
        {
            var box = new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.5f, 0.5f, 0.5f) } };
            box.Transform = ToGodot(draw.Transform);
            AddChild(box);
            GD.Print($"HEARTH_SPIKE draw at {box.Position} flags={draw.Flags}");
        }

        // A headless run ends on its own; a desktop run stays up until closed.
        if (DisplayServer.GetName().ToString() == "headless")
        {
            GetTree().Quit();
        }
    }

    /// <summary>
    /// The contract's twelve floats are a 4x3 matrix in row-vector order: three scaled basis
    /// vectors, then the translation, with p' = p.B + t. Godot's Basis holds the axes as columns,
    /// which are the same three vectors.
    /// </summary>
    private static Transform3D ToGodot(float[] t)
    {
        var x = new Vector3(t[0], t[1], t[2]);
        var y = new Vector3(t[3], t[4], t[5]);
        var z = new Vector3(t[6], t[7], t[8]);
        return new Transform3D(new Basis(x, y, z), new Vector3(t[9], t[10], t[11]));
    }

    private static string RepoRoot()
    {
        var directory = new DirectoryInfo(ProjectSettings.GlobalizePath("res://"));
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Hearth.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new DirectoryNotFoundException("Hearth.slnx not found above the spike project");
    }
}
