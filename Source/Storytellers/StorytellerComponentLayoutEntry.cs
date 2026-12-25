using Verse;

namespace Lilly.Framework.Storytellers
{
    /// <summary>
    /// One saved component position. Non-negative sourceIndex refers to the original
    /// StorytellerDef component list; -1 means create a component from typeName.
    /// </summary>
    public sealed class StorytellerComponentLayoutEntry : IExposable
    {
        public int sourceIndex = -1;
        public string typeName;

        public StorytellerComponentLayoutEntry()
        {
        }

        public StorytellerComponentLayoutEntry(int sourceIndex, string typeName = null)
        {
            this.sourceIndex = sourceIndex;
            this.typeName = typeName;
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref sourceIndex, "sourceIndex", -1);
            Scribe_Values.Look(ref typeName, "typeName");
        }
    }
}
