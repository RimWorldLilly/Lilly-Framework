using System.Reflection;
using HarmonyLib;
using Verse;

namespace Lilly.Framework
{
    [StaticConstructorOnStartup]
    internal static class FrameworkBootstrap
    {
        internal const string HarmonyId = "Lilly.Framework";

        static FrameworkBootstrap()
        {
            new Harmony(HarmonyId).PatchAll(Assembly.GetExecutingAssembly());
        }
    }
}