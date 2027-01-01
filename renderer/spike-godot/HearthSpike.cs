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
///
/// A desktop run renders the scene into a viewport the size of a headset's display and shows it
/// in a window, with nothing pacing the loop, so a frame's interval is what the frame costs. A
/// headset run renders the same scene through OpenXR in the root viewport, which presents to the
/// compositor alone, and takes its shots from a mono witness of the same scene.
/// </summary>
public partial class HearthSpike : Node
{
    private static readonly ContentHash BoxHash = ContentHash.Of("hearth/spike/box");

    /// <summary>The bone watched to confirm the engine took the poses: the first avatar's left thigh, which the walk cycle swings widest.</summary>
    private static readonly int ProbeBone = Array.FindIndex(Rig.Bones, b => b.Kind == Rig.Kind.UpperLeg && b.Side > 0);

    private readonly Dictionary<UInt128, Avatar> _avatars = [];

    private readonly Dictionary<UInt128, Instances> _instances = [];

    private readonly Dictionary<UInt128, Light3D> _lights = [];

    private StressFeed _feed = null!;

    private SpikeOptions _options = null!;

    private FrameLog _log = null!;

    /// <summary>The fixed camera of a desktop or pinned run, which orbits when asked to.</summary>
    private Camera3D? _camera;

    /// <summary>Where a person stands at the origin looks: eye height, level, forward is -Z in Godot.</summary>
    private static readonly Transform3D Standing = new(Basis.Identity, new Vector3(0, 1.65f, 0));

    /// <summary>The OpenXR interface of a headset run, kept so the setup line can name what the runtime asked for.</summary>
    private XRInterface? _xr;

    /// <summary>The tracked camera of a headset run. A plain camera will not do: the stereo viewport refuses one.</summary>
    private XRCamera3D? _xrCamera;

    /// <summary>Frames in which the engine had written the headset's tracked pose over the standing one, and it was replaced.</summary>
    private int _trackedPoseReplaced;

    /// <summary>The viewport that renders the scene: the root in a headset run, a child of the requested size otherwise.</summary>
    private Viewport _view = null!;

    /// <summary>Where the scene's nodes live: under the rendering viewport.</summary>
    private Node3D _scene = null!;

    /// <summary>
    /// A headset run's witness. The root viewport renders into the compositor's swapchains for the
    /// headset and presents nothing to the window, so a headset run cannot be read back from its
    /// own viewport. This mono viewport shares the root's world and, when asked, draws the same
    /// nodes from the standing pose into a shot. It draws nothing else, so it costs the measurement nothing.
    /// </summary>
    private SubViewport? _witness;

    /// <summary>Shots asked of the witness, drawn by this frame's render and read from its texture by the next.</summary>
    private readonly List<string> _drawnShots = [];

    /// <summary>Set once the last shot has been drawn: the run stays for the frame that reads it, then closes.</summary>
    private bool _ending;

    private Skeleton3D? _probe;

    private Transform3D _lastNodePose;

    private int _nodePoseChanges;

    private ulong? _version;

    private long _lastFrameStart;

    private long _firstFrameStart;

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

        if (_options.Xr)
        {
            EnableXr();
            if (_failed)
            {
                return;
            }

            _view = GetViewport();
            _scene = new Node3D { Name = "Scene" };
            AddChild(_scene);
            AddWitness();
        }
        else
        {
            // A desktop run renders at the headset's pixel count with nothing pacing it, so a
            // frame's interval is what the frame costs. The scene lives in a viewport of that size
            // and the window shows it: a capture from this viewport is the frame that was drawn.
            DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
            var view = new SubViewport
            {
                Name = "View",
                Size = _options.Resolution,
                OwnWorld3D = true,
                RenderTargetUpdateMode = SubViewport.UpdateMode.Always,
                Msaa3D = _options.Msaa,
            };
            AddChild(view);
            var display = new TextureRect
            {
                Name = "Display",
                Texture = view.GetTexture(),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            };
            display.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            AddChild(display);
            _view = view;
            _scene = new Node3D { Name = "Scene" };
            view.AddChild(_scene);
        }

        RenderingServer.ViewportSetMeasureRenderTime(_view.GetViewportRid(), true);

