using Hearth.Kernel.Model;
using Hearth.Presentation;

namespace Hearth.Kernel.Presentation;

/// <summary>
/// The packets of one world, pulled a frame at a time as a renderer does. The scene, its draws and its lights, is
/// built once for each viewer and kept while the world's revision stands: a still scene costs a packet header a
/// frame however many draws it holds. Poses, panels and particles change a frame at a time and are not the scene's.
/// </summary>
public sealed class ScenePackets
{
    private readonly Dictionary<ResidentId, Scene> _scenes = [];

    private World? _world;

    /// <summary>The packets handed out so far, and how many of them had to build their scene.</summary>
    public (long HandedOut, long Built) Count { get; private set; }

    public RenderPacket Next(World world, ulong frame, WorldView? view = null, bool fullReload = false)
    {
        if (!ReferenceEquals(_world, world))
        {
            _scenes.Clear();
            _world = world;
        }

        // A viewer's scene is kept under their id; the scene without a view, which everyone shares, under none.
        var viewer = view?.Viewer ?? default;
        if (!_scenes.TryGetValue(viewer, out var scene) || scene.Revision != world.Revision)
        {
            var built = PacketBuilder.Build(world, frame, view);
            scene = new Scene(world.Revision, built.Draws, built.Lights);
            _scenes[viewer] = scene;
            Count = (Count.HandedOut + 1, Count.Built + 1);
        }
        else
        {
            Count = (Count.HandedOut + 1, Count.Built);
        }

        return PacketBuilder.Packet(world, frame, scene.Draws, scene.Lights, fullReload);
    }

    private sealed record Scene(ulong Revision, IReadOnlyList<Draw> Draws, IReadOnlyList<Light> Lights);
}
