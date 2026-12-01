/// <summary>Договор хранения сохранений. Игра использует его, не зная деталей файлового формата.</summary>
public interface ICheckpointStorage
{
    bool Load(out EpisodeCheckpoint checkpoint);
    bool Write(EpisodeCheckpoint checkpoint);
    void Delete();
}