        Camera3D camera;
        if (_xrCamera is not null)
        {
            camera = _xrCamera;
            if (_options.Pin)
            {
                // Replace the tracked pose as late before the draw as the engine allows.
                RenderingServer.FramePreDraw += PinView;
            }
        }
        else
        {
            // Godot's forward is -Z, and the crowd stands that way from the origin.
            camera = new Camera3D { Name = "Eyes", Near = 0.05f, Transform = Standing, Fov = 100f, Current = true };
            _camera = camera;
            _scene.AddChild(camera);
        }
        _scene.AddChild(new DirectionalLight3D
        {
            Name = "Sun",
            Transform = new Transform3D(new Basis(1, 0, 0, 0, 0.866025f, -0.5f, 0, 0.5f, 0.866025f), new Vector3(0, 5, 0)),
            ShadowEnabled = true,
            LightEnergy = 1.2f,
        });
        _scene.AddChild(new WorldEnvironment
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
                 $"avatar_triangles={body.Triangles} avatar_vertices={body.Vertices} surface_format={body.Format} " +
                 $"segments={_options.Segments} msaa={_options.MsaaSamples} " +
                 (_xr is null
                     ? $"xr=False resolution={(int)_view.GetVisibleRect().Size.X}x{(int)_view.GetVisibleRect().Size.Y}"
                     : $"xr={_xr.GetName()} pinned={_options.Pin} eye={(int)_xr.GetRenderTargetSize().X}x{(int)_xr.GetRenderTargetSize().Y} "));

