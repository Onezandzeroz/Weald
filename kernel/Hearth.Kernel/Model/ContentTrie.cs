using System.Buffers;
using System.Buffers.Binary;
using System.Numerics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Hearth.Kernel.Ids;
using Hearth.Kernel.Persistence;
using Hearth.Kernel.Schemas;
using Hearth.Kernel.Values;

namespace Hearth.Kernel.Model;

/// <summary>What the last update of the content hash cost: the leaves rewritten and the nodes rehashed above them.</summary>
public readonly record struct ContentHashCost(long Leaves, long Nodes);

/// <summary>
/// The content hash of a world's shared state as a trie. Each entity and each component is a leaf, found by the
/// nibbles of its id through sixteen-way nodes: a slot with one key holds the leaf, a slot with several holds a
/// node. An entity's leaf hashes its canonical fields; a component's adds its owner, schema and version; and the
/// world's hash joins the two roots with the root id and name. Because the shape follows from the set of ids alone,
/// a world hashes the same however it was built, and a change rewrites its own leaf and the nodes above it, whatever
/// the size of the world. Two tries can be walked side by side to find where two worlds differ. Drafts are not shared
/// state and have no leaves.
/// </summary>
internal sealed class ContentTrie
{
    private const int HashLength = 32;

    private static ReadOnlySpan<byte> Domain => "hearth.content-hash/1"u8;

    private readonly World _world;

    private readonly ArrayBufferWriter<byte> _buffer = new();

    private readonly Utf8JsonWriter _writer;

    private readonly HashSet<ElementId> _dirty = [];

    // One scratch buffer serves every input; a leaf copies its hash out of it before anything reuses the buffer.
    private byte[] _scratch = new byte[256];

    private long _nodes;

    private Node _entities = new();

    private Node _components = new();

    private bool _all = true;

    private ContentHash _root;

    internal ContentTrie(World world)
    {
        _world = world;
        _writer = new Utf8JsonWriter(_buffer, ValueJson.CanonicalWriterOptions());
    }

    /// <summary>The cost of the last update, in leaves rewritten and nodes rehashed. An update with nothing to do keeps the one before.</summary>
    public ContentHashCost Cost { get; private set; }

    public ContentHash Root
    {
        get
        {
            CatchUp();
            return _root;
        }
    }

    /// <summary>Marks an element: its leaf is out of date, or it has joined or left the shared state.</summary>
    public void Touch(ElementId id)
    {
        if (!_all)
        {
            _dirty.Add(id);
        }
    }

    /// <summary>Brings the trie up to date with the world: only what was marked since the last time is visited.</summary>
    public void CatchUp()
    {
        if (!_all && _dirty.Count == 0)
        {
            return;
        }

        var leaves = 0L;
        _nodes = 0;
        if (_all)
        {
            _entities = new Node();
            _components = new Node();
            Hash(_entities);
            Hash(_components);
            foreach (var entity in _world.SessionEntities())
            {
                Put(_entities, entity.Id, EntityLeaf(entity));
                leaves++;
            }

            foreach (var component in _world.SessionComponents())
            {
                Put(_components, component.Id, ComponentLeaf(component));
                leaves++;
            }

            _dirty.Clear();
            _all = false;
        }
        else
        {
            foreach (var id in _dirty)
            {
                if (_world.TryGetEntity(id, out var entity) && !_world.BornIn(id).IsDraft)
                {
                    Put(_entities, id, EntityLeaf(entity));
                    leaves++;
                }
                else if (Take(_entities, id))
                {
                    leaves++;
                }

                if (_world.GetComponent(id) is { } component && !_world.BornIn(id).IsDraft)
                {
                    Put(_components, id, ComponentLeaf(component));
                    leaves++;
                }
                else if (Take(_components, id))
                {
                    leaves++;
                }
            }

            _dirty.Clear();
        }

        _root = Join();
        Cost = new ContentHashCost(leaves, _nodes);
    }

