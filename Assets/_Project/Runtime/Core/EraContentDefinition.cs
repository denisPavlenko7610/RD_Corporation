namespace RD.Corporation
{
	public sealed class EraContentDefinition
	{
		public string Id { get; }
		public string NameKey { get; }
		public int StartWeek { get; }

		public EraContentDefinition(string id, string nameKey, int startWeek)
		{
			Id = id;
			NameKey = nameKey;
			StartWeek = startWeek;
		}
	}
}
