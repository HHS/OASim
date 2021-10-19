namespace MatchRunEngine
{
    public interface IFieldDescriptor
    {
        string Name { get; }
    }

    public interface IField
    {
        string Name { get; }
    }

    public enum InputSource { candidate, donor };
    public enum DataType { categorical, numeric, boolean, datetime, collection };
    public enum AggrType { sum, max, min, mean, median };
    public enum FromType { transplanted_candidates, match_candidates, tier_candidates }
    public enum HLAType { mismatch, screening };


}
