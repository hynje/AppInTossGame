using System.Collections.Generic;

public sealed class FakeSaveStore : ISaveStore
{
    public readonly Dictionary<string, int> Data = new();
    public int SaveCount { get; private set; }

    public int GetInt(string key, int defaultValue) => Data.TryGetValue(key, out var v) ? v : defaultValue;
    public void SetInt(string key, int value) => Data[key] = value;
    public void DeleteKey(string key) => Data.Remove(key);
    public void Save() => SaveCount++;
}