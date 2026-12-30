using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Godot;
using Hearth.Kernel.Ids;
using Hearth.Presentation;

/// <summary>
/// The renderer spike's entry point. Every frame the kernel side builds a packet for a world of
/// avatars, the contract codec turns it into bytes and back, and Godot draws from what was read:
/// the room through instanced meshes, each avatar through its own skeleton. Frame times are written
/// out and summarised, so one run's numbers can be held against another's.
/// </summary>
public partial class HearthSpike : Node3D
{
    private static readonly ContentHash BoxHash = ContentHash.Of("hearth/spike/box");

    /// <summary>Eye height of a person standing at the origin, which is where the fixed view sits.</summary>
    private static readonly Vector3 StandingEye = new(0, 1.65f, 0);

    private readonly Dictionary<UInt128, Avatar> _avatars = [];

    private readonly Dictionary<UInt128, Instances> _instances = [];

    private readonly Dictionary<UInt128, Light3D> _lights = [];

    private StressFeed _feed = null!;

    private SpikeOptions _options = null!;

    private FrameLog _log = null!;

    private Camera3D _camera = null!;

    private long _lastFrameStart;

    private int _frames;

    private bool _failed;

    private sealed record Avatar(Node3D Root, Skeleton3D Skeleton);

    private sealed class Instances(MultiMeshInstance3D node)
    {
        public readonly MultiMeshInstance3D Node = node;

        public int Count;
    }

    public override void _Ready()
    {
        try
        {
            Start();
        }
        catch (Exception error)
        {
            Fail(error.Message);
        }
    }

    private void Start()
    {
        _options = SpikeOptions.Parse(OS.GetCmdlineUserArgs());
        _camera = GetNode<Camera3D>("Camera");

        if (_options.Xr)
        {
            EnableXr(_options.Pin);
        }
        else
        {
            // A desktop run renders at the headset's pixel count with nothing pacing it, so a
            // frame's interval is what the frame costs.
            DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
            var window = GetWindow();
            window.ContentScaleMode = Window.ContentScaleModeEnum.Viewport;
            window.ContentScaleSize = _options.Resolution;
            window.ContentScaleAspect = Window.ContentScaleAspectEnum.Keep;
        }

        if (!_options.Xr || _options.Pin)
        {
            // Godot's forward is -Z, and the crowd stands that way from the origin.
            _camera.Transform = new Transform3D(Basis.Identity, StandingEye);
            _camera.Fov = 100f;
            _camera.Near = 0.05f;
        }

        var viewport = GetViewport();
        viewport.Msaa3D = _options.Msaa;
        RenderingServer.ViewportSetMeasureRenderTime(viewport.GetViewportRid(), true);

        var light = GetNode<DirectionalLight3D>("Light");
        light.ShadowEnabled = true;
        light.LightEnergy = 1.2f;
        AddChild(new WorldEnvironment
        {
            Environment = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Color,
                BackgroundColor = new Color(0.04f, 0.05f, 0.07f),
                AmbientLightSource = Godot.Environment.AmbientSource.Color,
                AmbientLightColor = new Color(0.35f, 0.38f, 0.45f),
                AmbientLightEnergy = 0.8f,
                TonemapMode = Godot.Environment.ToneMapper.Filmic,
            },
        });

        _feed = new StressFeed(RepoRoot(), _options.Avatars, _options.Env);
        var body = AvatarFactory.Build(_options.Segments);
        AddAvatars(body);

        // The first packet is a full reload. Reading it here builds every node the scene needs
        // before the clock starts.
        var first = _feed.Next(0);
        var decoded = Decode(_feed.Encode(first));
        if (decoded is null)
        {
            return;
        }

        Apply(decoded);
        GD.Print($"HEARTH_SPIKE setup: avatars={_feed.AvatarCount} bones={Rig.Bones.Length} poses={decoded.Poses.Count} " +
                 $"draws={decoded.Draws.Count} lights={decoded.Lights.Count} packet_bytes={first.ByteLength} " +
                 $"avatar_triangles={body.Triangles} avatar_vertices={body.Vertices} " +
                 $"segments={_options.Segments} msaa={_options.MsaaSamples} xr={_options.Xr} pinned={_options.Pin} " +
                 $"resolution={(int)viewport.GetVisibleRect().Size.X}x{(int)viewport.GetVisibleRect().Size.Y}");

