namespace MatchRunEngine
{
    /// <summary>
    /// Interface for the types of table descriptors 
    /// </summary>
    public interface ITableDescriptor
    {
        /// <summary>
        /// The name of the table descriptor
        /// </summary>
        string Name { get; }
    }

    /// <summary>
    /// The descriptor for a table that comes from a file
    /// </summary>
    public class FileTableDescriptor : ITableDescriptor
    {
        /// <summary>
        /// The name of the table
        /// </summary>
        public string Name { get; set; }
        /// <summary>
        /// The path of the table
        /// </summary>
        public string Path { get; set; }
        /// <summary>
        /// The constructor for the file table descriptor
        /// </summary>
        /// <param name="name">The name to use for the descriptor</param>
        /// <param name="path">The file path pointing to the table</param>
        public FileTableDescriptor(string name, string path)
        {
            Name = name;
            Path = path;
        }

        /// <summary>
        /// Empty constuctor for the file table descriptor
        /// </summary>
        public FileTableDescriptor()
        {

        }
    }

    /// <summary>
    /// The descriptor for a table that comes from a database
    /// </summary>
    public class DbTableDescriptor : ITableDescriptor
    {
        /// <summary>
        /// The name of the table
        /// </summary>
        public string Name { get; set; }
        /// <summary>
        /// The path of the DSN file to use for connecting to the database
        /// </summary>
        public string DsnPath { get; set; }
        /// <summary>
        /// The path of the query file to use for running the query
        /// </summary>
        public string QueryPath { get; set; }
        /// <summary>
        /// The constructor for the database table descriptor
        /// </summary>
        /// <param name="name">The name of the table</param>
        /// <param name="dsnpath">The path of the dsn file</param>
        /// <param name="querypath">The path of the query file</param>
        public DbTableDescriptor(string name, string dsnpath, string querypath)
        {
            Name = name;
            DsnPath = dsnpath;
            QueryPath = querypath;
        }

        /// <summary>
        /// Empty constructor for the db table descriptor
        /// </summary>
        public DbTableDescriptor()
        {

        }
    }
}
