namespace MatchRunEngine
{
    /// <summary>
    /// Interface for field descriptors used to parse the information from the yaml derived file and create fields
    /// </summary>
    public interface IFieldDescriptor
    {
        /// <summary>
        /// The name of the field as defined in the derived file
        /// </summary>
        string Name { get; }
    }

    /// <summary>
    /// Interface used to store information about different types of fields that were found in the yaml derived file or candidate and donor data
    /// </summary>
    public interface IField
    {
        /// <summary>
        /// The name of the field as defined in the derived file or data column 
        /// </summary>
        string Name { get; }
    }
}
