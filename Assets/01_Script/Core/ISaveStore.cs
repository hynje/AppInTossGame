public interface ISaveStore
{
    int  GetInt(string key, int defaultValue);
    void SetInt(string key, int value);
    void DeleteKey(string key);
    void Save();
}
