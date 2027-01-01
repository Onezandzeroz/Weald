using Hearth.Kernel.Values;
using Hearth.Kernel.Native;

namespace Hearth.Kernel.Schemas;

/// <summary>The definition of core.audioSource: its description, fields and ports are the attributes, which the generator emits as the kernel compiles.</summary>
[NativeComponent(AudioSourceSchema.Name, Description = "Plays an audio clip at the entity's transform. Each listener mixes for its own position; the audio graph is kernel data.")]
public static partial class AudioSourceSchema
{
    public const string Name = "core.audioSource";

    [NativeField(ClipField, "clip", "asset(audio)", Replication = ReplicationPolicy.Lww)]
    public const int ClipField = 1;

    [NativeField(VolumeField, "volume", "float", Default = "1", Unit = "linear", Hint = "0 to 1.")]
    public const int VolumeField = 2;

    [NativeField(LoopField, "loop", "bool", Default = "false")]
    public const int LoopField = 3;

    [NativeField(PlayingField, "playing", "bool", Default = "false", Replication = ReplicationPolicy.Keeper, Hint = "The Keeper decides playback state so every listener agrees.")]
    public const int PlayingField = 4;

    [NativeAction(PlayAction, "play")]
    public const int PlayAction = 1;

    [NativeAction(PauseAction, "pause")]
    public const int PauseAction = 2;

    [NativeAction(SeekAction, "seek", "time: duration")]
    public const int SeekAction = 3;

    [NativeEvent(FinishedEvent, "onFinished")]
    public const int FinishedEvent = 1;
}
