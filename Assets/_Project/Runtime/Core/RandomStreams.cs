using System;

namespace RD.Corporation
{
	public enum RandomStream
	{
		Market,
		People,
		Events
	}

	[Serializable]
	public sealed class RandomStreamCursor
	{
		public RandomStream Stream;
		public long Cursor;
	}

	public static class SeededRandom
	{
		private const ulong StreamSalt = 0xD6E8FEB86659FD93UL;
		private const ulong CursorSalt = 0x9E3779B97F4A7C15UL;

		public static int NextInt(CompanyState state, RandomStream stream, int exclusiveMax)
		{
			if (state == null)
			{
				throw new ArgumentNullException(nameof(state));
			}
			if (!Enum.IsDefined(typeof(RandomStream), stream))
			{
				throw new ArgumentOutOfRangeException(nameof(stream));
			}
			if (exclusiveMax <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(exclusiveMax));
			}
			if (state.RandomCursors == null)
			{
				throw new InvalidOperationException("The company has no random stream cursor collection.");
			}

			RandomStreamCursor cursor = state.RandomCursors.Find(item => item.Stream == stream);
			if (cursor == null)
			{
				cursor = new RandomStreamCursor { Stream = stream };
				state.RandomCursors.Add(cursor);
			}

			if (cursor.Cursor < 0)
			{
				throw new InvalidOperationException("A random stream cursor cannot be negative.");
			}

			long nextCursor = checked(cursor.Cursor + 1);
			ulong value = unchecked((ulong)(uint)state.Seed)
				^ unchecked(((ulong)stream + 1UL) * StreamSalt)
				^ unchecked(((ulong)cursor.Cursor + 1UL) * CursorSalt);
			value = Mix(value);
			cursor.Cursor = nextCursor;
			return (int)(value % (uint)exclusiveMax);
		}

		private static ulong Mix(ulong value)
		{
			value += CursorSalt;
			value = (value ^ (value >> 30)) * 0xBF58476D1CE4E5B9UL;
			value = (value ^ (value >> 27)) * 0x94D049BB133111EBUL;
			return value ^ (value >> 31);
		}
	}
}