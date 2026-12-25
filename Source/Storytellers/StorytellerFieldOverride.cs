using Verse;

namespace Lilly.Framework.Storytellers
{
    /// <summary>
    /// Persisted scalar field override. Supported paths are def:FieldName and
    /// comp:ComponentIndex:FieldName.
    /// </summary>
    public sealed class StorytellerFieldOverride : IExposable
    {
        public string path;
        public string value;

        public StorytellerFieldOverride()
        {
        }

        public StorytellerFieldOverride(string path, string value)
        {
            this.path = path;
            this.value = value;
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref path, "path");
            Scribe_Values.Look(ref value, "value");
        }
    }
}
