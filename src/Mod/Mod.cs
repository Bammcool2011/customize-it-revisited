using ICities;

namespace CustomizeItOverhaul
{
    public class Mod : IUserMod
    {
        public string Name
        {
            get { return "Customize It Overhaul"; }
        }

        public string Description
        {
            get { return "Edit the values of placed buildings while you play."; }
        }
    }
}
