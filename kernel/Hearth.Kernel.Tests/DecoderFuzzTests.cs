using System.Text;
using System.Text.Json;
using Hearth.Kernel.Errors;
using Hearth.Kernel.Ids;
using Hearth.Kernel.Model;
using Hearth.Kernel.Persistence;
using Hearth.Kernel.Presentation;
using Hearth.Kernel.Values;
using Hearth.Presentation;
using Record = Hearth.Kernel.Persistence.Record;

namespace Hearth.Kernel.Tests;

/// <summary>
/// Charter commitment 5: there are no silent failures. Every decoder in the kernel is fed deliberately
/// broken input, random input and truncated-good input, and must answer with a typed error or a
/// valid value. An exception that escapes a decoder is the failure this test exists to catch.
/// </summary>
public class DecoderFuzzTests
{
    private static readonly int Seed = Environment.OSVersion.Platform == PlatformID.Win32NT ? 20261229 : 20261229;

    [Fact]
    public void The_record_decoder_never_throws_on_random_bytes_as_text()
    {
        var random = new Random(Seed);
        for (var i = 0; i < 2_000; i++)
        {
            var length = random.Next(0, 400);
            var bytes = new byte[length];
            random.NextBytes(bytes);
            // Random text, including lone surrogates and control characters a hostile file could carry.
            var text = Encoding.UTF8.GetString(bytes);
            Typed(Record.Parse(text), "record", i, text);
        }
    }

    [Fact]
    public void The_world_decoder_never_throws_on_random_json_values()
    {
        var random = new Random(Seed + 1);
        var good = File.ReadAllText(TestRepo.CorpusPath("worlds", "first-light", "world.body.json"));
        for (var i = 0; i < 2_000; i++)
        {
            var bytes = Encoding.UTF8.GetBytes(good);
            // Corrupt between one and eight bytes, or truncate.
            var corruptions = random.Next(1, 9);
            for (var c = 0; c < corruptions; c++)
            {
                bytes[random.Next(bytes.Length)] = (byte)random.Next(256);
            }

            if (i % 3 == 0)
            {
                bytes = bytes[..random.Next(0, bytes.Length)];
            }

            var text = Encoding.UTF8.GetString(bytes);
            Typed(WorldJson.Parse(text), "world", i, text);
        }
    }

    [Fact]
    public void The_render_packet_decoder_never_throws_on_random_and_truncated_input()
    {
        var random = new Random(Seed + 2);
        var good = PacketBuilder.Build(WorldJson.Parse(File.ReadAllText(TestRepo.CorpusPath("worlds", "first-light", "world.body.json"))).Value, 1).ToArray();
        for (var i = 0; i < 5_000; i++)
        {
            byte[] bytes;
            if (i % 2 == 0)
            {
                bytes = new byte[random.Next(0, 200)];
                random.NextBytes(bytes);
            }
            else
            {
                // A valid packet, truncated anywhere or with its counts lied about.
                bytes = (byte[])good.Clone();
                if (i % 4 == 1)
                {
                    bytes = bytes[..random.Next(0, bytes.Length)];
                }
                else
                {
                    bytes[random.Next(33)] ^= 0xff;
                }
            }

            var ok = RenderPacket.TryRead(bytes, out var packet, out var error);
            if (ok)
            {
                Assert.Null(error);
                Assert.Equal(bytes.Length, packet.ByteLength);
                Assert.Equal(bytes, packet.ToArray());
            }
            else
            {
                Assert.NotNull(error);
                Assert.Null(packet);
            }
        }
    }

    [Fact]
    public void The_input_batch_decoder_never_throws_on_random_and_truncated_input()
    {
        var random = new Random(Seed + 3);
        for (var i = 0; i < 5_000; i++)
        {
            var bytes = new byte[random.Next(0, 120)];
            random.NextBytes(bytes);
            var ok = InputBatch.TryRead(bytes, out var batch, out var error);
            if (ok)
            {
                Assert.Null(error);
                Assert.Equal(bytes.Length, batch.ByteLength);
                Assert.Equal(bytes, batch.ToArray());
            }
            else
            {
                Assert.NotNull(error);
                Assert.Null(batch);
            }
        }
    }

    [Fact]
    public void The_id_and_hash_decoders_never_throws_on_random_text()
    {
        var random = new Random(Seed + 4);
        const string alphabet = "0123456789abcdefABCDEFghxyz-_./ '";
        for (var i = 0; i < 20_000; i++)
        {
            var length = random.Next(0, 70);
            var chars = new char[length];
            for (var c = 0; c < length; c++)
            {
                chars[c] = alphabet[random.Next(alphabet.Length)];
            }

            var text = new string(chars);
            if (ElementId.TryParse(text, out var id))
            {
                Assert.Equal(text.ToLowerInvariant(), id.ToString());
            }

            if (ContentHash.TryParse(text, out var hash))
            {
                Assert.Equal(text.ToLowerInvariant(), hash.ToString());
            }

            Assert.Throws<FormatException>(() => ElementId.Parse(text));
        }
    }

    private static void Typed<T>(Result<T> result, string decoder, int iteration, string input)
    {
        // A Result is by construction typed. Reaching this line without an exception is the assertion.
        if (result.IsOk)
        {
            return;
        }

        Assert.NotNull(result.Error);
        Assert.NotEqual(default, result.Error!.Code);
    }
}
