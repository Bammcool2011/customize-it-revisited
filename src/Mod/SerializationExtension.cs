using System;
using CustomizeItRevisited.Core;
using ICities;

namespace CustomizeItRevisited
{
    public class SerializationExtension : SerializableDataExtensionBase
    {
        internal const string DataId = "CustomizeItRevisited";

        public override void OnLoadData()
        {
            if (serializableDataManager == null)
                return;
            byte[] raw;
            try
            {
                raw = serializableDataManager.LoadData(DataId);
            }
            catch (Exception ex)
            {
                ModHost.Log("Could not load saved data: " + ex.Message);
                return;
            }
            ModHost.LoadData(raw);
        }

        public override void OnSaveData()
        {
            ModHost.SaveCity(serializableDataManager, DataId);
        }
    }
}