    /// <summary>The elements whose leaves differ between two tries, on either side. A differing root id is reported as the root.</summary>
    public static IReadOnlyList<ElementId> Differences(ContentTrie left, ContentTrie right)
    {
        var differences = new List<ElementId>();
        if (left.Root.Equals(right.Root))
        {
            return differences;
        }

        if (left._world.Root != right._world.Root)
        {
            differences.Add(left._world.Root);
        }

        Differ(left._entities, right._entities, differences);
        Differ(left._components, right._components, differences);
        return differences;
    }

    private static void Differ(Node left, Node right, List<ElementId> differences)
    {
        for (var nibble = 0; nibble < 16; nibble++)
        {
            var bit = 1 << nibble;
            var hasLeft = (left.Bitmap & bit) != 0;
            var hasRight = (right.Bitmap & bit) != 0;
            if (!hasLeft && !hasRight)
            {
                continue;
            }

            var a = hasLeft ? left.Kids[Slot(left.Bitmap, nibble)] : null;
            var b = hasRight ? right.Kids[Slot(right.Bitmap, nibble)] : null;
            if (a is Node x && b is Node y)
            {
                if (!x.Hash.AsSpan().SequenceEqual(y.Hash))
                {
                    Differ(x, y, differences);
                }
            }
            else if (a is Leaf p && b is Leaf q && p.Id == q.Id)
            {
                if (!p.Hash.AsSpan().SequenceEqual(q.Hash))
                {
                    differences.Add(p.Id);
                }
            }
            else
            {
                // Different keys under one slot, or a key on one side only.
                Gather(a, differences);
                Gather(b, differences);
            }
        }
    }

    private static void Gather(Kid? kid, List<ElementId> differences)
    {
        if (kid is Leaf leaf)
        {
            differences.Add(leaf.Id);
        }
        else if (kid is Node node)
        {
            foreach (var child in node.Kids)
            {
                Gather(child, differences);
            }
        }
    }

    // ---------------------------------------------------------------- leaves

    /// <summary>The digest of <c>0 'e'</c>, the id, and the fields as the canonical document writes them.</summary>
    private ReadOnlySpan<byte> EntityLeaf(Entity entity)
    {
        var json = Fields(entity.Fields, _world.SchemaOf(entity.Id));
        var length = 18 + json.Length;
        var scratch = Scratch(length + HashLength);
        var input = scratch[..length];
        input[0] = 0;
        input[1] = (byte)'e';
        entity.Id.WriteBytes(input[2..]);
        json.CopyTo(input[18..]);
        Release();
        return Digest(input, scratch[length..]);
    }

    /// <summary>The digest of <c>0 'c'</c>, the id, the owner, the schema name, the major and minor, and the fields.</summary>
    private ReadOnlySpan<byte> ComponentLeaf(Component component)
    {
        var name = Encoding.UTF8.GetByteCount(component.SchemaName);
        var json = Fields(component.Fields, component.Schema);
        var length = 44 + name + json.Length;
        var scratch = Scratch(length + HashLength);
        var input = scratch[..length];
        input[0] = 0;
        input[1] = (byte)'c';
        component.Id.WriteBytes(input[2..]);
        component.Owner.WriteBytes(input[18..]);
        BinaryPrimitives.WriteUInt16LittleEndian(input[34..], (ushort)name);
        Encoding.UTF8.GetBytes(component.SchemaName, input[36..]);
        BinaryPrimitives.WriteInt32LittleEndian(input[(36 + name)..], component.Major);
        BinaryPrimitives.WriteInt32LittleEndian(input[(40 + name)..], component.Minor);
        json.CopyTo(input[(44 + name)..]);
        Release();
        return Digest(input, scratch[length..]);
    }

    /// <summary>Writes the SHA-256 of the input into the destination, which must hold 32 bytes.</summary>
    private static ReadOnlySpan<byte> Digest(ReadOnlySpan<byte> input, Span<byte> destination)
    {
        SHA256.HashData(input, destination);
        return destination;
    }

    /// <summary>An element's fields exactly as the canonical document writes them, in the JSON buffer until <see cref="Release"/>.</summary>
    private ReadOnlySpan<byte> Fields(FieldSet fields, Schema? schema)
    {
        WorldJson.WriteFields(_writer, fields, schema);
        _writer.Flush();
        return _buffer.WrittenSpan;
    }

