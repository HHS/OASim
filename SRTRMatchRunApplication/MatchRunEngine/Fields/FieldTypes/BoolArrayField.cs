using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using static MatchRunEngine.DataHelper;
using static MatchRunEngine.TableHelper;

namespace MatchRunEngine
{
    public class BoolArrayDescriptor : IFieldDescriptor
    {
        public string Name { get; set; }

        public string DonTable { get; set; }

        public string CandTable { get; set; }

        public string MatchTable { get; set; }

        public override string ToString() => $"name={Name}, candtable={CandTable}, dontable={DonTable}, matchtable={MatchTable}";
    }

    public class BoolArrayField : IField
    {
        public string Name { get; set; }

        public Dictionary<string, int> DonIndex { get; set; }

        public Dictionary<string, int> CandIndex { get; set; }

        public bool[,] Match { get; set; }

        public BoolArrayField(string name, Dictionary<string, int> donindex, Dictionary<string, int> candindex, bool[,] match)
        {
            Name = name;

            DonIndex = donindex;
            CandIndex = candindex;
            Match = match;
        }

        public bool Lookup(string donid, string candid)
        {
            return DonIndex.ContainsKey(donid) && CandIndex.ContainsKey(candid) && Match[DonIndex[donid], CandIndex[candid]];
        }

        public static (Dictionary<string, int> donindex, Dictionary<string, int> candindex, bool[,] match) CreateData(FileTableDescriptor donids, FileTableDescriptor candids, FileTableDescriptor matches, CancellationToken token = default)
        {
            var stopwatch = new Stopwatch();
            stopwatch.Start();
            // create dictionary of cand ids and their indices
            var candindex = new Dictionary<string, int>();
            var cindex = 0;
            var candheader = false;
            foreach (var line in File.ReadLines(candids.Path))
            {
                if (string.IsNullOrEmpty(line) || line.StartsWith("#")) continue;

                if (!candheader)
                {
                    if (line.Replace("\"", "").Trim() != candid)
                    {
                        throw new Exception($"Table {candids.Name} must have a single column with the candidate id named {candid}");
                    }
                    candheader = true;
                }
                else
                {
                    candindex[line.Replace("\"", "").Trim()] = cindex;
                    cindex++;
                }
            }
            query_info.Add((Path.GetFileName(candids.Path), stopwatch.Elapsed.TotalSeconds, candindex.Count));
            stopwatch.Restart();
            // create dictionary of don ids and their indices
            var donindex = new Dictionary<string, int>();
            var dindex = 0;
            var donheader = false;
            foreach (var line in File.ReadLines(donids.Path))
            {
                if (string.IsNullOrEmpty(line) || line.StartsWith("#")) continue;

                if (!donheader)
                {
                    if (line.Replace("\"", "").Trim() != donid)
                    {
                        throw new Exception($"Table {donids.Name} must have a single column with the donor id named {donid}");
                    }
                    donheader = true;
                }
                else
                {
                    donindex[line.Replace("\"", "").Trim()] = dindex;
                    dindex++;
                }
            }
            query_info.Add((Path.GetFileName(donids.Path), stopwatch.Elapsed.TotalSeconds, donindex.Count));
            stopwatch.Restart();
            // create Match lookup array
            var match = new bool[donindex.Count, candindex.Count];
            var matchheader = false;
            var candpos = 0;
            var donpos = 0;
            var linecount = 0;
            foreach (var line in File.ReadLines(matches.Path))
            {
                token.ThrowIfCancellationRequested();
                // skip comment and empty lines
                if (string.IsNullOrEmpty(line) || line.StartsWith("#")) continue;
                // split on comma and replace double quotes
                var cells = line.Replace("\"", "").Trim().Split(',');
                // check headers
                if (!matchheader)
                {
                    if (cells.Length != 2 || !cells.Contains(candid) || !cells.Contains(donid))
                    {
                        throw new Exception($"Table {matches.Name} must only contain two columns: {candid} and {donid}");
                    }

                    candpos = Array.IndexOf(cells, candid);
                    donpos = Array.IndexOf(cells, donid);

                    matchheader = true;
                }
                else
                {
                    // set that cell to true
                    match[donindex[cells[donpos]], candindex[cells[candpos]]] = true;
                    linecount++;
                }
            }
            query_info.Add((Path.GetFileName(matches.Path), stopwatch.Elapsed.TotalSeconds, linecount));
            stopwatch.Stop();

            return (donindex, candindex, match);
        }
    }
}
