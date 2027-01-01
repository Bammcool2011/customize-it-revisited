using ICities;

namespace CustomizeItRevisited
{
    public class LoadingExtension : LoadingExtensionBase
    {
        public override void OnCreated(ILoading loading)
        {
            base.OnCreated(loading);
            ModHost.AttachLoading(loading);
        }

        public override void OnReleased()
        {
            ModHost.ReleaseOriginals("LoadingExtension.OnReleased");
            base.OnReleased();
        }

        public override void OnLevelLoaded(LoadMode mode)
        {
            base.OnLevelLoaded(mode);
            if (loadingManager != null)
                ModHost.AttachLoading(loadingManager);
            if (ModHost.IsGameMode(mode))
                ModHost.BeginGameLevel();
            else
                ModHost.SetEditor();
        }

        public override void OnLevelUnloading()
        {
            base.OnLevelUnloading();
            ModHost.UnloadCity();
        }
    }
}