    private void Release()
    {
        _writer.Reset();
        _buffer.Clear();
    }

    private Span<byte> Scratch(int length)
    {
        if (_scratch.Length < length)
        {
            _scratch = new byte[Math.Max(length, _scratch.Length * 2)];
        }

        return _scratch.AsSpan(0, length);
    }

    /// <summary>The domain, the format, the root id, the name and the two roots.</summary>
    private ContentHash Join()
    {
        var name = _world.Name ?? string.Empty;
        var length = Encoding.UTF8.GetByteCount(name);
        var input = Scratch(Domain.Length + 24 + length + 2 * HashLength);
        Domain.CopyTo(input);
        BinaryPrimitives.WriteInt32LittleEndian(input[Domain.Length..], WorldJson.FormatVersion);
        _world.Root.WriteBytes(input[(Domain.Length + 4)..]);
        BinaryPrimitives.WriteInt32LittleEndian(input[(Domain.Length + 20)..], length);
        Encoding.UTF8.GetBytes(name, input[(Domain.Length + 24)..]);
        _entities.Hash.CopyTo(input[(Domain.Length + 24 + length)..]);
        _components.Hash.CopyTo(input[(Domain.Length + 24 + length + HashLength)..]);
        return Digest(input[..(Domain.Length + 24 + length + 2 * HashLength)]);
    }

    private static ContentHash Digest(ReadOnlySpan<byte> input)
    {
        Span<byte> hash = stackalloc byte[HashLength];
        SHA256.HashData(input, hash);
        return ContentHash.FromDigest(hash);
    }

    // ---------------------------------------------------------------- the trie

    private abstract class Kid
    {
        public readonly byte[] Hash = new byte[HashLength];
    }

    private sealed class Leaf : Kid
    {
        public readonly ElementId Id;

        internal Leaf(ElementId id, ReadOnlySpan<byte> hash)
        {
            Id = id;
            hash.CopyTo(Hash);
        }
    }

    private sealed class Node : Kid
    {
        public ushort Bitmap;

        public Kid?[] Kids = [];
    }

    private static int Nibble(ReadOnlySpan<byte> key, int level) => (key[level >> 1] >> (4 * (1 - (level & 1)))) & 0x0F;

    private static int Slot(ushort bitmap, int nibble) => BitOperations.PopCount((uint)(bitmap & ((1 << nibble) - 1)));

    /// <summary>
    /// The nibbles a leaf is found by: the first half of the id's SHA-256, then the id itself. Ids made close
    /// together share their leading bits, which would make every path a chain; the hash spreads them. Two ids never
    /// meet twice, so two leaves always part before the key runs out.
    /// </summary>
    private static void Key(ElementId id, Span<byte> key)
    {
        Span<byte> bytes = stackalloc byte[16];
        Span<byte> digest = stackalloc byte[HashLength];
        id.WriteBytes(bytes);
        SHA256.HashData(bytes, digest);
        digest[..16].CopyTo(key[..16]);
        bytes.CopyTo(key[16..]);
    }

    private void Put(Node root, ElementId id, ReadOnlySpan<byte> hash)
    {
        Span<byte> key = stackalloc byte[32];
        Key(id, key);
        Set(root, key, 0, id, hash);
    }

    private bool Take(Node root, ElementId id)
    {
        Span<byte> key = stackalloc byte[32];
        Key(id, key);
        return Remove(root, key, 0, id);
    }

