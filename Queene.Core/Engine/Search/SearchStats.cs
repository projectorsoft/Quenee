using Queene.Core.Models;
using System.Collections.Generic;

namespace Queene.Core.Engine.Search
{
    public class SearchStats
    {
        public long NodesSearched { get; set; }
        public long QuiescenceNodesSearched { get; set; }
        public long MovesGenerated { get; set; }
        public long BetaCutoffs { get; set; }
        public long FirstMoveBetaCutoffs { get; set; }
        public long TranspositionTableProbes { get; set; }
        public long TranspositionTableHits { get; set; }
        public long TranspositionTableCutoffs { get; set; }
        public long PvsResearches { get; set; }
        public int SearchIterations { get; set; }
        public long TotalNodesSearched => NodesSearched + QuiescenceNodesSearched;
        public ExtendedMove[] BestMoves { get; set; } = new ExtendedMove[64];
        public List<ExtendedMove> PV { get; set; } = [];
        public int BestValue { get; set; }

        public override string ToString()
        {
            var pv = "";

            foreach (ExtendedMove move in PV)
                pv += $"{move},";

            return pv.Trim().TrimEnd(',');
        }
    }
}
