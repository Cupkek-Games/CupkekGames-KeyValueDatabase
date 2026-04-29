# CupkekGames KeyValueDatabase

Serializable Dictionary-like database — Unity Inspector friendly. Extracted from `com.cupkekgames.core`.

## What's inside

**Runtime** (`CupkekGames.KeyValueDatabases.asmdef`)

- `IKeyValueDatabase<TKey, TValue>` — interface
- `KeyValueDatabase<TKey, TValue>` — serializable dictionary
- `KeyValueDatabaseMono<TKey, TValue>` — MonoBehaviour wrapper
- `KeyValueDatabaseSO<TKey, TValue>` — ScriptableObject wrapper
- `KeyValueDatabaseMonoSO<TKey, TValue>` — MonoBehaviour-backed SO
- `KeyValuePair<TKey, TValue>` — entry struct

**Editor** (`CupkekGames.KeyValueDatabases.Editor.asmdef`)

- `KeyValueDatabaseDrawer` — custom inspector (`PropertyDrawer`)

## Dependencies

None.
