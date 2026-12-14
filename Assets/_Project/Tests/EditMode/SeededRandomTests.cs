using System;
using System.Linq;
using NUnit.Framework;

namespace RD.Corporation.Tests
{
	public sealed class SeededRandomTests
	{
		[Test]
		public void StreamsHaveIndependentCursorsAndStableSequences()
		{
			CompanyState forward = CompanySimulation.Create(1000, 42);
			CompanyState reverse = CompanySimulation.Create(1000, 42);
			long peopleCursorBefore = forward.RandomCursors.Single(item => item.Stream == RandomStream.People).Cursor;

			int forwardMarketFirst = SeededRandom.NextInt(forward, RandomStream.Market, 100000);
			int forwardEventsFirst = SeededRandom.NextInt(forward, RandomStream.Events, 100000);
			int forwardMarketSecond = SeededRandom.NextInt(forward, RandomStream.Market, 100000);
			int forwardPeopleFirst = SeededRandom.NextInt(forward, RandomStream.People, 100000);

			int reversePeopleFirst = SeededRandom.NextInt(reverse, RandomStream.People, 100000);
			int reverseMarketFirst = SeededRandom.NextInt(reverse, RandomStream.Market, 100000);
			int reverseMarketSecond = SeededRandom.NextInt(reverse, RandomStream.Market, 100000);
			int reverseEventsFirst = SeededRandom.NextInt(reverse, RandomStream.Events, 100000);

			Assert.That(reverseMarketFirst, Is.EqualTo(forwardMarketFirst));
			Assert.That(reverseMarketSecond, Is.EqualTo(forwardMarketSecond));
			Assert.That(reverseEventsFirst, Is.EqualTo(forwardEventsFirst));
			Assert.That(reversePeopleFirst, Is.EqualTo(forwardPeopleFirst));
			Assert.That(forward.RandomCursors.Single(item => item.Stream == RandomStream.Market).Cursor, Is.EqualTo(2));
			Assert.That(forward.RandomCursors.Single(item => item.Stream == RandomStream.People).Cursor, Is.EqualTo(peopleCursorBefore + 1));
			Assert.That(forward.RandomCursors.Single(item => item.Stream == RandomStream.Events).Cursor, Is.EqualTo(1));
		}

		[Test]
		public void InvalidDrawDoesNotAdvanceCursor()
		{
			CompanyState state = CompanySimulation.Create(1000, 42);
			(RandomStream Stream, long Cursor)[] cursorsBefore = state.RandomCursors
				.Select(item => (item.Stream, item.Cursor)).ToArray();

			Assert.Throws<ArgumentOutOfRangeException>(() => SeededRandom.NextInt(state, RandomStream.Market, 0));
			Assert.Throws<ArgumentOutOfRangeException>(() => SeededRandom.NextInt(state, (RandomStream)99, 10));
			Assert.That(state.RandomCursors.Select(item => (item.Stream, item.Cursor)), Is.EqualTo(cursorsBefore));
		}
	}
}