using Hearth.Kernel.Values;
using Hearth.Kernel.Native;

namespace Hearth.Kernel.Schemas;

/// <summary>The definition of core.mesh: its description, fields and ports are the attributes, which the generator emits as the kernel compiles.</summary>
[NativeComponent(MeshSchema.Name, Description = "Draws a mesh asset at the entity's transform. Assets are content-addressed, so the tenth copy of a mug costs nothing to upload.")]
public static partial class MeshSchema
{
    public const string Name = "core.mesh";

    [NativeField(MeshField, "mesh", "asset(mesh)", Replication = ReplicationPolicy.Lww, Hint = "The mesh asset in the content-addressed store.")]
    public const int MeshField = 1;

    [NativeField(MaterialField, "material", "asset(material)", Replication = ReplicationPolicy.Lww, Hint = "The material asset. None uses the mesh's own.")]
    public const int MaterialField = 2;

    [NativeField(CastsShadowField, "castsShadow", "bool", Default = "true")]
    public const int CastsShadowField = 3;

    [NativeField(TransparentField, "transparent", "bool", Default = "false", Hint = "Draws after opaque geometry, sorted back to front.")]
    public const int TransparentField = 4;

    [NativeField(UiLayerField, "uiLayer", "bool", Default = "false", Hint = "Draws in the interface layer above the scene.")]
    public const int UiLayerField = 5;
}
