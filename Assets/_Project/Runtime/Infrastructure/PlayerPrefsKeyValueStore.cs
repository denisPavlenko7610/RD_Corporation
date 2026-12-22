using System;
using RD.Foundation;
using UnityEngine;

namespace RD.Corporation
{
	public sealed class PlayerPrefsKeyValueStore : IKeyValueStore
	{
		private readonly string _prefix;

		public PlayerPrefsKeyValueStore(string prefix)
		{
			if (string.IsNullOrWhiteSpace(prefix))
			{
				throw new ArgumentException("A settings key prefix is required.", nameof(prefix));
			}

			_prefix = prefix;
		}

		public bool TryRead(string key, out string value)
		{
			string namespacedKey = GetNamespacedKey(key);
			if (!PlayerPrefs.HasKey(namespacedKey))
			{
				value = null;
				return false;
			}

			value = PlayerPrefs.GetString(namespacedKey);
			return true;
		}

		public void Write(string key, string value)
		{
			PlayerPrefs.SetString(GetNamespacedKey(key), value ?? throw new ArgumentNullException(nameof(value)));
		}

		public void Delete(string key)
		{
			PlayerPrefs.DeleteKey(GetNamespacedKey(key));
		}

		public void Flush()
		{
			PlayerPrefs.Save();
		}

		private string GetNamespacedKey(string key)
		{
			if (string.IsNullOrWhiteSpace(key))
			{
				throw new ArgumentException("A settings key is required.", nameof(key));
			}

			return _prefix + key;
		}
	}
}