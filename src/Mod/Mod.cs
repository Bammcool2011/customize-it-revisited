using ICities;

namespace CustomizeItRevisited
{
    public class Mod : IUserMod
    {
        public string Name
        {
            get { return "Customize It Revisited"; }
        }

        public string Description
        {
            get { return "Edit the values of placed buildings while you play."; }
        }

        public void OnDisabled()
        {
            ModHost.ReleaseOriginals("Mod.OnDisabled");
            CityUi.DestroyAll();
        }
    }
}
