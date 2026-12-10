using System;
using NUnit.Framework;
using UnityEngine;

namespace RD.Corporation.Tests
{
	public sealed class PlayerPrefsKeyValueStoreTests
	{
		private const string Key = "language";
		private string _prefix;
		private PlayerPrefsKeyValueStore _store;
		private PlayerPrefsKeyValueStore _otherStore;

		[SetUp]
		public void CreateStores()
		{
			_prefix = "RD.Corporation.Tests." + Guid.NewGuid().ToString("N") + ".";
			_store = new PlayerPrefsKeyValueStore(_prefix);
			_otherStore = new PlayerPrefsKeyValueStore(_prefix + "other.");
		}

		[TearDown]
		public void DeleteTestKeys()
		{
			_store.Delete(Key);
			_otherStore.Delete(Key);
			PlayerPrefs.Save();
		}

		[Test]
		public void ReadAndDeleteUseTheProfileNamespace()
		{
			_store.Write(Key, "ru");

			Assert.That(_store.TryRead(Key, out string value), Is.True);
			Assert.That(value, Is.EqualTo("ru"));
			Assert.That(_otherStore.TryRead(Key, out _), Is.False);

			_store.Delete(Key);

			Assert.That(_store.TryRead(Key, out _), Is.False);
		}

		[Test]
		public void InvalidPrefixesAndKeysAreRejected()
		{
			Assert.Throws<ArgumentException>(() => new PlayerPrefsKeyValueStore(" "));
			Assert.Throws<ArgumentException>(() => _store.TryRead(string.Empty, out _));
		}
	}
}