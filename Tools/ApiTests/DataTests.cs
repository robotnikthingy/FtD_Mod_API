using System;
using System.Linq;
using FtdModApi;
using UnityEngine;

namespace FtdModApiTests
{
    /// <summary>ModNet's message format (every machine in a multiplayer game must read the others') and key combos.</summary>
    [TestGroup(4, "ModNet data and keybinds")]
    internal static class DataTests
    {
        [Test("ModNet messages round-trip every value type")]
        private static string RoundTrip()
        {
            var guid = Guid.NewGuid();
            const string text = "Grüße, ✓ 漢字";
            var bytes = new byte[] { 0, 1, 2, 250, 255 };
            var w = new ModNetWriter()
                .Write(true).Write((byte)200).Write(-123456).Write(4000000000u).Write(-9876543210L).Write(ulong.MaxValue)
                .Write(3.25f).Write(Math.PI).Write(text).Write(string.Empty).Write(bytes).Write(guid)
                .Write(new Vector3(1, -2, 3.5f)).Write(new Quaternion(0.1f, 0.2f, 0.3f, 0.9f)).Write(new Color(0.1f, 0.5f, 1f, 0.25f));
            var r = new ModNetReader(w.ToArray());
            Check.Equal(true, r.ReadBool(), "bool");
            Check.Equal((byte)200, r.ReadByte(), "byte");
            Check.Equal(-123456, r.ReadInt(), "int");
            Check.Equal(4000000000u, r.ReadUInt(), "uint");
            Check.Equal(-9876543210L, r.ReadLong(), "long");
            Check.Equal(ulong.MaxValue, r.ReadULong(), "ulong");
            Check.Equal(3.25f, r.ReadFloat(), "float");
            Check.Equal(Math.PI, r.ReadDouble(), "double");
            Check.Equal(text, r.ReadString(), "string (unicode)");
            Check.Equal(string.Empty, r.ReadString(), "empty string");
            Check.That(r.ReadBytes().SequenceEqual(bytes), "bytes");
            Check.Equal(guid, r.ReadGuid(), "guid");
            var v = r.ReadVector3();
            Check.That(v.x == 1 && v.y == -2 && v.z == 3.5f, "Vector3");
            var q = r.ReadQuaternion();
            Check.That(q.x == 0.1f && q.y == 0.2f && q.z == 0.3f && q.w == 0.9f, "Quaternion");
            var c = r.ReadColor();
            Check.That(c.r == 0.1f && c.g == 0.5f && c.b == 1f && c.a == 0.25f, "Color");
            Check.Equal(0, r.Remaining, "bytes left over");
            return $"15 values, {w.Length} bytes";
        }

        [Test("ModNet's bytes on the wire stay the same (older and newer API versions talk to each other)")]
        private static string WireFormat()
        {
            var values = new ModNetWriter().Write(-1).Write(1.5f).Write("Ab/✓").Write(new byte[] { 7 }).Write(true).ToArray();
            Check.Equal("FFFFFFFF 0000C03F 06000000 41622FE29C93 01000000 07 01", Hex(values, 4, 4, 4, 6, 4, 1, 1), "values");
            var wrapped = ModNet.Wrap("Ab/✓", new byte[] { 1, 2, 3 });
            Check.Equal("01 06000000 41622FE29C93 03000000 010203", Hex(wrapped, 1, 4, 6, 4, 3), "a wrapped message (format 1, channel, contents)");
            Check.Throws<ArgumentException>(() => ModNet.Wrap("x", new byte[ModNet.MaxMessageBytes + 1]), "a message over the size limit");
            Check.Equal(873u, ModNet.NetworkIdentityId, "the network identity id");
            Check.Equal("FtdModApi_ModNetToHost", ModNet.ToHostMethod, "the host method name");
            Check.Equal("FtdModApi_ModNetToClient", ModNet.ToClientMethod, "the client method name");
            return "little-endian numbers, length-prefixed UTF-8, format byte 1";
        }

        private static string Hex(byte[] data, params int[] groups)
        {
            int at = 0;
            var parts = groups.Select(n =>
            {
                var s = at + n <= data.Length ? BitConverter.ToString(data, at, n).Replace("-", "") : "(short)";
                at += n;
                return s;
            }).ToList();
            if (at != data.Length) parts.Add($"(+{data.Length - at} bytes)");
            return string.Join(" ", parts);
        }

        [Test("ModNet rejects short or damaged messages safely")]
        private static string Damaged()
        {
            var full = new ModNetWriter().Write("hello").Write(42).ToArray();
            Check.Throws<ModNetFormatException>(() => new ModNetReader(full.Take(3).ToArray()).ReadString(), "a cut-off string");
            Check.Throws<ModNetFormatException>(() => { var r = new ModNetReader(full); r.ReadString(); r.ReadInt(); r.ReadInt(); }, "reading past the end");
            var lying = new ModNetWriter().Write(int.MaxValue).ToArray();
            Check.Throws<ModNetFormatException>(() => new ModNetReader(lying).ReadString(), "a string claiming 2 GB");
            Check.Throws<ModNetFormatException>(() => new ModNetReader(lying).ReadBytes(), "bytes claiming 2 GB");
            var negative = new ModNetWriter().Write(-5).ToArray();
            Check.Throws<ModNetFormatException>(() => new ModNetReader(negative).ReadString(), "a negative length");
            Check.Throws<ModNetFormatException>(() => new ModNetReader(Array.Empty<byte>()).ReadByte(), "an empty message");
            return "every damaged message gives ModNetFormatException";
        }

        [Test("Key combos parse and print")]
        private static string KeyCombos()
        {
            var combo = new KeyCombo(KeyCode.T, KeyModifiers.Ctrl | KeyModifiers.Shift);
            Check.That(KeyCombo.TryParse(combo.ToString(), out var back) && back == combo, $"'{combo}' did not parse back to itself");
            Check.That(KeyCombo.TryParse("ctrl+shift+t", out var lower) && lower == combo, "lower-case 'ctrl+shift+t' did not parse");
            Check.That(KeyCombo.TryParse("Alt+F5", out var alt) && alt.Key == KeyCode.F5 && alt.Modifiers == KeyModifiers.Alt, "'Alt+F5' did not parse");
            Check.That(KeyCombo.TryParse("Shift + Ctrl + T", out var spaced) && spaced == combo, "'Shift + Ctrl + T' (other order, spaces) did not parse");
            Check.That(!KeyCombo.TryParse("Ctrl+NotAKey", out _), "'Ctrl+NotAKey' parsed");
            Check.That(!KeyCombo.TryParse("", out _), "an empty text parsed");
            return combo + " round-trips";
        }
    }
}
