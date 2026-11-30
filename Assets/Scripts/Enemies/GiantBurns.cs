using UnityEngine;

namespace LastLamp
{
    /// <summary>
    /// Which of the giant's four limbs are burned, and what that does to it. The feet come first: the lamps that burn the
    /// arms can't reach them until both feet are gone and it crawls. With all four burned it is down for good. It knows
    /// nothing about Unity components, so it can be tested on its own.
    /// </summary>
    internal sealed class GiantBurns
    {
        static readonly HumanBodyBones[] Limbs =
        {
            HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot, HumanBodyBones.LeftHand, HumanBodyBones.RightHand,
        };

        /// <summary>One bit for each burned limb, at the bone's number. This is what a saved game keeps.</summary>
        public int Mask { get; private set; }

        public int Count
        {
            get
            {
                int count = 0;
                foreach (HumanBodyBones limb in Limbs) if (Has(limb)) count++;
                return count;
            }
        }

        public bool Crawls => Has(HumanBodyBones.LeftFoot) && Has(HumanBodyBones.RightFoot);

        public bool Down => Count == Limbs.Length;

        public bool Has(HumanBodyBones limb) => (Mask & Bit(limb)) != 0;

        public static bool IsArm(HumanBodyBones limb) => limb == HumanBodyBones.LeftHand || limb == HumanBodyBones.RightHand;

        public bool CanBurn(HumanBodyBones limb)
        {
            bool isFoot = limb == HumanBodyBones.LeftFoot || limb == HumanBodyBones.RightFoot;
            return !Has(limb) && (isFoot || (IsArm(limb) && Crawls));
        }

        /// <returns>True if the limb burned.</returns>
        public bool Burn(HumanBodyBones limb)
        {
            if (!CanBurn(limb)) return false;

            Mask |= Bit(limb);
            return true;
        }

        public void Clear() => Mask = 0;

        /// <summary>Takes the burns from a saved game. Anything that isn't one of the four limbs is dropped.</summary>
        public void Restore(int mask)
        {
            Mask = 0;
            foreach (HumanBodyBones limb in Limbs) Mask |= mask & Bit(limb);
        }

        static int Bit(HumanBodyBones limb) => 1 << (int)limb;
    }
}
