using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace RD.Corporation.Tests
{
	public sealed class OfficeSurroundingsTests
	{
		[Test]
		public void EveryOfficeHasItsOwnSurroundingsAndBackdrop()
		{
			OfficeSurroundingsRegistry registry = OfficeSurroundingsRegistry.Load();
			Assert.That(registry, Is.Not.Null, "The office surroundings registry is missing from Resources.");

			ContentRegistry content = SimulationTimeConfig.Load().Balance.Content;
			IReadOnlyList<string> errors = registry.Validate(content);
			Assert.That(errors, Is.Empty, string.Join("\n", errors));

			OfficeSurroundingsEntry[] entries = content.Offices.Select(office => registry.Find(office.Id)).ToArray();
			Assert.That(entries.Select(entry => entry.Prefab).Distinct().Count(), Is.EqualTo(entries.Length), "Offices must not share scenery.");
		}
	}
}
