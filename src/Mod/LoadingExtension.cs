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
            CityUi.DestroyAll();
            base.OnReleased();
        }

        public override void OnLevelLoaded(LoadMode mode)
        {
            base.OnLevelLoaded(mode);
            if (loadingManager != null)
                ModHost.AttachLoading(loadingManager);
            if (ModHost.IsGameMode(mode))
            {
                ModHost.BeginGameLevel();
                CityUi.Create();
            }
            else
            {
                ModHost.SetEditor();
                CityUi.DestroyAll();
            }
        }

        public override void OnLevelUnloading()
        {
            base.OnLevelUnloading();
            ModHost.UnloadCity();
            CityUi.DestroyAll();
        }
    }
}
