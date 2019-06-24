using System;

namespace MatchRunGUI.Models
{
    public class HomeViewModel
    {
        public string RequestId { get; set; }

        public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);

        public bool matchrunrun { get; set; }
    }
}