using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using RD.Localization;
using UnityEngine;

namespace RD.Corporation
{
	internal sealed class PreviewLocalization : ILocalizationProvider
	{
		private readonly Dictionary<string, string> _english;
		private readonly Dictionary<string, string> _russian;

		public PreviewLocalization(string english, string russian, string locale)
		{
			_english = ReadTable(english);
			_russian = ReadTable(russian);
			CurrentLocale = locale == "ru" && _russian.Count > 0 ? "ru" : "en";
			AvailableLocales = _russian.Count > 0 ? new[] { "en", "ru" } : new[] { "en" };
		}

		public string CurrentLocale { get; private set; }
		public IReadOnlyCollection<string> AvailableLocales { get; }
		public event Action<LocaleChanged> LocaleChanged;

		public bool TryGet(string key, object[] arguments, out string text)
		{
			if (!(CurrentLocale == "ru" && _russian.TryGetValue(key, out text)) && !_english.TryGetValue(key, out text))
			{
				return false;
			}

			if (arguments.Length > 0)
			{
				text = string.Format(CurrentLocale == "ru" ? CultureInfo.GetCultureInfo("ru-RU") : CultureInfo.InvariantCulture,
					text, arguments);
			}

			return true;
		}

		public async Awaitable SetLocaleAsync(string locale, CancellationToken cancellationToken = default)
		{
			await Awaitable.MainThreadAsync();
			cancellationToken.ThrowIfCancellationRequested();
			if (CurrentLocale == locale)
			{
				return;
			}

			string previous = CurrentLocale;
			CurrentLocale = locale;
			LocaleChanged?.Invoke(new LocaleChanged(previous, locale));
		}

		private static Dictionary<string, string> ReadTable(string source)
		{
			Dictionary<string, string> entries = new(StringComparer.Ordinal);
			foreach (string entry in (source ?? string.Empty).Split('\n'))
			{
				int delimiter = entry.IndexOf('=');
				if (delimiter > 0)
				{
					entries.Add(entry.Substring(0, delimiter).Trim(), entry.Substring(delimiter + 1).Trim());
				}
			}

			return entries;
		}
	}
}
