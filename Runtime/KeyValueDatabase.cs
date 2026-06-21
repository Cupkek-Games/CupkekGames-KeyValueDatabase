using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CupkekGames.KeyValueDatabases
{
  /// <summary>
  /// Serializer-agnostic key/value database.
  /// <para>
  /// The serialized source of truth is <c>_list</c> (a Unity-serializable list of pairs). The runtime
  /// <see cref="Dictionary{TKey,TValue}"/> is a derived cache rebuilt lazily on first access, so
  /// correctness does NOT depend on Unity's <see cref="ISerializationCallbackReceiver"/> hook.
  /// </para>
  /// <para>Round-trips on both serialization paths used in the ecosystem:</para>
  /// <list type="bullet">
  ///   <item>Unity (inspector / JsonUtility) — binds the <c>[SerializeField]</c> field by name.</item>
  ///   <item>Reflection serializers (Newtonsoft, …) — bind the public <see cref="Pairs"/> property.</item>
  /// </list>
  /// <para>
  /// The core type carries NO third-party serializer awareness. Reflection serializers (Newtonsoft, …)
  /// are supported by an optional bridge that ships a converter for this type — e.g. the
  /// com.cupkekgames.keyvaluedatabases.newtonsoft package's <c>KeyValueDatabaseConverter</c>, which
  /// (de)serializes via <see cref="Pairs"/>. Without such a converter a reflection serializer would also
  /// emit the computed Count/Keys/Values/EditorList members, so register the bridge's type provider (as
  /// you would any custom converter). <typeparamref name="TKey"/>/<typeparamref name="TValue"/> must be
  /// serializable by the target serializer.
  /// </para>
  /// </summary>
  [Serializable]
  public class KeyValueDatabase<TKey, TValue> : IKeyValueDatabase<TKey, TValue>, ISerializationCallbackReceiver
  {
    // Serialized source of truth. Unity binds this by name ("_list") — the editor drawer and existing
    // authored assets depend on that name, so do not rename it.
    [SerializeField] private List<KeyValuePair<TKey, TValue>> _list = new();

    // Derived runtime cache. Never serialized; rebuilt lazily from _list (see Dict).
    [NonSerialized] private Dictionary<TKey, TValue> _dictionary;

    /// <summary>
    /// Public accessor exposing the serialized pairs to reflection-based serializers
    /// (Newtonsoft, System.Text.Json, …). Unity ignores properties and binds <c>_list</c> directly.
    /// </summary>
    public List<KeyValuePair<TKey, TValue>> Pairs
    {
      get => _list;
      set
      {
        _list = value ?? new List<KeyValuePair<TKey, TValue>>();
        _dictionary = null; // invalidate cache; rebuilt on next access
      }
    }

    /// <summary>Live runtime cache, rebuilt from <c>_list</c> on first access after any load path.</summary>
    private Dictionary<TKey, TValue> Dict
    {
      get
      {
        if (_dictionary == null)
          RebuildDictionary();
        return _dictionary;
      }
    }

    private void RebuildDictionary()
    {
      _dictionary = new Dictionary<TKey, TValue>(_list.Count);
      foreach (var pair in _list)
        _dictionary.TryAdd(pair.Key, pair.Value);
    }

    // No eager dictionary build in the ctor: a reflection serializer populates _list/Pairs AFTER
    // construction, which would leave an eagerly-built cache stale. The lazy Dict getter (and the
    // Unity OnAfterDeserialize hook) cover every load path instead.
    public KeyValueDatabase()
    {
    }

    public void OnBeforeSerialize()
    {
    }

    // Unity-only hook. Kept as an eager rebuild for the Unity path; non-Unity serializers are covered
    // by the lazy Dict getter, so correctness no longer depends on this being called.
    public void OnAfterDeserialize()
    {
      RebuildDictionary();
    }

    /// <summary>Forces the runtime cache to be rebuilt from the serialized list.</summary>
    public void InitializeDictionary()
    {
      RebuildDictionary();
    }

    // Editor
    public List<KeyValuePair<TKey, TValue>> EditorList => _list;

    public bool EditorHasKey(TKey key)
    {
      foreach (var pair in _list)
      {
        if (pair.Key.Equals(key))
        {
          return true;
        }
      }

      return false;
    }

    public bool EditorAdd(TKey key, TValue value)
    {
      if (EditorHasKey(key))
      {
        return false;
      }

      _list.Add(new KeyValuePair<TKey, TValue>
      {
        Key = key,
        Value = value
      });
      _dictionary = null;

      return true;
    }

    public bool EditorHasDuplicateKeys()
    {
      HashSet<TKey> keys = new HashSet<TKey>();

      foreach (var pair in _list)
      {
        // If the key is already in the set, it's a duplicate
        if (!keys.Add(pair.Key))
        {
          return true; // Duplicate found
        }
      }

      return false; // No duplicates
    }

    public void EditorClear()
    {
      _list.Clear();
      _dictionary = null;
    }

    public void EditorCopy(List<KeyValuePair<TKey, TValue>> list)
    {
      _list = new List<KeyValuePair<TKey, TValue>>(list);
      _dictionary = null;
    }

    // Runtime
    public int Count => Dict.Count;
    public Dictionary<TKey, TValue>.KeyCollection Keys => Dict.Keys;
    public Dictionary<TKey, TValue>.ValueCollection Values => Dict.Values;
    public System.Collections.Generic.KeyValuePair<TKey, TValue> GetRandomPair()
    {
      // Was an opaque ArgumentOutOfRange from ElementAt — fail with intent.
      if (Dict.Count == 0)
      {
        throw new InvalidOperationException("GetRandomPair called on an empty KeyValueDatabase.");
      }

      return Dict.ElementAt(UnityEngine.Random.Range(0, Dict.Count));
    }
    public void SetValue(TKey key, TValue value)
    {
      if (!TryUpdate(key, value))
      {
        TryAdd(key, value);
      }
    }
    public bool TryAdd(TKey key, TValue value)
    {
      if (Dict.ContainsKey(key))
      {
        return false;
      }

      Dict.Add(key, value);
      _list.Add(new KeyValuePair<TKey, TValue> { Key = key, Value = value });
      return true;
    }
    public bool TryRemove(TKey key)
    {
      if (!Dict.Remove(key))
      {
        return false;
      }

      _list.RemoveAll(pair => pair.Key.Equals(key));
      return true;
    }
    public bool TryUpdate(TKey key, TValue value)
    {
      if (!Dict.ContainsKey(key))
      {
        return false;
      }

      Dict[key] = value;
      int index = _list.FindIndex(pair => pair.Key.Equals(key));
      if (index >= 0)
      {
        _list[index] = new KeyValuePair<TKey, TValue> { Key = key, Value = value };
      }
      return true;
    }
    public bool ContainsKey(TKey key)
    {
      return Dict.ContainsKey(key);
    }
    public TValue GetValue(TKey key)
    {
      return Dict.TryGetValue(key, out var value) ? value : default;
    }
    public bool TryGetValue(TKey key, out TValue value)
    {
      return Dict.TryGetValue(key, out value);
    }
    public List<TKey> GetKeys()
    {
      return Dict.Keys.ToList();
    }
    public List<TValue> GetValues()
    {
      return Dict.Values.ToList();
    }
  }
}
