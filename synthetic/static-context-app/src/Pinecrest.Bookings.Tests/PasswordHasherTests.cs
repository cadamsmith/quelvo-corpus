using NUnit.Framework;
using Pinecrest.Bookings.Web.Infrastructure;

namespace Pinecrest.Bookings.Tests
{
    [TestFixture]
    public class PasswordHasherTests
    {
        [Test]
        public void Hash_is_lowercase_hex_sha256_of_salt_then_password()
        {
            // The published SHA-256 test vector for "abc".
            Assert.AreEqual("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad", PasswordHasher.Hash("a", "bc"));
        }

        [Test]
        public void Verify_accepts_the_right_password_and_ignores_hex_case()
        {
            var hash = PasswordHasher.Hash("salt", "correct horse");
            Assert.IsTrue(PasswordHasher.Verify("salt", "correct horse", hash.ToUpperInvariant()));
            Assert.IsFalse(PasswordHasher.Verify("salt", "wrong horse", hash));
            Assert.IsFalse(PasswordHasher.Verify("other", "correct horse", hash));
        }

        [Test]
        public void New_salts_are_sixteen_characters_and_differ()
        {
            var first = PasswordHasher.NewSalt();
            Assert.AreEqual(16, first.Length);
            Assert.AreNotEqual(first, PasswordHasher.NewSalt());
        }
    }
}
