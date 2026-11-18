using System;

using System.Collections.Generic;


public static class NatureRecordPolicy
{
    public static ObservationSaveState BeforeWrite(bool available, bool exists, int filled) => !available ? ObservationSaveState.Failed :
        exists ? ObservationSaveState.AlreadySaved : filled >= PlantDictionaryConfig.MaxCardSlots ? ObservationSaveState.Full : ObservationSaveState.None;
}
