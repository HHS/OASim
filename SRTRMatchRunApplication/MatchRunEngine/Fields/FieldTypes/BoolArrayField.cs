using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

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

        public BoolArrayField(string name, FileTableDescriptor donids, FileTableDescriptor candids, FileTableDescriptor matches)
        {
            Name = name;

            // create dictionary of cand ids and their indices
            CandIndex = new Dictionary<string, int>();
            var cindex = 0;
            var candheader = false;
            foreach (var line in File.ReadLines(candids.Path))
            {
                if (string.IsNullOrEmpty(line) || line.StartsWith("#")) continue;

                if (!candheader)
                {
                    if (line.Replace("\"", "").Trim() != Candidate.candid)
                    {
                        throw new Exception($"Table {candids.Name} must have a single column with the candidate id named {Candidate.candid}");
                    }
                    candheader = true;
                }
                else
                {
                    CandIndex[line.Replace("\"", "").Trim()] = cindex;
                    cindex++;
                }
            }

            // create dictionary of don ids and their indices
            DonIndex = new Dictionary<string, int>();
            var dindex = 0;
            var donheader = false;
            foreach (var line in File.ReadLines(donids.Path))
            {
                if (string.IsNullOrEmpty(line) || line.StartsWith("#")) continue;

                if (!donheader)
                {
                    if (line.Replace("\"", "").Trim() != Donor.donid)
                    {
                        throw new Exception($"Table {donids.Name} must have a single column with the donor id named {Donor.donid}");
                    }
                    donheader = true;
                }
                else
                {
                    DonIndex[line.Replace("\"", "").Trim()] = dindex;
                    dindex++;
                }
            }

            // create Match lookup array
            Match = new bool[DonIndex.Count, CandIndex.Count];
            var matchheader = false;
            var candpos = 0;
            var donpos = 0;
            foreach (var line in File.ReadLines(matches.Path))
            {
                // skip comment and empty lines
                if (string.IsNullOrEmpty(line) || line.StartsWith("#")) continue;
                // split on comma and replace double quotes
                var cells = line.Replace("\"", "").Trim().Split(',');
                // check headers
                if (!matchheader)
                {
                    if (cells.Length != 2 || !cells.Contains(Candidate.candid) || !cells.Contains(Donor.donid))
                    {
                        throw new Exception($"Table {matches.Name} must only contain two columns: {Candidate.candid} and {Donor.donid}");
                    }

                    candpos = Array.IndexOf(cells, Candidate.candid);
                    donpos = Array.IndexOf(cells, Donor.donid);

                    matchheader = true;
                }
                else
                {
                    // set that cell to true
                    Match[DonIndex[cells[donpos]], CandIndex[cells[candpos]]] = true;
                }
            }
        }

        public bool Lookup(string donid, string candid)
        {
            return DonIndex.ContainsKey(donid) && CandIndex.ContainsKey(candid) && Match[DonIndex[donid], CandIndex[candid]];
        }
    }
}
