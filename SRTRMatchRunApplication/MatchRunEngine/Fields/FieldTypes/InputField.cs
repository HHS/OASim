namespace MatchRunEngine
{
    public enum InputSource { candidate, donor };
    public enum DataType { categorical, numeric, boolean, datetime, collection };

    public class InputField : IField
    {
        public InputSource Source { get; set; }
        public DataType Type { get; set; }
        public string Name { get; set; }
        public InputField(string name, InputSource source, DataType type)
        {
            Name = name;
            Source = source;
            Type = type;
        }
    }
}
