using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using Hearth.Kernel.Model;
using Hearth.Presentation;

namespace Hearth.Kernel.Tests;

/// <summary>
/// The architecture rules, checked against the compiled assemblies rather than the source text:
/// a rule that can be bypassed by a one-line project edit is not a rule. The presentation contract
/// is a leaf that knows nothing, and the kernel knows only it and the base class library.
/// </summary>
public class ArchitectureTests
{
    private static readonly Assembly Kernel = typeof(World).Assembly;

    private static readonly Assembly Presentation = typeof(RenderPacket).Assembly;

    private static readonly Assembly Grammar = typeof(Hearth.Kindling.Parser).Assembly;

    /// <summary>Every assembly a build of the kernel references, resolved from its own metadata.</summary>
    private static HashSet<string> ReferencesOf(Assembly assembly)
    {
        using var stream = File.OpenRead(assembly.Location);
        using var pe = new PEReader(stream);
        var metadata = pe.GetMetadataReader();
        return metadata.AssemblyReferences.Select(handle => metadata.GetString(metadata.GetAssemblyReference(handle).Name)!).ToHashSet(StringComparer.Ordinal);
    }

    private static HashSet<string> FrameworkAssemblies()
    {
        // Everything the shared framework ships: the base class library and nothing product-specific.
        var dir = Path.GetDirectoryName(typeof(object).Assembly.Location)!;
        return Directory.GetFiles(dir, "*.dll").Select(static f => Path.GetFileNameWithoutExtension(f)!).ToHashSet(StringComparer.Ordinal);
    }

    [Fact]
    public void The_presentation_contract_references_only_the_base_class_library()
    {
        var references = ReferencesOf(Presentation);
        var framework = FrameworkAssemblies();

        Assert.DoesNotContain("Hearth.Kernel", references);
        Assert.DoesNotContain("Hearth.Host", references);
        Assert.All(references, name => Assert.Contains(name, framework));
    }

    [Fact]
    public void The_kernel_references_only_the_presentation_contract_the_grammar_and_the_base_class_library()
    {
        var references = ReferencesOf(Kernel);
        var framework = FrameworkAssemblies();

        Assert.Contains("Hearth.Presentation", references);
        Assert.Contains("Hearth.Kindling", references);
        Assert.DoesNotContain("Hearth.Host", references);
        Assert.All(references.Where(static r => r is not ("Hearth.Presentation" or "Hearth.Kindling")), name => Assert.Contains(name, framework));
    }

    [Fact]
    public void The_grammar_is_a_leaf_and_links_no_kernel_types()
    {
        var references = ReferencesOf(Grammar);
        var framework = FrameworkAssemblies();

        Assert.DoesNotContain("Hearth.Kernel", references);
        Assert.DoesNotContain("Hearth.Presentation", references);
        Assert.All(references, name => Assert.Contains(name, framework));
    }

    [Fact]
    public void No_renderer_engine_cloud_or_model_provider_is_reachable_from_the_kernel()
    {
        string[] forbidden =
        [
            "Godot", "GodotSharp", "Unity", "UnityEngine", "UnityEditor", "Stride", "MonoGame", "OpenTK", "Silk.NET",
            "SharpDX", "Vortice", "AWS", "Amazon", "Azure", "Google.Cloud", "Confluent", "OpenAI", "Anthropic",
        ];

        var references = ReferencesOf(Kernel).Concat(ReferencesOf(Presentation));
        foreach (var name in forbidden)
        {
            Assert.False(references.Any(r => r.StartsWith(name, StringComparison.Ordinal)), $"\"{name}\" is reachable from the kernel");
        }
    }

    [Fact]
    public void No_namespace_of_the_kernel_names_a_renderer_engine_cloud_or_provider()
    {
        var namespaces = Kernel.GetTypes().Select(static t => t.Namespace ?? string.Empty)
            .Concat(Presentation.GetTypes().Select(static t => t.Namespace ?? string.Empty))
            .Distinct()
            .ToArray();

        string[] forbidden = ["Godot", "Unity", "Engine", "Renderer", "Cloud", "Aws", "Azure", "OpenAI", "Provider"];
        foreach (var name in forbidden)
        {
            Assert.DoesNotContain(namespaces, n => n.Contains(name, StringComparison.OrdinalIgnoreCase));
        }
    }

    [Fact]
    public void The_presentation_contract_carries_no_kernel_type_in_its_public_surface()
    {
        // A renderer that takes a packet must never need the kernel to understand it.
        foreach (var type in Presentation.GetExportedTypes())
        {
            foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
            {
                Assert.All(method.GetParameters(), p => Assert.NotEqual(Kernel, p.ParameterType.Assembly));
                if (method.ReturnType != typeof(void))
                {
                    Assert.NotEqual(Kernel, method.ReturnType.Assembly);
                }
            }

            foreach (var ctor in type.GetConstructors())
            {
                Assert.All(ctor.GetParameters(), p => Assert.NotEqual(Kernel, p.ParameterType.Assembly));
            }
        }
    }
}
