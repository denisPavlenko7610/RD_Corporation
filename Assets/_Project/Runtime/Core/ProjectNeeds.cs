using System;

namespace RD.Corporation
{
	[Flags]
	public enum ProjectNeeds
	{
		None = 0,
		Designer = 1,
		Programmer = 2,
		Artist = 4,
		Tester = 8,
		QaStand = 16,
		Cash = 32
	}
}