    /// <summary>Puts a leaf under the node, or rewrites the one already there. True when the node's own hash changed.</summary>
    private bool Set(Node node, ReadOnlySpan<byte> key, int level, ElementId id, ReadOnlySpan<byte> hash)
    {
        var nibble = Nibble(key, level);
        var bit = 1 << nibble;
        var index = Slot(node.Bitmap, nibble);
        if ((node.Bitmap & bit) == 0)
        {
            Insert(node, index, bit, new Leaf(id, hash));
            return Hash(node);
        }

        if (node.Kids[index] is Leaf leaf)
        {
            if (leaf.Id == id)
            {
                hash.CopyTo(leaf.Hash);
                return Hash(node);
            }

            // A second key under a slot that held one: the leaf gives way to a chain of nodes down to where the two part.
            node.Kids[index] = Branch(leaf, level + 1, id, key, hash);
            return Hash(node);
        }

        if (node.Kids[index] is not Node sub || !Set(sub, key, level + 1, id, hash))
        {
            return false;
        }

        // A node left holding one leaf hands it back.
        if (sub.Kids.Length == 1 && sub.Kids[0] is Leaf lone)
        {
            node.Kids[index] = lone;
        }

        return Hash(node);
    }

    private bool Remove(Node node, ReadOnlySpan<byte> key, int level, ElementId id)
    {
        var nibble = Nibble(key, level);
        var bit = 1 << nibble;
        if ((node.Bitmap & bit) == 0)
        {
            return false;
        }

        var index = Slot(node.Bitmap, nibble);
        if (node.Kids[index] is Leaf leaf)
        {
            if (leaf.Id != id)
            {
                return false;
            }

            Delete(node, index, bit);
            Hash(node);
            return true;
        }

        if (node.Kids[index] is not Node sub || !Remove(sub, key, level + 1, id))
        {
            return false;
        }

        if (sub.Kids.Length == 1 && sub.Kids[0] is Leaf lone)
        {
            node.Kids[index] = lone;
        }

        Hash(node);
        return true;
    }

    /// <summary>Two keys under one slot: a chain of nodes down to the nibble where they part, each holding the one below.</summary>
    private Node Branch(Leaf first, int level, ElementId id, ReadOnlySpan<byte> secondKey, ReadOnlySpan<byte> secondHash)
    {
        Span<byte> firstKey = stackalloc byte[32];
        Key(first.Id, firstKey);
        var node = new Node();
        var a = Nibble(firstKey, level);
        var b = Nibble(secondKey, level);
        if (a == b)
        {
            Insert(node, 0, 1 << a, Branch(first, level + 1, id, secondKey, secondHash));
        }
        else
        {
            var second = new Leaf(id, secondHash);
            if (a < b)
            {
                Insert(node, 0, 1 << a, first);
                Insert(node, 1, 1 << b, second);
            }
            else
            {
                Insert(node, 0, 1 << b, second);
                Insert(node, 1, 1 << a, first);
            }
        }

        Hash(node);
        return node;
    }

    private static void Insert(Node node, int index, int bit, Kid kid)
    {
        var kids = new Kid?[node.Kids.Length + 1];
        Array.Copy(node.Kids, kids, index);
        kids[index] = kid;
        Array.Copy(node.Kids, index, kids, index + 1, node.Kids.Length - index);
        node.Kids = kids;
        node.Bitmap |= (ushort)bit;
    }

    private static void Delete(Node node, int index, int bit)
    {
        var kids = new Kid?[node.Kids.Length - 1];
        Array.Copy(node.Kids, kids, index);
        Array.Copy(node.Kids, index + 1, kids, index, node.Kids.Length - index - 1);
        node.Kids = kids;
        node.Bitmap &= (ushort)~bit;
    }

    /// <summary>Recomputes a node's hash from its children's: <c>1</c>, the bitmap, then each child's hash in nibble order.</summary>
    private bool Hash(Node node)
    {
        _nodes++;
        var input = Scratch(3 + node.Kids.Length * HashLength);
        input[0] = 1;
        BinaryPrimitives.WriteUInt16LittleEndian(input[1..], node.Bitmap);
        var at = 3;
        foreach (var kid in node.Kids)
        {
            kid!.Hash.CopyTo(input[at..]);
            at += HashLength;
        }

        Span<byte> hash = stackalloc byte[HashLength];
        SHA256.HashData(input, hash);
        if (hash.SequenceEqual(node.Hash))
        {
            return false;
        }

        hash.CopyTo(node.Hash);
        return true;
    }
}
