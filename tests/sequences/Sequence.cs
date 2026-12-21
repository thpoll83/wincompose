using System;
using System.IO;
using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace WinCompose
{
    [TestClass]
    public class SequenceTreeTest
    {
        // Unicode entry (Compose u 0 0 5 7 space -> W) is in Settings. A
        // codepoint is completed by a space or Enter.

        [TestMethod]
        public void TestUnicodeInputPrefixes()
        {
            // Every leading fragment of a codepoint keeps the sequence alive.
            Assert.IsTrue(Settings.IsValidGenericPrefix(Chars("u")));
            Assert.IsTrue(Settings.IsValidGenericPrefix(Chars("u0")));
            Assert.IsTrue(Settings.IsValidGenericPrefix(Chars("u0057")));
            Assert.IsTrue(Settings.IsValidGenericPrefix(Chars("u10FFFF")));

            // Nothing else does.
            Assert.IsFalse(Settings.IsValidGenericPrefix(Chars("x")));
            Assert.IsFalse(Settings.IsValidGenericPrefix(Chars("ug")));
            Assert.IsFalse(Settings.IsValidGenericPrefix(Chars("u1234567")));
        }

        [TestMethod]
        public void TestUnicodeInputProducesTheCharacter()
        {
            AssertUnicode("u0020 ", " ");
            AssertUnicode("u0057 ", "W");
            AssertUnicode("u00FC ", "ü");
            AssertUnicode("u00fc ", "ü");   // hex digits are case-insensitive
            AssertUnicode("u03c0 ", "π");   // Greek small letter pi
            AssertUnicode("u0430 ", "а");   // Cyrillic small letter a
            AssertUnicode("u2013 ", "–");   // en dash

            // Above the basic plane, so the result is a surrogate pair.
            AssertUnicode("u1F600 ", char.ConvertFromUtf32(0x1F600));
        }

        [TestMethod]
        public void TestUnicodeInputAcceptsEnterAsTheTerminator()
        {
            var seq = Chars("u0057");
            seq.Add(new Key(VK.RETURN));

            Assert.IsTrue(Settings.GetGenericSequenceResult(seq, out var result));
            Assert.AreEqual("W", result);
        }

        [TestMethod]
        public void TestUnicodeInputRejectsUnusableCodepoints()
        {
            // Half of a surrogate pair is not a character on its own.
            AssertNoUnicode("ud800 ");
            AssertNoUnicode("udfff ");

            // Past the last plane.
            AssertNoUnicode("u110000 ");

            // Not terminated, so not a result yet.
            AssertNoUnicode("u0057");
        }

        static void AssertUnicode(string keys, string expected)
        {
            Assert.IsTrue(Settings.GetGenericSequenceResult(Chars(keys), out var result),
                          "\"" + keys + "\" should produce a character");
            Assert.AreEqual(expected, result);
        }

        static void AssertNoUnicode(string keys)
        {
            Assert.IsFalse(Settings.GetGenericSequenceResult(Chars(keys), out _),
                           "\"" + keys + "\" should not produce a character");
        }

        static KeySequence Chars(string keys)
        {
            var ret = new KeySequence();
            foreach (var ch in keys)
                ret.Add(Key.FromKeySymOrChar(ch.ToString()));
            return ret;
        }

        // A sequence may contain the colon key, and keys may follow it.
        // See the note on m_r1 in SequenceTree.
        [TestMethod]
        public void TestColonKeyInSequence()
        {
            var path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                File.WriteAllText(path,
                    "<Multi_key> <a> <:> <b> : \"X\" # colon between two keys\n" +
                    "<Multi_key> <c> <:> : \"Y\" # colon as the last key\n",
                    Encoding.UTF8);

                var loaded = new SequenceTree();
                loaded.LoadFile(path);

                Assert.AreEqual("X", loaded.GetSequenceResult(Seq("a", ":", "b"), false));
                Assert.AreEqual("Y", loaded.GetSequenceResult(Seq("c", ":"), false));

                // The part before the colon must not be a sequence of its own
                // (fails if the rule is truncated at the colon).
                Assert.AreEqual("", loaded.GetSequenceResult(Seq("a"), false));
                Assert.AreEqual("", loaded.GetSequenceResult(Seq("c"), false));
            }
            finally
            {
                File.Delete(path);
            }
        }

        static KeySequence Seq(params string[] keys)
        {
            var ret = new KeySequence();
            foreach (var k in keys)
                ret.Add(Key.FromKeySymOrChar(k));
            return ret;
        }
    }
}