        _log = new FrameLog(_options.FramesOut, _options.Warmup);
        SetProcess(true);
    }

    public override void _Process(double delta)
    {
        if (_failed)
        {
            return;
        }

        var start = Stopwatch.GetTimestamp();
        var interval = _lastFrameStart == 0 ? 0 : Milliseconds(start - _lastFrameStart);
        _lastFrameStart = start;

        var packet = _feed.Next(delta);
        var built = Stopwatch.GetTimestamp();
        var bytes = _feed.Encode(packet);
        var encoded = Stopwatch.GetTimestamp();
        var decoded = Decode(bytes);
        if (decoded is null)
        {
            return;
        }

        var read = Stopwatch.GetTimestamp();
        Apply(decoded);
        var applied = Stopwatch.GetTimestamp();

        _log.Add(new FrameLog.Sample(
            interval,
            Milliseconds(built - start), Milliseconds(encoded - built), Milliseconds(read - encoded), Milliseconds(applied - read),
            Engine.GetFramesPerSecond(), RenderingServer.ViewportGetMeasuredRenderTimeGpu(GetViewport().GetViewportRid()),
            (int)Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame), (long)Performance.GetMonitor(Performance.Monitor.RenderTotalPrimitivesInFrame)));

        _frames++;
        if (_options.Frames > 0 && _frames >= _options.Frames)
        {
            SaveShot();
            GD.Print($"HEARTH_SPIKE summary {_log.Summary()}");
            _log.Dispose();
            GetTree().Quit();
        }
    }

    /// <summary>Writes what the viewport last drew, so a run can be looked at as well as timed.</summary>
    private void SaveShot()
    {
        if (_options.Shot is null || DisplayServer.GetName() == "headless")
        {
            return;
        }

        var error = GetViewport().GetTexture().GetImage().SavePng(_options.Shot);
        if (error != Error.Ok)
        {
            GD.PushError($"Could not save the shot to {_options.Shot}: {error}");
        }
    }

    /// <summary>Reads one packet. The codec is the same one that wrote it, as it will be in a real client.</summary>
    private RenderPacket? Decode(ReadOnlySpan<byte> bytes)
    {
        if (!RenderPacket.TryRead(bytes, out var packet, out var error))
        {
            Fail($"Frame {_frames}: the contract codec refused the packet: {error}");
            return null;
        }

        return packet;
    }

    /// <summary>Moves every node the packet describes: avatar roots, instanced scene meshes, bone poses, lights.</summary>
    private void Apply(RenderPacket packet)
    {
        foreach (var instances in _instances.Values)
        {
            instances.Count = 0;
        }

        var avatarAddress = Rig.MeshHash.ToPresentationAddress();
        foreach (var draw in packet.Draws)
        {
            var transform = ToGodot(draw.Transform);
            if (draw.MeshHash == avatarAddress)
            {
                if (_avatars.TryGetValue(draw.EntityId, out var avatar))
                {
                    avatar.Root.Transform = transform;
                }

                continue;
            }

            if (!_instances.TryGetValue(draw.MeshHash, out var instances))
            {
                instances = AddInstances(draw.MeshHash);
            }

            // Room is taken in blocks, so the buffer is only reallocated on the rare frame that needs it.
            if (instances.Count >= instances.Node.Multimesh.InstanceCount)
            {
                instances.Node.Multimesh.InstanceCount = (instances.Count / 16 + 1) * 16;
            }

            instances.Node.Multimesh.SetInstanceTransform(instances.Count++, transform);
        }

        foreach (var instances in _instances.Values)
        {
            instances.Node.Multimesh.VisibleInstanceCount = instances.Count;
        }

        foreach (var pose in packet.Poses)
        {
            if (_avatars.TryGetValue(pose.EntityId, out var avatar))
            {
                var r = pose.LocalRotation;
                var p = pose.LocalPosition;
                avatar.Skeleton.SetBonePose((int)pose.BoneId, new Transform3D(new Basis(new Quaternion(r[0], r[1], r[2], r[3])), new Vector3(p[0], p[1], p[2])));
            }
        }

        foreach (var light in packet.Lights)
        {
            if (!_lights.TryGetValue(light.EntityId, out var node))
            {
                node = AddLight(light);
            }

            var position = new Vector3(light.Position[0], light.Position[1], light.Position[2]);
            var direction = new Vector3(light.Direction[0], light.Direction[1], light.Direction[2]);
            if (direction.LengthSquared() > 0f)
            {
                node.LookAtFromPosition(position, position + direction, Vector3.Up);
            }
            else
            {
                node.Position = position;
            }
        }
    }

    private void AddAvatars(AvatarFactory.Avatar avatar)
    {
        var ids = _feed.AvatarIds;
        for (var i = 0; i < ids.Count; i++)
        {
            // A colour per avatar, spread around the wheel, so the crowd reads as people.
            var material = new StandardMaterial3D { AlbedoColor = Color.FromHsv(i * 0.618f % 1f, 0.5f, 0.85f), Roughness = 0.6f };
            var root = new Node3D { Name = $"Avatar {i}" };
            var skeleton = new Skeleton3D { Name = "Skeleton" };
            for (var b = 0; b < Rig.Bones.Length; b++)
            {
                skeleton.AddBone($"{Rig.Bones[b].Kind}{b}");
            }

            for (var b = 0; b < Rig.Bones.Length; b++)
            {
                var bone = Rig.Bones[b];
                var rest = new Transform3D(Basis.Identity, bone.Offset);
                if (bone.Parent >= 0)
                {
                    skeleton.SetBoneParent(b, bone.Parent);
                }

                skeleton.SetBoneRest(b, rest);
                skeleton.SetBonePose(b, rest);
            }

            var body = new MeshInstance3D { Mesh = avatar.Mesh, Skin = avatar.Skin, MaterialOverride = material, Name = "Body" };
            skeleton.AddChild(body);
            root.AddChild(skeleton);
            AddChild(root);
            _avatars[ids[i]] = new Avatar(root, skeleton);
        }
    }

    private Instances AddInstances(UInt128 meshHash)
    {
        // The spike has one mesh for each address it knows and a plain box for the rest.
        var box = new BoxMesh { Size = Vector3.One };
        box.SurfaceSetMaterial(0, new StandardMaterial3D
        {
            AlbedoColor = meshHash == BoxHash.ToPresentationAddress() ? new Color(0.55f, 0.6f, 0.7f) : new Color(0.85f, 0.82f, 0.78f),
            Roughness = 0.9f,
        });
        var node = new MultiMeshInstance3D
        {
            Name = $"Instances {meshHash:X}",
            Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = box, InstanceCount = 16 },
        };
        AddChild(node);
        var instances = new Instances(node);
        _instances[meshHash] = instances;
        return instances;
    }

    private Light3D AddLight(Light light)
    {
        Light3D node = light.Kind switch
        {
            LightKind.Directional => new DirectionalLight3D(),
            LightKind.Point => new OmniLight3D { OmniRange = light.Range },
            _ => new SpotLight3D { SpotRange = light.Range, SpotAngle = light.Angle },
        };
        node.Name = $"Light {light.EntityId:X}";
        node.LightColor = new Color(light.Color[0], light.Color[1], light.Color[2]);
        AddChild(node);
        _lights[light.EntityId] = node;
        return node;
    }

    /// <summary>Routes the viewport through OpenXR, following the headset unless the view is pinned.</summary>
    private void EnableXr(bool pin)
    {
        var openxr = XRServer.FindInterface("OpenXR");
        if (openxr is null || !openxr.IsInitialized())
        {
            Fail("OpenXR is not running. Start the headset's runtime, SteamVR, and run again.");
            return;
        }

        GetViewport().UseXR = true;
        if (!pin)
        {
            var origin = new XROrigin3D { Name = "Headset" };
            origin.AddChild(new XRCamera3D { Name = "Eyes", Current = true, Near = 0.05f });
            AddChild(origin);
            _camera.Current = false;
        }
    }

    /// <summary>Stops the spike with a reason on stdout and a failure exit code, instead of a stack trace.</summary>
    private void Fail(string reason)
    {
        _failed = true;
        GD.PushError(reason);
        GD.Print($"HEARTH_SPIKE failed: {reason}");
        GetTree().Quit(1);
    }

    private static double Milliseconds(long ticks) => ticks * 1000.0 / Stopwatch.Frequency;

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
