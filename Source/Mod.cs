using System.Reflection;
using HarmonyLib;
using Verse;

namespace Lilly.BulkPackHack
{
    public sealed class BulkPackHackMod : Mod
    {
        public BulkPackHackMod(ModContentPack content) : base(content)
        {
            var harmony = new Harmony("lilly.bulkpackhack");
            harmony.PatchAll(Assembly.GetExecutingAssembly());
        }
    }
}
