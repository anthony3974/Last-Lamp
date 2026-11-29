using NUnit.Framework;

namespace LastLamp.Tests
{
    public class BellRopeTests
    {
        static float Drop(float elapsed) => BellRope.RopeDrop(elapsed, 0.25f, 1.6f, 6f);

        [Test]
        public void ThePullShowsAtOnce()
        {
            Assert.That(Drop(0f), Is.EqualTo(0f));
            Assert.That(Drop(0.125f), Is.EqualTo(0.5f).Within(0.01f));
            Assert.That(Drop(0.25f), Is.EqualTo(1f).Within(0.01f));
        }

        [Test]
        public void ItComesBackUpHalfASwingLater()
        {
            Assert.That(Drop(0.25f + 0.8f), Is.EqualTo(0f).Within(0.01f));
            Assert.That(Drop(0.25f + 1.6f), Is.EqualTo(1f).Within(0.01f));
        }

        [Test]
        public void ItSettlesByTheEnd()
        {
            Assert.That(Drop(6f), Is.EqualTo(0f).Within(0.01f));
        }
    }
}