        _log = new FrameLog(_options.FramesOut, paced: _options.Xr);
        SetProcess(true);
    }

    public override void _Process(double delta)
    {
        if (_failed)
        {
            return;
        }

        var start = Stopwatch.GetTimestamp();

        // What the witness drew last frame is on its texture now.
        ReadWitnessShots();
        if (_ending)
        {
            Finish(start);
            return;
        }

        var interval = _lastFrameStart == 0 ? 0 : Milliseconds(start - _lastFrameStart);
        if (_firstFrameStart == 0)
        {
            _firstFrameStart = start;
        }

        _lastFrameStart = start;

        // Only poses move after the first packet. A poses-only frame costs the feed no object per bone
        // and the codec none per pose; the draw list and the lights stand from the full packet.
        var poses = _feed.NextPoses(delta);
        var built = Stopwatch.GetTimestamp();
        var bytes = _feed.EncodePoses(poses);
        var encoded = Stopwatch.GetTimestamp();
        if (!DecodePoses(bytes))
        {
            return;
        }

        var read = Stopwatch.GetTimestamp();
        ApplyPoses(_heldPoses!.AsSpan(0, _heldCount));
        var applied = Stopwatch.GetTimestamp();

        if (_options.Orbit && _camera is not null)
        {
            _camera.Transform = new Transform3D(new Basis(Vector3.Up, 0.6f * MathF.Sin(_feed.Time)), Standing.Origin);
        }

        PinView();

        // Measured once past the warm-up: enough frames, and enough seconds for a machine's burst to be over.
        var elapsed = Milliseconds(start - _firstFrameStart) / 1000;
        _log.Add(new FrameLog.Sample(
            interval,
            Milliseconds(built - start), Milliseconds(encoded - built), Milliseconds(read - encoded), Milliseconds(applied - read),
            RenderingServer.ViewportGetMeasuredRenderTimeGpu(_view.GetViewportRid()),
            (int)Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame), (long)Performance.GetMonitor(Performance.Monitor.RenderTotalPrimitivesInFrame),
            // The engine's own frame as it reports it for the frame before, and the wall clock this one began at.
            Performance.GetMonitor(Performance.Monitor.TimeProcess) * 1000, Performance.GetMonitor(Performance.Monitor.TimePhysicsProcess) * 1000,
            DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()),
            measured: _frames + 1 > _options.Warmup && elapsed >= _options.WarmupSeconds);

        // Did the node take the pose? Its global pose for the probe bone should differ from the
        // frame before, every frame. What the renderer does with it, only a shot can show.
        if (_probe is not null)
        {
            var node = _probe.GetBoneGlobalPose(ProbeBone);
            if (node != _lastNodePose)
            {
                _nodePoseChanges++;
            }

            _lastNodePose = node;
            _version ??= _probe.GetVersion();
        }

        _frames++;
        foreach (var (path, frame) in _options.Shots)
        {
            if (frame == _frames)
            {
                SaveShot(path);
            }
        }

        // The run ends when every limit asked for is reached; with neither, it runs until closed.
        var longEnough = _options.Seconds <= 0 || elapsed >= _options.Seconds;
        var manyEnough = _options.Frames <= 0 || _frames >= _options.Frames;
        if (longEnough && manyEnough && (_options.Frames > 0 || _options.Seconds > 0))
        {
            foreach (var (path, frame) in _options.Shots)
            {
                if (frame == 0)
                {
                    SaveShot(path);
                }
            }

            // A witness shot is drawn by this frame and read by the next.
            if (_drawnShots.Count > 0)
            {
                _ending = true;
                return;
            }

            Finish(start);
        }
    }

    /// <summary>Writes the run's summary and closes, once its last measured frame is logged and its last shot is saved.</summary>
    private void Finish(long start)
    {
        _log.Notes["node_pose_changes"] = _nodePoseChanges;
        _log.Notes["tracked_pose_replaced"] = _trackedPoseReplaced;
        _log.Notes["skeleton_version_first_frame"] = _version ?? 0;
        _log.Notes["skeleton_version_last_frame"] = _probe?.GetVersion() ?? 0;
        _log.Notes["pose_probe"] = $"left upper leg of avatar 0, bone {ProbeBone}";
        var summary = _log.Summary(_feed.Time, Milliseconds(start - _firstFrameStart) / 1000);
        _log.Dispose();
        GD.Print($"HEARTH_SPIKE summary {summary}");
        GetTree().Quit();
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

    private BonePose[]? _heldPoses;

    private int _heldCount;

    /// <summary>Reads a poses-only frame into the buffer kept from frame to frame, making nothing per pose.</summary>
    private bool DecodePoses(ReadOnlySpan<byte> bytes)
    {
        _heldPoses ??= new BonePose[RenderPacket.MaxCount];
        if (!PoseFrame.TryRead(bytes, _heldPoses, out _heldCount, out _, out _, out var error))
        {
            Fail($"Frame {_frames}: the contract codec refused the poses-only frame: {error}");
            return false;
        }

        return true;
    }

    /// <summary>Moves every bone the frame carries, the way Godot's own animation writes them, as position and rotation.</summary>
    private void ApplyPoses(ReadOnlySpan<BonePose> poses)
    {
        foreach (ref readonly var pose in poses)
        {
            if (_avatars.TryGetValue(pose.EntityId, out var avatar))
            {
                var r = pose.Rotation;
                var p = pose.Position;
                var bone = (int)pose.BoneId;
                avatar.Skeleton.SetBonePoseRotation(bone, new Quaternion(r.X, r.Y, r.Z, r.W));
                avatar.Skeleton.SetBonePosePosition(bone, new Vector3(p.X, p.Y, p.Z));
            }
        }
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

                // Written the way Godot's own animation writes them, as position and rotation.
                var bone = (int)pose.BoneId;
                avatar.Skeleton.SetBonePoseRotation(bone, new Quaternion(r[0], r[1], r[2], r[3]));
                avatar.Skeleton.SetBonePosePosition(bone, new Vector3(p[0], p[1], p[2]));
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

            // A mesh instance created in code points at no skeleton: the path is empty, not the
            // parent. Without it the body would be drawn as a static mesh beside an idle skeleton,
            // and nothing would say so. The imported scenes set it in their files.
            var body = new MeshInstance3D { Mesh = avatar.Mesh, Skin = avatar.Skin, Skeleton = new NodePath(".."), MaterialOverride = material, Name = "Body" };
            skeleton.AddChild(body);
            root.AddChild(skeleton);
            _scene.AddChild(root);
            if (body.GetNodeOrNull(body.Skeleton) is not Skeleton3D)
            {
                throw new InvalidOperationException("The avatar body does not resolve to its skeleton; it would never be skinned");
            }

            _avatars[ids[i]] = new Avatar(root, skeleton);
            _probe ??= skeleton;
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
        _scene.AddChild(node);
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
        _scene.AddChild(node);
        _lights[light.EntityId] = node;
        return node;
    }

    /// <summary>Routes the root viewport through OpenXR and mounts the headset's tracked camera, which a pinned run holds at the standing pose.</summary>
    private void EnableXr()
    {
        var openxr = XRServer.FindInterface("OpenXR");
        if (openxr is null || !openxr.IsInitialized())
        {
            Fail("OpenXR is not running. Start the headset's runtime, SteamVR, and run again.");
            return;
        }

        _xr = openxr;
        GetViewport().UseXR = true;

        // The window would keep the first frame it drew and never change it: in XR mode the engine
        // presents to the compositor alone. Out of the way, so that a frozen picture misleads nobody.
        DisplayServer.WindowSetMode(DisplayServer.WindowMode.Minimized);

        // The headset's own camera, under its origin at the floor point where a person would stand.
        var origin = new XROrigin3D { Name = "Headset" };
        _xrCamera = new XRCamera3D { Name = "Eyes", Near = 0.05f, Current = true };
        origin.AddChild(_xrCamera);
        AddChild(origin);
    }

    /// <summary>
    /// Puts the tracked camera back at the standing pose. The headset lies on the desk, pointing
    /// wherever it points; the measurement needs the crowd in view, so the view is pinned here, once
    /// a frame from process and again just before the draw, whichever the engine leaves until last.
    /// </summary>
    private void PinView()
    {
        if (_xrCamera is null || !_options.Pin || IsStanding(_xrCamera.Transform))
        {
            return;
        }

        _xrCamera.Transform = Standing;
        _trackedPoseReplaced++;
    }

    private static bool IsStanding(Transform3D t)
    {
        return t.Origin.DistanceTo(Standing.Origin) < 0.001f && t.Basis.Y.DistanceTo(Vector3.Up) < 0.001f && t.Basis.Z.DistanceTo(Vector3.Back) < 0.001f;
    }

    /// <summary>Stops the spike with a reason on stdout and a failure exit code, instead of a stack trace.</summary>
    private void Fail(string reason)
    {
        _failed = true;
        GD.PushError(reason);
        GD.Print($"HEARTH_SPIKE failed: {reason}");
        GetTree().Quit(1);
    }

    /// <summary>
    /// Writes what the viewport last drew, so a run can be looked at as well as timed. A headset
    /// run asks its witness to draw for the shot, and the next frame reads it off the texture.
    /// </summary>
    private void SaveShot(string path)
    {
        if (DisplayServer.GetName() == "headless")
        {
            return;
        }

        if (_witness is not null)
        {
            _drawnShots.Add(path);
            DrawWitness();
            return;
        }

        var error = _view.GetTexture().GetImage().SavePng(path);
        if (error != Error.Ok)
        {
            GD.PushError($"Could not save the shot to {path}: {error}");
        }
    }

    private void DrawWitness()
    {
        _witness!.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
    }

    /// <summary>
    /// Saves the shots the witness drew last frame. Reading a texture back stalls the loop for a
    /// fifth of a second, so a shot is never asked for inside a measured window.
    /// </summary>
    private void ReadWitnessShots()
    {
        foreach (var path in _drawnShots)
        {
            var error = _witness!.GetTexture().GetImage().SavePng(path);
            if (error != Error.Ok)
            {
                GD.PushError($"Could not save the shot to {path}: {error}");
            }
        }

        _drawnShots.Clear();
    }

    /// <summary>
    /// The witness of a headset run: a mono viewport that shares the root's world, so it draws the
    /// nodes the headset draws. It renders for a shot and at no other time.
    /// </summary>
    private void AddWitness()
    {
        _witness = new SubViewport
        {
            Name = "Witness",
            Size = new Vector2I(672, 746),
            RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled,

            // A witness of motion, not of quality: no MSAA, and a ninth of an eye's pixels.
            Msaa3D = Viewport.Msaa.Disabled,
        };
        AddChild(_witness);
        _witness.AddChild(new Camera3D { Name = "Eyes", Near = 0.05f, Transform = Standing, Fov = 100f, Current = true });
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
