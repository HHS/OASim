using System;
using System.Collections.Generic;
using System.Text;

namespace MatchRunEngine
{
    public interface IMRResult : IComparable<IMRResult>
    {
        public class Offered : IMRResult
        {
            public int offer_number { get; set; }
            public int tier { get; set; }
            public string rulename { get; set; }
            public string tiername { get; set; }
            public List<(string name, object value)> sortfields { get; set; }

            public Offered(int tier, string rulename, string tiername)
            {
                this.tier = tier;
                this.rulename = rulename;
                this.tiername = tiername;
            }

            public Offered(int tier, string rulename, string tiername, List<(string name, object value)> sortfields)
            {
                this.tier = tier;
                this.rulename = rulename;
                this.tiername = tiername;
                this.sortfields = sortfields;
            }

            public int CompareTo(IMRResult other)
            {
                int ret;
                if (other is Screened || other is Null_Data)
                    ret = -1;
                else
                    ret = tier.CompareTo((other as Offered).tier);

                if (ret == 0)
                {
                    var other_offer = other as Offered;
                    for (int i = 0; i < sortfields.Count; i++)
                    {
                        if (other_offer.sortfields[i].value is DateTime && sortfields[i].value is DateTime)
                            ret = Convert.ToDateTime(other_offer.sortfields[i].value).CompareTo(Convert.ToDateTime(sortfields[i].value));
                        else if (other_offer.sortfields[i].value is double && sortfields[i].value is double)
                            ret = Convert.ToDouble(other_offer.sortfields[i].value).CompareTo(Convert.ToDouble(sortfields[i].value));
                        else throw new Exception("candidates could not be compared with these values: " + other_offer.sortfields[i].value + ", " + sortfields[i].value);

                        if (ret != 0)
                        {
                            return ret;
                        }
                    }
                }
                return ret;
            }
        }

        public class Screened : IMRResult
        {
            public string fieldname { get; set; }
            public string fieldexpression { get; set; }

            public Screened(string fieldname, string fieldexpression)
            {
                this.fieldname = fieldname;
                this.fieldexpression = fieldexpression;
            }

            public int CompareTo(IMRResult other)
            {
                int ret = 0;

                if (other is Offered)
                    ret = 1;
                else if (other is Null_Data)
                    ret = -1;

                return ret;
            }
        }

        public class Null_Data : IMRResult
        {
            public Null_Data() { }

            public int CompareTo(IMRResult other)
            {
                int ret = 0;

                if (other is Screened || other is Offered)
                    ret = 1;

                return ret;
            }
        }
    }
}
