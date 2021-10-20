namespace MatchRunEngine
{
    /// <summary>
    /// Defines the source of the input field
    /// </summary>
    public enum InputSource { candidate, donor };
    /// <summary>
    /// Defines the type of the input field
    /// </summary>
    public enum DataType { categorical, numeric, boolean, datetime, collection };

    /// <summary>
    /// The InputField comes from the input data of the candidate or donor
    /// </summary>
    public class InputField : IField
    {
        /// <summary>
        /// The name of the input as defined by the header in the data
        /// </summary>
        public string Name { get; set; }
        /// <summary>
        /// The source of the input
        /// </summary>
        public InputSource Source { get; set; }
        /// <summary>
        /// The type of the input
        /// </summary>
        public DataType Type { get; set; }
        /// <summary>
        /// The constructor for the input field
        /// </summary>
        /// <param name="name">The name of the field</param>
        /// <param name="source">The source of the field</param>
        /// <param name="type">The type of the field</param>
        public InputField(string name, InputSource source, DataType type)
        {
            Name = name;
            Source = source;
            Type = type;
        }
    }
}
